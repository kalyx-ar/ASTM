using System.Text;
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Mark10.Tt01;
using Astm.Runtime.Tracing;
using Astm.Testing;

namespace Astm.Tests.Industrial;

public sealed class Tt01Tests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);

    [Theory]
    [InlineData("-18.78 lbFin", Tt01Polarity.Standard, Tt01Mode.PeakCounterClockwise, TorqueDirection.CounterClockwise)]
    [InlineData("4.285 Nm", Tt01Polarity.Standard, Tt01Mode.PeakClockwise, TorqueDirection.Clockwise)]
    [InlineData("-4.285 Nm", Tt01Polarity.Inverted, Tt01Mode.PeakClockwise, TorqueDirection.Clockwise)]
    [InlineData("4.285 Nm", Tt01Polarity.Omitted, Tt01Mode.PeakCounterClockwise, null)]
    [InlineData("-18.78 lbFin", Tt01Polarity.Unspecified, Tt01Mode.Unspecified, null)]
    [InlineData("0 Ncm", Tt01Polarity.Standard, Tt01Mode.RealTime, null)]
    public async Task Reads_displayed_torque_and_resolves_direction_only_with_known_polarity(string reply,
        Tt01Polarity polarity, Tt01Mode mode, TorqueDirection? direction)
    {
        var trace = new MemoryTraceSink();
        var exchangeId = Guid.NewGuid();
        var result = await ExchangeAsync(exchangeId, reply, trace, polarity, mode);
        var fields = reply.Split(' ');
        Assert.Equal(fields[0], result.Reading?.OriginalValue);
        Assert.Equal(fields[1], result.Reading?.Unit);
        Assert.Equal(direction, result.Reading?.Direction);
        Assert.Equal(mode, result.Reading?.ConfiguredMode);
        Assert.Equal(exchangeId, result.Receipt.OperationId);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(reply + "\r\n", Encoding.ASCII.GetString(trace.Snapshot()[1].Data.Span));
    }

    [Fact]
    public async Task Records_the_documented_device_error()
    {
        var result = await ExchangeAsync(Guid.NewGuid(), "*10", new MemoryTraceSink());
        Assert.Null(result.Reading);
        Assert.Equal("*10", result.DeviceError);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
    }

    [Theory]
    [InlineData("5.0", "tt01.reply.numeric-with-unit-required")]
    [InlineData("5.0 N", "tt01.reply.numeric-with-unit-required")]
    [InlineData("-5.0 Nm", "tt01.reply.polarity-mismatch")]
    public async Task Traces_a_result_before_rejecting_incompatible_output(string reply, string error)
    {
        var trace = new MemoryTraceSink();
        var failed = await Assert.ThrowsAsync<InvalidDataException>(() =>
            ExchangeAsync(Guid.NewGuid(), reply, trace, Tt01Polarity.Omitted));
        Assert.Equal(error, failed.Message);
        Assert.Equal(reply + "\r\n", Encoding.ASCII.GetString(trace.Snapshot()[1].Data.Span));
    }

    private static async Task<Tt01Result> ExchangeAsync(Guid exchangeId, string reply, MemoryTraceSink trace,
        Tt01Polarity polarity = Tt01Polarity.Unspecified, Tt01Mode mode = Tt01Mode.Unspecified)
    {
        var (host, gauge) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var gaugeStream = gauge;
        using var deadline = new CancellationTokenSource(Deadline);
        using var payload = JsonDocument.Parse("{}");
        var request = new OperationEnvelope(exchangeId, Tt01CapTorque.ReadDisplayedTorque, 1, Tt01CapTorque.ProfileId,
            Tt01CapTorque.ProfileRevision, Tt01CapTorque.InputContract, payload.RootElement);
        var pending = Tt01CapTorque.ReadAsync(request, host, trace, Deadline, polarity, mode, deadline.Token);
        var command = new byte[2];
        var receiveCommand = gauge.ReadExactlyAsync(command, deadline.Token).AsTask();
        var first = await Task.WhenAny(receiveCommand, pending);
        await first;
        await receiveCommand;
        Assert.Equal("?\r", Encoding.ASCII.GetString(command));
        await gauge.WriteAsync(Encoding.ASCII.GetBytes(reply), deadline.Token);
        await gauge.WriteAsync("\r\n"u8.ToArray(), deadline.Token);
        return await pending;
    }
}
