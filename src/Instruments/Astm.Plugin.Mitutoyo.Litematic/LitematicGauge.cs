using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Mitutoyo.Litematic;

public enum LitematicLengthUnit { Millimetre = 1, Inch }
public enum LitematicDisplayMode { Current, Maximum, Minimum, TotalIndicatorReading }
public sealed record LitematicReading(int Channel, LitematicDisplayMode Mode, decimal Value, string OriginalValue, string Unit);
public sealed record LitematicResult(LitematicReading Reading, OperationReceipt Receipt, TraceRef Trace);

public static class LitematicGauge
{
    public const string ProfileId = "mitutoyo.litematic.vl-50.rs232";
    public const string ProfileRevision = "1.0.0";
    public const string ReadDisplay = "metrology.dimension.read-display";
    public static OperationContractReference InputContract { get; } = new("metrology.dimension.litematic.input", 1);
    public static OperationContractReference OutputContract { get; } = new("metrology.dimension.litematic.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadDisplay, 1, OperationKind.Query, InputContract, OutputContract,
            OperationCapabilities.Prepare | OperationCapabilities.Execute, OperationCompletionScope.MessageExchange,
            ProfileId, ProfileRevision,
            ["Mitutoyo Bulletin 2066, pp. 3–4 and 6–7: https://www.mitutoyo.com/webfoo/wp-content/uploads/2066_Litematic.pdf#page=8"])],
        [new(InputContract, new(OperationDataKind.Object)), new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["channel"] = new(new(OperationDataKind.Integer), OperationFieldRequirement.Required),
                ["mode"] = new(new(OperationDataKind.String) { AllowedValues = Enum.GetNames<LitematicDisplayMode>() }, OperationFieldRequirement.Required),
                ["value"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["originalValue"] = new(new(OperationDataKind.String) { MinLength = 2 }, OperationFieldRequirement.Required),
                ["unit"] = new(new(OperationDataKind.String) { AllowedValues = ["mm", "in"] }, OperationFieldRequirement.Required,
                    OperationFieldOrigin.Configuration)
            }
        })]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request, int channel)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (channel is < 1 or > 99) throw new ArgumentOutOfRangeException(nameof(channel));
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("litematic.request.invalid", nameof(request));

        return new(request, definition, "litematic-rs232", Encoding.ASCII.GetBytes(FormattableString.Invariant($"GA{channel:00}\r\n")));
    }

    /// <summary>Reads one addressed display using a unit verified by the host against the instrument setting.</summary>
    public static async Task<LitematicResult> ReadAsync(OperationEnvelope request, int channel, LitematicLengthUnit displayUnit,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var operation = Prepare(request, channel);
        var unit = displayUnit switch
        {
            LitematicLengthUnit.Millimetre => "mm",
            LitematicLengthUnit.Inch => "in",
            _ => throw new ArgumentOutOfRangeException(nameof(displayUnit))
        };
        var response = await AsciiLineQuery.ExchangeAsync(operation.Bytes, transport, trace, timeout, 128, cancellationToken)
            .ConfigureAwait(false);
        var line = response.Line;
        if (line.Length < 7 || line[0] != 'G' || line[4] != ',' || line[2] != '0' + channel / 10 || line[3] != '0' + channel % 10)
            throw new InvalidDataException("litematic.reply.address-or-format");
        var mode = line[1] switch
        {
            'N' => LitematicDisplayMode.Current,
            'X' => LitematicDisplayMode.Maximum,
            'M' => LitematicDisplayMode.Minimum,
            'W' => LitematicDisplayMode.TotalIndicatorReading,
            _ => throw new InvalidDataException("litematic.reply.mode")
        };
        var original = line[5..];
        if (original.Length > 10 || original[0] is not ('+' or '-') ||
            !decimal.TryParse(original, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            throw new InvalidDataException("litematic.reply.number");

        var receipt = new OperationReceipt(request.OperationId, operation.Definition.Id, OperationState.Completed,
            operation.Definition.CompletionScope, OperationEvidence.DeviceReported, true, response.Trace.LastSequence, "litematic.display.received");
        return new(new(channel, mode, value, original, unit), receipt, response.Trace);
    }
}
