using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;

namespace Astm.Plugin.Vaisala.Pr33;

public sealed record Pr33Measurement(double? Concentration, string? ConcentrationUnit, double? TemperatureCelsius,
    double? RefractiveIndex, string? Status);
public sealed record Pr33Result(Pr33Measurement? Measurement, uint? DeviceError, string? DeviceErrorMessage,
    OperationReceipt Receipt, TraceRef Trace);

public static class Pr33Refractometer
{
    public const string ProfileId = "vaisala.pr-33-ac.udp";
    public const string ProfileRevision = "1.0.0";
    public const string ReadMeasurement = "food.refractometry.read-latest";
    public const int Port = 50023;
    private const uint MeasurementCommand = 4;
    private const int MaxReplyBytes = 4096;
    public static OperationContractReference InputContract { get; } = new("food.refractometry.pr33.input", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadMeasurement, 1, OperationKind.Query, InputContract, null, OperationCapabilities.Prepare | OperationCapabilities.Decode,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["Vaisala PR-33-AC User Guide M212411EN-B, Ethernet protocol, Measurement results: https://docs.vaisala.com/r/M212411EN-B/en-US/GUID-55002F66-66D4-4631-B023-228CCCFA71C3/GUID-811C8B87-1DF4-4BFF-AED1-075C16B9F54C"])],
        [new(InputContract, new(OperationDataKind.Object))]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request, uint packetNumber)
    {
        var definition = Select(request, OperationCapabilities.Prepare);
        var data = new byte[12];
        BinaryPrimitives.WriteUInt32BigEndian(data, packetNumber);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4), MeasurementCommand);
        return new(request, definition, "pr33-udp", data);
    }

    public static Pr33Result Decode(OperationEnvelope request, uint packetNumber, ReadOnlyMemory<byte> datagram,
        ITraceSink trace, string? concentrationUnit = null)
    {
        var definition = Select(request, OperationCapabilities.Decode);
        ArgumentNullException.ThrowIfNull(trace);
        if (datagram.IsEmpty || datagram.Length > MaxReplyBytes) throw new InvalidDataException("pr33.reply.length");
        trace.EnsureReady();
        var sequence = trace.Write(TraceDirection.Received, datagram.Span, "pr33.udp.reply");
        var response = datagram.Span;
        if (response.Length <= 4) throw new InvalidDataException("pr33.reply.length");
        if (BinaryPrimitives.ReadUInt32BigEndian(response) != packetNumber) throw new InvalidDataException("pr33.reply.correlation");
        if (!Ascii.IsValid(response[4..])) throw new InvalidDataException("pr33.reply.encoding");

        var fields = ParseFields(Encoding.ASCII.GetString(response[4..]));
        var error = fields.GetValueOrDefault("Error");
        if (error is not null)
            return Finish(null, OperationState.Failed, "pr33.device.error", ParseError(error), ReadString(fields, "ErrorMsg"));

        var status = ReadString(fields, "Status");
        var result = new Pr33Measurement(ReadNumber(fields, "CONC"), concentrationUnit, ReadNumber(fields, "T"),
            ReadNumber(fields, "nD"), status);
        if (result.Concentration is null && result.TemperatureCelsius is null && result.RefractiveIndex is null && status is null)
            throw new InvalidDataException("pr33.reply.no-measurement");

        if (string.Equals(status, "No Sample", StringComparison.OrdinalIgnoreCase))
            return Finish(result, OperationState.Failed, "pr33.device.no-sample");
        if (!string.Equals(status, "Normal Operation", StringComparison.OrdinalIgnoreCase))
            return Finish(result, OperationState.Unknown, "pr33.device.status-unconfirmed");
        return result.Concentration is null
            ? Finish(result, OperationState.Failed, "pr33.reading.concentration-unavailable")
            : Finish(result, OperationState.Completed, "pr33.reading.received");

        Pr33Result Finish(Pr33Measurement? data, OperationState state, string code, uint? errorCode = null, string? message = null) =>
            new(data, errorCode, message, new(request.OperationId, definition.Id, state, definition.CompletionScope,
                OperationEvidence.DeviceReported, true, sequence, code), new(trace.TraceId, sequence, sequence));
    }

    private static OperationDefinition Select(OperationEnvelope request, OperationCapabilities capability)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, capability);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("pr33.request.invalid", nameof(request));
        return definition;
    }

    private static Dictionary<string, string> ParseFields(string payload)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in payload.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.Any(ch => char.IsControl(ch) && ch != '\t')) throw new InvalidDataException("pr33.reply.encoding");
            if (line.Equals("ok", StringComparison.OrdinalIgnoreCase)) continue;
            var equals = line.IndexOf('=');
            if (equals <= 0) throw new InvalidDataException("pr33.reply.field");
            var field = line[..equals].Trim();
            var value = line[(equals + 1)..].Trim();
            if (field.Length == 0 || field.Any(char.IsWhiteSpace) || value.Length == 0 || !fields.TryAdd(field, value))
                throw new InvalidDataException("pr33.reply.field");
        }
        return fields;
    }

    private static string? ReadString(Dictionary<string, string> fields, string key)
    {
        if (!fields.TryGetValue(key, out var field)) return null;
        if (field.Length < 2 || field[0] != '"' || field[^1] != '"') throw new InvalidDataException("pr33.reply.string");
        return field[1..^1];
    }

    private static double? ReadNumber(Dictionary<string, string> fields, string key)
    {
        if (!fields.TryGetValue(key, out var field)) return null;
        if (!double.TryParse(field, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
            throw new InvalidDataException("pr33.reply.number");
        return value;
    }

    private static uint ParseError(string field)
    {
        var hex = field.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        if (!uint.TryParse(hex ? field[2..] : field, hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None,
            CultureInfo.InvariantCulture, out var value)) throw new InvalidDataException("pr33.reply.error");
        return value;
    }
}
