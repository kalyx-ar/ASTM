using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Modbus;

namespace Astm.Plugin.EndressHauser.Promass;

public enum PromassQuantity { MassFlow, VolumeFlow, CorrectedVolumeFlow, Density, ReferenceDensity, Temperature }
public sealed record PromassPoint(PromassQuantity Quantity, ushort WireAddress, string Unit);
public sealed record PromassReading(PromassQuantity Quantity, double Value, string Unit, string WireValueHex);
public sealed record PromassResult(PromassReading? Reading, byte? ModbusExceptionCode, OperationReceipt Receipt, TraceRef Trace);

public static class PromassProcessVariables
{
    public const string ProfileId = "endress-hauser.promass-300-500.modbus-tcp";
    public const string ProfileRevision = "1.0.0";
    public const string ReadVariable = "metrology.flow.read-process-variable";
    public static OperationContractReference InputContract { get; } = new("metrology.flow.read-process-variable.input", 1);
    public static OperationContractReference OutputContract { get; } = new("metrology.flow.read-process-variable.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadVariable, 1, OperationKind.Query, InputContract, OutputContract,
            OperationCapabilities.Prepare | OperationCapabilities.Execute, OperationCompletionScope.MessageExchange,
            ProfileId, ProfileRevision,
            ["Endress+Hauser Proline Promass 300/500 Modbus register information, sections 2.6, 2.8 and 3.1: https://bdih-download.endress.com/file/5730ec4f77ef6b58ea90f476ab9f4b04/www.modbus.org"])],
        [new(InputContract, new(OperationDataKind.Object)), new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["quantity"] = new(new(OperationDataKind.String) { AllowedValues = Enum.GetNames<PromassQuantity>() }, OperationFieldRequirement.Required),
                ["value"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["unit"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["wireValueHex"] = new(new(OperationDataKind.String) { MinLength = 8, MaxLength = 8 }, OperationFieldRequirement.Required)
            }
        })]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request, PromassPoint point, byte unitId, ushort transactionId)
    {
        var (definition, wireRequest) = Bind(request, point, unitId, transactionId);
        return new(request, definition, "modbus-tcp", ModbusTcpRegisters.EncodeRead(wireRequest));
    }

    public static async Task<PromassResult> ReadAsync(OperationEnvelope request, PromassPoint point, byte unitId,
        ushort transactionId, ModbusFloatOrder byteOrder, Stream transport, ITraceSink trace, TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var (definition, wireRequest) = Bind(request, point, unitId, transactionId);
        if (!Enum.IsDefined(byteOrder)) throw new ArgumentOutOfRangeException(nameof(byteOrder));
        var response = await ModbusTcpRegisters.ReadAsync(wireRequest, 4, transport, trace, timeout, cancellationToken).ConfigureAwait(false);
        var reading = response.ExceptionCode is null ? Decode(point, response.Data.Span, byteOrder) : null;
        var receipt = new OperationReceipt(request.OperationId, definition.Id,
            reading is null ? OperationState.Failed : OperationState.Completed, definition.CompletionScope,
            OperationEvidence.DeviceReported, true, response.Trace.LastSequence,
            reading is null ? "promass.modbus.exception" : "promass.variable.read");
        return new(reading, response.ExceptionCode, receipt, response.Trace);
    }

    private static (OperationDefinition Definition, ModbusRegisterRequest WireRequest) Bind(OperationEnvelope request,
        PromassPoint point, byte unitId, ushort transactionId)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(point);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("promass.request.invalid", nameof(request));
        if (!Enum.IsDefined(point.Quantity) || string.IsNullOrWhiteSpace(point.Unit))
            throw new ArgumentException("promass.point.invalid", nameof(point));
        return (definition, new(transactionId, unitId, ModbusRegisterTable.Holding, point.WireAddress, 2));
    }

    private static PromassReading Decode(PromassPoint point, ReadOnlySpan<byte> data, ModbusFloatOrder byteOrder)
    {
        var value = ModbusFloat.ReadSingle(data, byteOrder);
        if (!float.IsFinite(value)) throw new InvalidDataException("promass.reply.number");
        return new(point.Quantity, value, point.Unit, Convert.ToHexString(data));
    }
}
