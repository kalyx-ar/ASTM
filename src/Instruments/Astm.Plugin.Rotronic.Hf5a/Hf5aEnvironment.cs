using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Modbus;

namespace Astm.Plugin.Rotronic.Hf5a;

public sealed record Hf5aReading(float? RelativeHumidityPercent, float? TemperatureCelsius, float? DewPointCelsius);
public sealed record Hf5aResult(Hf5aReading? Reading, byte? ModbusExceptionCode, OperationReceipt Receipt, TraceRef Trace);

public static class Hf5aEnvironment
{
    public const string ProfileId = "rotronic.hf5a.modbus-rtu";
    public const string ProfileRevision = "1.0.0";
    public const string ReadEnvironment = "metrology.environment.read-humidity-temperature";
    private const ushort FirstRegister = 31_000;
    private const ushort RegisterCount = 6;
    public static OperationContractReference InputContract { get; } = new("metrology.environment.hf5a.input", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadEnvironment, 1, OperationKind.Query, InputContract, null, OperationCapabilities.Prepare | OperationCapabilities.Execute,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["Rotronic HF5A MODBUS, Current Values SI and Byte Order / Swap modes: https://service.rotronic.com/products-manual/modbus2_2.html"])],
        [new(InputContract, new(OperationDataKind.Object))]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request, byte unitId) =>
        new(request, ValidateRequest(request, OperationCapabilities.Prepare), "modbus-rtu",
            ModbusRtuInputRegisters.EncodeRead(unitId, FirstRegister, RegisterCount));

    public static async Task<Hf5aResult> ReadAsync(OperationEnvelope request, byte unitId, ModbusFloatOrder floatOrder,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var definition = ValidateRequest(request, OperationCapabilities.Execute);
        if (!Enum.IsDefined(floatOrder)) throw new ArgumentOutOfRangeException(nameof(floatOrder));
        var reply = await ModbusRtuInputRegisters.ReadAsync(unitId, FirstRegister, RegisterCount, transport, trace, timeout, cancellationToken)
            .ConfigureAwait(false);
        Hf5aReading? reading = reply.ExceptionCode is null ? Decode(reply.Data.Span, floatOrder) : null;
        var (state, code) = reading switch
        {
            null => (OperationState.Failed, "hf5a.modbus.exception"),
            { RelativeHumidityPercent: null } or { TemperatureCelsius: null } => (OperationState.Failed, "hf5a.probe.reading-unavailable"),
            { DewPointCelsius: null } => (OperationState.Completed, "hf5a.reading.dew-point-unavailable"),
            _ => (OperationState.Completed, "hf5a.reading.received")
        };
        var receipt = new OperationReceipt(request.OperationId, definition.Id, state, definition.CompletionScope,
            OperationEvidence.DeviceReported, true, reply.Trace.LastSequence, code);
        return new(reading, reply.ExceptionCode, receipt, reply.Trace);
    }

    private static OperationDefinition ValidateRequest(OperationEnvelope request, OperationCapabilities required)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, required);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("hf5a.request.invalid", nameof(request));
        return definition;
    }

    private static Hf5aReading Decode(ReadOnlySpan<byte> values, ModbusFloatOrder order) =>
        new(Finite(ModbusFloat.ReadSingle(values[..4], order)),
            Finite(ModbusFloat.ReadSingle(values.Slice(4, 4), order)),
            Finite(ModbusFloat.ReadSingle(values[8..], order)));

    private static float? Finite(float value) => float.IsFinite(value) ? value : null;
}
