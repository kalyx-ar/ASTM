using System.Text;
using System.Text.Json;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Plugin.EndressHauser.Promass;
using Astm.Plugin.Keysight.Truevolt;
using Astm.Plugin.Vaisala.Dmt152;
using Astm.Protocol.Modbus;
using Astm.Runtime.Tracing;
using Astm.Testing;

namespace Astm.Tests.Industrial;

public sealed class DirectInstrumentTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);

    [Fact]
    public async Task Dmt152_reads_addressed_dew_point_and_ppm_through_its_documented_echo()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        var operation = Request(Dmt152.ProfileId, Dmt152.ReadDewPoint, Dmt152.InputContract);
        var resultTask = Dmt152.ReadAsync(operation, host, trace, Deadline, address: 12);

        await ExpectCommandAsync(instrument, "SEND 12\r"u8.ToArray());
        var first = ">send 12\r\nTdf= -32.5 'C\t"u8.ToArray();
        var next = "H2O= 40.2 ppm\r\n"u8.ToArray();
        await instrument.WriteAsync(first);
        await instrument.WriteAsync(next);

        var result = await resultTask;
        Assert.Equal(new Dmt152Reading(-32.5m, "'C", 40.2m, "ppm"), result.Reading);
        Assert.Equal(operation.OperationId, result.Receipt.OperationId);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        var reply = Assert.Single(trace.Snapshot(), entry => entry.Direction == TraceDirection.Received);
        Assert.Equal(first.Concat(next), reply.Data.ToArray());
        Assert.Equal(reply.Sequence, result.Trace.LastSequence);
    }

    [Fact]
    public async Task Dmt152_instrument_error_is_custodied_without_fabricating_values()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var operation = Request(Dmt152.ProfileId, Dmt152.ReadDewPoint, Dmt152.InputContract);
        Assert.Throws<ArgumentOutOfRangeException>(() => Dmt152.Prepare(operation, 100));
        var resultTask = Dmt152.ReadAsync(operation, host, new MemoryTraceSink(), Deadline);
        await ExpectCommandAsync(instrument, "SEND\r"u8.ToArray());
        await instrument.WriteAsync("Tdf=****** 'F H2O=****** ppm\r\n"u8.ToArray());

        var result = await resultTask;
        Assert.Null(result.Reading);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
        Assert.Equal("dmt152.measurement.unavailable", result.Receipt.Code);
    }

    [Theory]
    [InlineData(Truevolt34461A.MeasureDcVoltage, "MEAS:VOLT:DC?\n", "V")]
    [InlineData(Truevolt34461A.MeasureAcVoltage, "MEAS:VOLT:AC?\n", "V")]
    [InlineData(Truevolt34461A.MeasureResistance, "MEAS:RES?\n", "Ω")]
    public async Task Truevolt_receives_one_scpi_number_with_the_unit_of_the_requested_function(string purpose,
        string command, string unit)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        var operation = Request(Truevolt34461A.ProfileId, purpose, Truevolt34461A.InputContract);
        var resultTask = Truevolt34461A.ReadAsync(operation, host, trace, Deadline);
        await ExpectCommandAsync(instrument, Encoding.ASCII.GetBytes(command));
        await instrument.WriteAsync("+4.234500"u8.ToArray());
        await instrument.WriteAsync("00E-03\n"u8.ToArray());

        var result = await resultTask;
        Assert.Equal(new TruevoltReading(0.0042345, unit, "+4.23450000E-03"), result.Reading);
        Assert.Equal(OperationCompletionScope.DeviceExecution, result.Receipt.Scope);
        Assert.Equal(result.Trace.LastSequence, trace.Snapshot()[1].Sequence);
    }

    [Fact]
    public async Task Truevolt_overload_is_a_device_outcome_and_unknown_scpi_is_rejected()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var operation = Request(Truevolt34461A.ProfileId, Truevolt34461A.MeasureResistance, Truevolt34461A.InputContract);
        Assert.Throws<OperationCompatibilityException>(() => Truevolt34461A.Prepare(operation with { Purpose = "*RST" }));
        var resultTask = Truevolt34461A.ReadAsync(operation, host, new MemoryTraceSink(), Deadline);
        await instrument.WriteAsync("+9.90000000E+37\r\n"u8.ToArray());
        var result = await resultTask;
        Assert.Null(result.Reading);
        Assert.Equal("truevolt.measurement.overload", result.Receipt.Code);
    }

    [Theory]
    [InlineData("+1.0,+2.0\n", "truevolt.reply.number")]
    [InlineData("NA\u0000\n", "ascii.reply.encoding")]
    public async Task Text_reply_rejects_ambiguous_or_control_characters_but_preserves_received_bytes(string reply, string code)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        var operation = Request(Truevolt34461A.ProfileId, Truevolt34461A.MeasureDcVoltage, Truevolt34461A.InputContract);
        var result = Truevolt34461A.ReadAsync(operation, host, trace, Deadline);
        var wire = Encoding.ASCII.GetBytes(reply);
        await instrument.WriteAsync(wire);
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => result);
        Assert.Equal(code, error.Message);
        Assert.Equal(wire, trace.Snapshot()[1].Data.ToArray());
    }

    [Fact]
    public async Task Text_deadline_custodies_an_incomplete_reading()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        var operation = Request(Dmt152.ProfileId, Dmt152.ReadDewPoint, Dmt152.InputContract);
        var partial = "Tdf= -12."u8.ToArray();
        await instrument.WriteAsync(partial);
        await Assert.ThrowsAsync<TimeoutException>(() =>
            Dmt152.ReadAsync(operation, host, trace, TimeSpan.FromMilliseconds(250)));
        Assert.Equal(partial, Assert.Single(trace.Snapshot(), entry => entry.Direction == TraceDirection.Received).Data.ToArray());
    }

    [Theory]
    [InlineData(ModbusFloatOrder.BigEndian, "42F6A1B2")]
    [InlineData(ModbusFloatOrder.LittleEndian, "B2A1F642")]
    [InlineData(ModbusFloatOrder.WordSwap, "A1B242F6")]
    [InlineData(ModbusFloatOrder.ByteSwapInWords, "F642B2A1")]
    public async Task Promass_reads_a_configured_float_point_with_each_documented_byte_order(ModbusFloatOrder order, string wire)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        var point = new PromassPoint(PromassQuantity.Density, 0x1234, "kg/m³");
        var operation = Request(PromassProcessVariables.ProfileId, PromassProcessVariables.ReadVariable, PromassProcessVariables.InputContract);
        var resultTask = PromassProcessVariables.ReadAsync(operation, point, 7, 0xBEEF, order, host, trace, Deadline);
        await ExpectCommandAsync(instrument, Convert.FromHexString("BEEF00000006070312340002"));
        var response = Convert.FromHexString("BEEF00000007070304" + wire);
        await instrument.WriteAsync(response.AsMemory(0, 8));
        await instrument.WriteAsync(response.AsMemory(8));

        var result = await resultTask;
        Assert.Equal(new PromassReading(point.Quantity, BitConverter.Int32BitsToSingle(0x42F6A1B2), point.Unit, wire), result.Reading);
        Assert.Equal(result.Trace.FirstSequence, trace.Snapshot()[1].Sequence);
    }

    [Fact]
    public async Task Promass_rejects_invalid_point_configuration_and_returns_modbus_exception_evidence()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var point = new PromassPoint(PromassQuantity.Temperature, 0x1234, "°C");
        var operation = Request(PromassProcessVariables.ProfileId, PromassProcessVariables.ReadVariable, PromassProcessVariables.InputContract);
        Assert.Throws<ArgumentException>(() => PromassProcessVariables.Prepare(operation, point with { WireAddress = ushort.MaxValue }, 7, 0xBEEF));
        var resultTask = PromassProcessVariables.ReadAsync(operation, point, 7, 0xBEEF, ModbusFloatOrder.BigEndian,
            host, new MemoryTraceSink(), Deadline);
        await instrument.WriteAsync(Convert.FromHexString("BEEF00000003078302"));
        var result = await resultTask;
        Assert.Null(result.Reading);
        Assert.Equal((byte)2, result.ModbusExceptionCode);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
    }

    private static OperationEnvelope Request(string profile, string purpose, OperationContractReference input) =>
        new(Guid.NewGuid(), purpose, 1, profile, "1.0.0", input, JsonSerializer.Deserialize<JsonElement>("{}"));

    private static async Task ExpectCommandAsync(Stream instrument, byte[] expected)
    {
        using var deadline = new CancellationTokenSource(Deadline);
        var actual = new byte[expected.Length];
        await instrument.ReadExactlyAsync(actual, deadline.Token);
        Assert.Equal(expected, actual);
    }
}
