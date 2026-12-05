using System.Buffers.Binary;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Modbus;

namespace Astm.Plugin.Emerson.FloBoss;

public enum FloBossDataFormat { EnronInt16, EnronInt32, Float, RosemountFloat, Double }

public sealed record FloBossPoint(string Id, byte UnitId, ModbusRegisterTable Table, ushort Address,
    ushort AddressesPerItem, FloBossDataFormat Format, string Unit);

public sealed record FloBossReading(string PointId, double Value, string Unit, string WireValueHex);

public sealed record FloBossReadResult(FloBossReading? Reading, byte? ModbusExceptionCode,
    OperationReceipt Receipt, TraceRef Trace);

public static class FloBossS600
{
    public const string ProfileId = "emerson.floboss-s600-plus.modbus-tcp";
    public const string ProfileRevision = "1.0.0";
    public const string ReadPoint = "metrology.flow-computer.read-point";
    public static OperationContractReference InputContract { get; } = new("metrology.flow-computer.read-point.input", 1);
    public static OperationContractReference OutputContract { get; } = new("metrology.flow-computer.read-point.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadPoint, 1, OperationKind.Query, InputContract, OutputContract,
            OperationCapabilities.Prepare | OperationCapabilities.Execute, OperationCompletionScope.MessageExchange,
            ProfileId, ProfileRevision,
            ["Emerson D301904X012, June 2024, §§2.2, 6.3–6.4, 7–9: https://www.emerson.com/is/content/emerson/en/final-control/documents/d301904x012.pdf"])],
        [new(InputContract, new(OperationDataKind.Object)), new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["pointId"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["value"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["unit"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["wireValueHex"] = new(new(OperationDataKind.String) { MinLength = 4, MaxLength = 16 }, OperationFieldRequirement.Required)
            }
        })]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request, FloBossPoint point, ushort transactionId)
    {
        var (definition, wireRequest, _) = Bind(request, point, transactionId);
        return new(request, definition, "modbus-tcp", ModbusTcpRegisters.EncodeRead(wireRequest));
    }

    public static async Task<FloBossReadResult> ReadAsync(OperationEnvelope request, FloBossPoint point, ushort transactionId,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var (definition, wireRequest, dataBytes) = Bind(request, point, transactionId);
        var response = await ModbusTcpRegisters.ReadAsync(wireRequest, dataBytes, transport, trace, timeout, cancellationToken)
            .ConfigureAwait(false);
        var reading = response.ExceptionCode is null ? Decode(point, response.Data.Span) : null;
        var receipt = new OperationReceipt(request.OperationId, definition.Id,
            reading is null ? OperationState.Failed : OperationState.Completed, definition.CompletionScope,
            OperationEvidence.DeviceReported, true, response.Trace.LastSequence,
            reading is null ? "floboss.modbus.exception" : "floboss.point.read");
        return new(reading, response.ExceptionCode, receipt, response.Trace);
    }

    private static (OperationDefinition Definition, ModbusRegisterRequest Request, int DataBytes) Bind(
        OperationEnvelope request, FloBossPoint point, ushort transactionId)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(point);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare | OperationCapabilities.Execute);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("floboss.request.invalid", nameof(request));
        if (string.IsNullOrWhiteSpace(point.Id) || string.IsNullOrWhiteSpace(point.Unit))
            throw new ArgumentException("floboss.point.invalid", nameof(point));

        // Register counts are the configured Addr/Item, not necessarily the decoded width in 16-bit words.
        var dataBytes = point.Format switch
        {
            FloBossDataFormat.EnronInt16 when point.AddressesPerItem == 1 => 2,
            FloBossDataFormat.EnronInt32 when point.AddressesPerItem is 1 or 2 => 4,
            FloBossDataFormat.Float or FloBossDataFormat.RosemountFloat when point.AddressesPerItem is 1 or 2 or 4 => 4,
            FloBossDataFormat.Double when point.AddressesPerItem is 1 or 2 or 4 => 8,
            _ => throw new ArgumentException("floboss.point.format", nameof(point))
        };
        return (definition, new(transactionId, point.UnitId, point.Table, point.Address, point.AddressesPerItem), dataBytes);
    }

    private static FloBossReading Decode(FloBossPoint point, ReadOnlySpan<byte> data)
    {
        double value = point.Format switch
        {
            FloBossDataFormat.EnronInt16 => BinaryPrimitives.ReadInt16BigEndian(data),
            FloBossDataFormat.EnronInt32 => BinaryPrimitives.ReadInt32BigEndian(data),
            FloBossDataFormat.Float => ModbusFloat.ReadSingle(data, ModbusFloatOrder.BigEndian),
            FloBossDataFormat.RosemountFloat => ModbusFloat.ReadSingle(data, ModbusFloatOrder.WordSwap),
            FloBossDataFormat.Double => BinaryPrimitives.ReadDoubleBigEndian(data),
            _ => throw new InvalidDataException("floboss.point.format")
        };
        if (!double.IsFinite(value) || (point.Format == FloBossDataFormat.EnronInt16 && value == short.MinValue) ||
            (point.Format == FloBossDataFormat.EnronInt32 && value == int.MinValue))
            throw new InvalidDataException("floboss.point.value");

        return new(point.Id, value, point.Unit, Convert.ToHexString(data));
    }
}
