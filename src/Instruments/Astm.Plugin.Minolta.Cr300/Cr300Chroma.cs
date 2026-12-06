using System.Globalization;
using System.Text.RegularExpressions;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Minolta.Cr300;

public enum ColorIlluminant { C, D65 }
public sealed record ChromaReading(int DisplayNumber, decimal LStar, decimal AStar, decimal BStar, ColorIlluminant Illuminant,
    string OriginalDisplay, OperationReceipt Receipt, TraceRef Trace);

/// <summary>Reads the absolute CIELAB screen of the DP-301 paired with a CR-300 or CR-310.</summary>
public static partial class Cr300Chroma
{
    public const string ProfileId = "minolta.cr300.dp301.rs232";
    public const string Revision = "1.0.0";
    public const string ReadColor = "food.color.read-cielab-display";
    public static OperationContractReference Input { get; } = new("minolta.dp301.read-display.input", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadColor, 1, OperationKind.Query, Input, null, OperationCapabilities.Prepare | OperationCapabilities.Execute |
             OperationCapabilities.MeasureLatency, OperationCompletionScope.MessageExchange, ProfileId, Revision,
             ["Minolta CR-300 series manual pp. 35, 64–68, 85–86: https://manualzz.com/doc/23135462/minolta-cr--300--cr--310--cr--321--cr--331--cr--331c-chro..."])],
        [new(Input, new(OperationDataKind.Object))]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(Input), request.Data).Count != 0)
            throw new ArgumentException("cr300.request.invalid", nameof(request));
        return new(request, definition, "minolta-dp301", "X\r\n"u8);
    }

    /// <param name="illuminant">Illuminant verified at the DP-301 with absolute CIELAB selected.</param>
    public static async Task<ChromaReading> ReadAsync(OperationEnvelope request, ColorIlluminant illuminant,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(illuminant)) throw new ArgumentOutOfRangeException(nameof(illuminant));
        var operation = Prepare(request);
        var reply = await AsciiLineQuery.ExchangeAsync(operation.Bytes, transport, trace, timeout, 36, cancellationToken).ConfigureAwait(false);
        if (reply.Line.Length != 34 || !reply.Line.EndsWith("00", StringComparison.Ordinal))
            throw new InvalidDataException("cr300.display.length-or-cursor");
        var display = reply.Line[..32];
        var match = AbsoluteDisplay().Match(display);
        if (!match.Success || !int.TryParse(match.Groups[1].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var slot) ||
            slot == 0 || !TryNumber(match.Groups[2].ValueSpan, out var lightness) ||
            !TryNumber(match.Groups[3].ValueSpan, out var a) || !TryNumber(match.Groups[4].ValueSpan, out var b))
            throw new InvalidDataException("cr300.display.not-absolute-cielab");

        var receipt = new OperationReceipt(request.OperationId, operation.Definition.Id, OperationState.Completed,
            operation.Definition.CompletionScope, OperationEvidence.DeviceReported, true, reply.Trace.LastSequence, "cr300.display.received");
        return new(slot, lightness, a, b, illuminant, display, receipt, reply.Trace);
    }

    private static bool TryNumber(ReadOnlySpan<char> input, out decimal value) =>
        decimal.TryParse(input, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);

    [GeneratedRegex(@"\A([0-9]{3}) +L *([0-9]+\.[0-9]+) *a *([+-][0-9]+\.[0-9]+) *b *([+-][0-9]+\.[0-9]+) *\z")]
    private static partial Regex AbsoluteDisplay();
}
