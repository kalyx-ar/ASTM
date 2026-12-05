using System.Buffers.Binary;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Modbus;

namespace Astm.Plugin.Ysi.Exo;

public sealed record ExoParameter(int Slot, ushort Code, ushort Status, string? Quantity, string? Unit, float? Value);
public sealed record ExoWaterQualityResult(IReadOnlyList<ExoParameter> Parameters, byte? ModbusExceptionCode,
    OperationReceipt Receipt, TraceRef Trace);

public static class ExoWaterQuality
{
    public const string ProfileId = "ysi.exo.599825.modbus-rtu";
    public const string ProfileRevision = "1.0.0";
    public const string ReadWaterQuality = "water.quality.read-latest";
    private const ushort ParameterTypeAddress = 128;
    private const ushort StatusAddress = 256;
    private const ushort FloatAddress = 384;
    private const ushort MaxParameters = 32;
    private const ModbusRegisterTable Holding = ModbusRegisterTable.Holding;
    public static OperationContractReference InputContract { get; } = new("water.quality.exo.input", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadWaterQuality, 1, OperationKind.Query, InputContract, null, OperationCapabilities.Prepare | OperationCapabilities.Execute,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["YSI EXO User Manual 603789, Modbus adapter 599825, holding register map and parameter codes, pp. 50–53: https://www.ysi.com/File%20Library/Documents/Manuals/EXO-User-Manual-Web.pdf#page=50"])],
        [new(InputContract, new(OperationDataKind.Object))]);

    // This is the first frame of the query. The number of subsequent registers depends on its reply.
    public static PreparedOperationMessage Prepare(OperationEnvelope request, byte unitId) =>
        new(request, Select(request, OperationCapabilities.Prepare), "modbus-rtu",
            ModbusRtuRegisters.EncodeRead(unitId, Holding, ParameterTypeAddress, MaxParameters));

    public static async Task<ExoWaterQualityResult> ReadAsync(OperationEnvelope request, byte unitId, ModbusFloatOrder floatOrder,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var definition = Select(request, OperationCapabilities.Execute);
        if (!Enum.IsDefined(floatOrder)) throw new ArgumentOutOfRangeException(nameof(floatOrder));
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            var types = await ReadBlock(ParameterTypeAddress, MaxParameters).ConfigureAwait(false);
            if (types.ExceptionCode is not null) return Failure(types, types.Trace, "exo.modbus.parameter-types");
            var codes = ReadCodes(types.Data.Span);
            if (codes.Length == 0) return Finish([], types.Trace, OperationState.Failed, "exo.no-parameters");

            var statuses = await ReadBlock(StatusAddress, (ushort)codes.Length).ConfigureAwait(false);
            if (statuses.ExceptionCode is not null) return Failure(statuses, types.Trace, "exo.modbus.parameter-status");
            var values = await ReadBlock(FloatAddress, (ushort)(codes.Length * 2)).ConfigureAwait(false);
            if (values.ExceptionCode is not null) return Failure(values, types.Trace, "exo.modbus.parameter-values");

            var readings = Decode(codes, statuses.Data.Span, values.Data.Span, floatOrder);
            var usable = readings.Count(reading => reading.Value is not null);
            var (state, code) = usable == readings.Length ? (OperationState.Completed, "exo.readings.received")
                : usable > 0 ? (OperationState.Completed, "exo.readings.partial")
                : (OperationState.Failed, "exo.readings.unavailable");
            return Finish(Array.AsReadOnly(readings), types.Trace with { LastSequence = values.Trace.LastSequence }, state, code);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("exo.reply.timeout");
        }

        Task<ModbusRegisterResponse> ReadBlock(ushort address, ushort count) =>
            ModbusRtuRegisters.ReadAsync(unitId, Holding, address, count, transport, trace, timeout, deadline.Token);

        ExoWaterQualityResult Failure(ModbusRegisterResponse block, TraceRef start, string code) =>
            Finish([], start with { LastSequence = block.Trace.LastSequence }, OperationState.Failed, code, block.ExceptionCode);

        ExoWaterQualityResult Finish(IReadOnlyList<ExoParameter> measurements, TraceRef reference, OperationState state,
            string code, byte? exception = null) =>
            new(measurements, exception, new(request.OperationId, definition.Id, state, definition.CompletionScope,
                OperationEvidence.DeviceReported, true, reference.LastSequence, code), reference);
    }

    private static OperationDefinition Select(OperationEnvelope request, OperationCapabilities required)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, required);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("exo.request.invalid", nameof(request));
        return definition;
    }

    private static ushort[] ReadCodes(ReadOnlySpan<byte> data)
    {
        var codes = new ushort[MaxParameters];
        for (var index = 0; index < codes.Length; index++)
        {
            var code = BinaryPrimitives.ReadUInt16BigEndian(data[(index * 2)..]);
            if (code == 0) return codes[..index];
            codes[index] = code;
        }
        return codes;
    }

    private static ExoParameter[] Decode(ushort[] codes, ReadOnlySpan<byte> statuses, ReadOnlySpan<byte> values, ModbusFloatOrder order)
    {
        var parameters = new ExoParameter[codes.Length];
        for (var index = 0; index < codes.Length; index++)
        {
            var code = codes[index];
            var status = BinaryPrimitives.ReadUInt16BigEndian(statuses[(index * 2)..]);
            var value = ModbusFloat.ReadSingle(values.Slice(index * 4, 4), order);
            var (quantity, unit) = Describe(code);
            parameters[index] = new(index + 1, code, status, quantity, unit, status == 0 && float.IsFinite(value) ? value : null);
        }
        return parameters;
    }

    private static (string? Quantity, string? Unit) Describe(ushort code) => code switch
    {
        1 => ("temperature", "°C"),
        2 => ("temperature", "°F"),
        3 => ("temperature", "K"),
        4 or 237 => ("conductivity", "mS/cm"),
        5 or 238 => ("conductivity", "µS/cm"),
        6 => ("specific-conductance", "mS/cm"),
        7 => ("specific-conductance", "µS/cm"),
        8 => ("total-dissolved-solids", "g/L"),
        110 => ("total-dissolved-solids", "mg/L"),
        17 => ("ph-electrode-potential", "mV"),
        18 => ("ph", "pH"),
        19 => ("oxidation-reduction-potential", "mV"),
        37 => ("turbidity", "NTU"),
        223 => ("turbidity", "FNU"),
        47 => ("ammonia", "mg/L"),
        48 => ("ammonium", "mg/L"),
        106 => ("nitrate", "mg/L"),
        112 => ("chloride", "mg/L"),
        190 => ("total-suspended-solids", "mg/L"),
        191 => ("total-suspended-solids", "g/L"),
        211 => ("dissolved-oxygen-saturation", "%"),
        212 => ("dissolved-oxygen", "mg/L"),
        214 => ("local-dissolved-oxygen-saturation", "%"),
        _ => (null, null)
    };
}
