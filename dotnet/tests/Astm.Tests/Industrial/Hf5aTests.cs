using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Rotronic.Hf5a;
using Astm.Protocol.Modbus;
using Astm.Runtime.Tracing;
using Astm.Testing;

namespace Astm.Tests.Industrial;

public sealed class Hf5aTests
{
    private static readonly byte[] RequestFrame = Convert.FromHexString("F70479180006FDC5");
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);

    [Theory]
    [InlineData(ModbusFloatOrder.BigEndian, "F7040C425E000041C800004156000056FC")]
    [InlineData(ModbusFloatOrder.WordSwap, "F7040C0000425E000041C800004156AE23")]
    [InlineData(ModbusFloatOrder.LittleEndian, "F7040C00005E420000C841000056417A31")]
    [InlineData(ModbusFloatOrder.ByteSwapInWords, "F7040C5E420000C84100005641000089F1")]
    public async Task Reads_environmental_values_from_one_response_and_preserves_both_frames(ModbusFloatOrder order, string hex)
    {
        var trace = new MemoryTraceSink();
        var exchangeId = Guid.NewGuid();
        var result = await ExchangeAsync(hex, trace, order, exchangeId);
        Assert.Equal(new Hf5aReading(55.5f, 25f, 13.375f), result.Reading);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(exchangeId, result.Receipt.OperationId);
        Assert.Equal(RequestFrame, trace.Snapshot()[0].Data.ToArray());
        Assert.Equal(Convert.FromHexString(hex), trace.Snapshot()[1].Data.ToArray());
    }

    [Fact]
    public async Task Reports_the_exception_with_no_readings()
    {
        var result = await ExchangeAsync("F7840222F3", new MemoryTraceSink());
        Assert.Null(result.Reading);
        Assert.Equal((byte)2, result.ModbusExceptionCode);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
    }

    [Theory]
    [InlineData("F7040C425E000041C800004156000056FD", "modbus.rtu.crc")]
    [InlineData("01040C425E000041C800004156000020BA", "modbus.rtu.correlation")]
    public async Task Rejects_invalid_or_foreign_frames_after_tracing(string hex, string code)
    {
        var trace = new MemoryTraceSink();
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => ExchangeAsync(hex, trace));
        Assert.Equal(code, error.Message);
        Assert.Equal(Convert.FromHexString(hex), trace.Snapshot()[1].Data.ToArray());
    }

    [Theory]
    [InlineData("F7040C425E000041C800007FC00000BB38", 55.5f, null, OperationState.Completed)]
    [InlineData("F7040C7FC0000041C80000415600003285", null, 13.375f, OperationState.Failed)]
    public async Task Keeps_available_channels_when_a_value_is_not_finite(string hex, float? rh, float? dewPoint, OperationState state)
    {
        var result = await ExchangeAsync(hex, new MemoryTraceSink());
        Assert.Equal(new Hf5aReading(rh, 25f, dewPoint), result.Reading);
        Assert.Equal(state, result.Receipt.State);
    }

    private static async Task<Hf5aResult> ExchangeAsync(string hex, MemoryTraceSink trace,
        ModbusFloatOrder order = ModbusFloatOrder.BigEndian, Guid? exchangeId = null)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        using var timeout = new CancellationTokenSource(Deadline);
        using var payload = JsonDocument.Parse("{}");
        var request = new OperationEnvelope(exchangeId ?? Guid.NewGuid(), Hf5aEnvironment.ReadEnvironment, 1,
            Hf5aEnvironment.ProfileId, Hf5aEnvironment.ProfileRevision, Hf5aEnvironment.InputContract, payload.RootElement);
        Assert.Equal(RequestFrame, Hf5aEnvironment.Prepare(request, 247).Bytes.ToArray());
        var pending = Hf5aEnvironment.ReadAsync(request, 247, order, host, trace, Deadline, timeout.Token);
        var command = new byte[RequestFrame.Length];
        var receiveCommand = instrument.ReadExactlyAsync(command, timeout.Token).AsTask();
        var first = await Task.WhenAny(receiveCommand, pending);
        await first;
        await receiveCommand;
        Assert.Equal(RequestFrame, command);
        var response = Convert.FromHexString(hex);
        await instrument.WriteAsync(response.AsMemory(0, 2), timeout.Token);
        await instrument.WriteAsync(response.AsMemory(2), timeout.Token);
        return await pending;
    }
}
