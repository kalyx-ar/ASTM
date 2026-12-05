using System.Globalization;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Mark10.Tt01;

public enum Tt01Polarity { Unspecified, Standard, Inverted, Omitted }
public enum Tt01Mode { Unspecified, RealTime, PeakClockwise, PeakCounterClockwise, FirstSecondPeak }
public enum TorqueDirection { Clockwise, CounterClockwise }

public sealed record Tt01Reading(decimal Value, string OriginalValue, string Unit, TorqueDirection? Direction,
    Tt01Mode ConfiguredMode);

public sealed record Tt01Result(Tt01Reading? Reading, string? DeviceError, OperationReceipt Receipt, TraceRef Trace);

public static class Tt01CapTorque
{
    public const string ProfileId = "mark-10.tt01.serial";
    public const string ProfileRevision = "1.0.0";
    public const string ReadDisplayedTorque = "metrology.torque.read-displayed";
    private static readonly string[] Units = ["ozFin", "lbFin", "kgFcm", "Ncm", "Nm"];
    public static OperationContractReference InputContract { get; } = new("metrology.torque.tt01.input", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadDisplayedTorque, 1, OperationKind.Query, InputContract, null, OperationCapabilities.Prepare | OperationCapabilities.Execute,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["Mark-10 TT01 User’s Guide §§5–6, 10, 12.1.2–12.1.4: https://mark-10.com/downloads/product-downloads/manualMTT01.pdf#page=17"])],
        [new(InputContract, new(OperationDataKind.Object))]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("tt01.request.invalid", nameof(request));
        return new(request, definition, "mark-10-tt01", "?\r"u8.ToArray());
    }

    public static async Task<Tt01Result> ReadAsync(OperationEnvelope request, Stream transport, ITraceSink trace, TimeSpan timeout,
        Tt01Polarity polarity = Tt01Polarity.Unspecified, Tt01Mode mode = Tt01Mode.Unspecified,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(polarity)) throw new ArgumentOutOfRangeException(nameof(polarity));
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        var command = Prepare(request);
        var response = await AsciiLineQuery.ExchangeAsync(command.Bytes, transport, trace, timeout, 128, cancellationToken)
            .ConfigureAwait(false);
        var line = response.Line.Trim();
        var deviceError = line == "*10" ? line : null;
        var reading = deviceError is null ? Parse(line, polarity, mode) : null;
        var receipt = new OperationReceipt(request.OperationId, command.Definition.Id,
            reading is null ? OperationState.Failed : OperationState.Completed, command.Definition.CompletionScope,
            OperationEvidence.DeviceReported, true, response.Trace.LastSequence,
            reading is null ? "tt01.device.error" : "tt01.reading.received");
        return new(reading, deviceError, receipt, response.Trace);
    }

    private static Tt01Reading Parse(string line, Tt01Polarity polarity, Tt01Mode mode)
    {
        var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields is not [var raw, var unit] || !Units.Contains(unit, StringComparer.Ordinal) ||
            !decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var value))
            throw new InvalidDataException("tt01.reply.numeric-with-unit-required");
        if (polarity == Tt01Polarity.Omitted && raw.StartsWith('-'))
            throw new InvalidDataException("tt01.reply.polarity-mismatch");

        TorqueDirection? direction = (polarity, Math.Sign(value)) switch
        {
            (Tt01Polarity.Standard, 1) or (Tt01Polarity.Inverted, -1) => TorqueDirection.Clockwise,
            (Tt01Polarity.Standard, -1) or (Tt01Polarity.Inverted, 1) => TorqueDirection.CounterClockwise,
            _ => null
        };
        return new(value, raw, unit, direction, mode);
    }
}
