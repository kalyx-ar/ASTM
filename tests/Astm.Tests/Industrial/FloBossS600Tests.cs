using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Plugin.Emerson.FloBoss;
using Astm.Protocol.Modbus;
using Astm.Runtime.Tracing;
using Astm.Testing;
using Astm.Transport;

namespace Astm.Tests.Industrial;

public sealed class FloBossS600Tests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);
    private static readonly FloBossPoint Flow = new("configured-flow", 7, ModbusRegisterTable.Input, 0x1234, 2, FloBossDataFormat.Float, "m³/h");
    private const ushort Transaction = 0xBEEF;

    [Theory]
    [InlineData(FloBossDataFormat.EnronInt16, 1, "FFEF", -17)]
    [InlineData(FloBossDataFormat.EnronInt32, 2, "FFFEDCBB", -74565)]
    [InlineData(FloBossDataFormat.Float, 1, "42F70000", 123.5)]
    [InlineData(FloBossDataFormat.RosemountFloat, 2, "000042F7", 123.5)]
    [InlineData(FloBossDataFormat.Double, 4, "405EE00000000000", 123.5)]
    public async Task Reads_configured_point_preserving_wire_order_transaction_and_trace(FloBossDataFormat format,
        ushort addresses, string wire, double expected)
    {
        var point = Flow with { Format = format, AddressesPerItem = addresses };
        var bytes = Convert.FromHexString(wire);
        var operation = Request();
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        using var deadline = new CancellationTokenSource(Deadline);
        var trace = new MemoryTraceSink();

        var resultTask = FloBossS600.ReadAsync(operation, point, Transaction, host, trace, Deadline, deadline.Token);
        var command = new byte[12];
        await instrument.ReadExactlyAsync(command, deadline.Token);
        Assert.Equal(Convert.FromHexString($"BEEF0000000607041234{addresses:X4}"), command);
        var reply = Frame(4, [(byte)bytes.Length, .. bytes]);
        await instrument.WriteAsync(reply.AsMemory(0, 5), deadline.Token);
        await instrument.WriteAsync(reply.AsMemory(5, 4), deadline.Token);
        await instrument.WriteAsync(reply.AsMemory(9), deadline.Token);

        var result = await resultTask;
        Assert.Equal(new FloBossReading(point.Id, expected, point.Unit, wire), result.Reading);
        Assert.Equal(operation.OperationId, result.Receipt.OperationId);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        var received = Assert.Single(trace.Snapshot(), entry => entry.Direction == TraceDirection.Received);
        Assert.Equal(reply, received.Data.ToArray());
        Assert.Equal(received.Sequence, result.Trace.FirstSequence);
    }

    [Fact]
    public void Prepare_allows_only_configured_reads_and_checks_address_width()
    {
        var request = Request();
        var point = Flow with { Table = ModbusRegisterTable.Holding };
        Assert.Equal(Convert.FromHexString("BEEF00000006070312340002"), FloBossS600.Prepare(request, point, Transaction).Bytes.ToArray());
        Assert.Throws<OperationCompatibilityException>(() => FloBossS600.Prepare(request with { ProfileRevision = "2.0.0" }, point, Transaction));
        Assert.Throws<ArgumentException>(() => FloBossS600.Prepare(request, point with { Table = (ModbusRegisterTable)6 }, Transaction));
        Assert.Throws<ArgumentException>(() => FloBossS600.Prepare(request, point with { Address = ushort.MaxValue }, Transaction));
        Assert.Throws<ArgumentException>(() => FloBossS600.Prepare(request, point with { AddressesPerItem = 3 }, Transaction));
    }

    [Fact]
    public async Task Local_tcp_provider_delivers_a_point_without_a_device_specific_transport()
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        using var deadline = new CancellationTokenSource(Deadline);
        var port = ((IPEndPoint)server.LocalEndpoint).Port;
        await using var stream = await new LocalTransportProvider().OpenAsync(
            new TcpClientTarget("flo-test", new TcpEndpoint("127.0.0.1", port)), deadline.Token);
        using var instrument = await server.AcceptTcpClientAsync(deadline.Token);
        using var instrumentStream = instrument.GetStream();
        var resultTask = FloBossS600.ReadAsync(Request(), Flow, Transaction, stream, new MemoryTraceSink(), Deadline, deadline.Token);

        var command = new byte[12];
        await instrumentStream.ReadExactlyAsync(command, deadline.Token);
        Assert.Equal(Convert.FromHexString("BEEF00000006070412340002"), command);
        await instrumentStream.WriteAsync(Frame(4, Convert.FromHexString("0442F70000")), deadline.Token);
        Assert.Equal(123.5, (await resultTask).Reading?.Value);
    }

    [Fact]
    public async Task Device_exception_returns_a_failed_receipt_without_a_reading()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var resultTask = FloBossS600.ReadAsync(Request(), Flow, Transaction, host, new MemoryTraceSink(), Deadline);
        await instrument.WriteAsync(Frame(0x84, [2]));
        var result = await resultTask;
        Assert.Null(result.Reading);
        Assert.Equal((byte)2, result.ModbusExceptionCode);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
    }

    [Theory]
    [InlineData("00010000000707040442F70000", "modbus.tcp.correlation")]
    [InlineData("BEEF0001000707040442F70000", "modbus.tcp.correlation")]
    [InlineData("BEEF0000000708040442F70000", "modbus.tcp.correlation")]
    [InlineData("BEEF0000000707030442F70000", "modbus.tcp.reply-format")]
    [InlineData("BEEF0000000707040242F70000", "modbus.tcp.reply-format")]
    [InlineData("BEEF0000FFFF07", "modbus.tcp.length")]
    [InlineData("BEEF000000070704047F800000", "floboss.point.value")]
    public async Task Invalid_framing_correlation_or_number_cannot_be_published(string wire, string code)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        var resultTask = FloBossS600.ReadAsync(Request(), Flow, Transaction, host, trace, Deadline);
        var reply = Convert.FromHexString(wire);
        await instrument.WriteAsync(reply);
        var failure = await Assert.ThrowsAsync<InvalidDataException>(() => resultTask);
        Assert.Equal(code, failure.Message);
        Assert.Equal(reply, Assert.Single(trace.Snapshot(), entry => entry.Direction == TraceDirection.Received).Data.ToArray());
    }

    [Fact]
    public async Task Timeout_preserves_partial_mbap_header()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        byte[] partial = [0xBE, 0xEF, 0];
        await instrument.WriteAsync(partial);
        await Assert.ThrowsAsync<TimeoutException>(() =>
            FloBossS600.ReadAsync(Request(), Flow, Transaction, host, trace, TimeSpan.FromMilliseconds(250)));
        Assert.Equal(partial, Assert.Single(trace.Snapshot(), entry => entry.Direction == TraceDirection.Received).Data.ToArray());
    }

    private static byte[] Frame(byte function, byte[] payload)
    {
        byte[] frame = [0xBE, 0xEF, 0, 0, 0, 0, 7, function, .. payload];
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(4), (ushort)(2 + payload.Length));
        return frame;
    }

    private static OperationEnvelope Request() => new(Guid.NewGuid(), FloBossS600.ReadPoint, 1, FloBossS600.ProfileId,
        FloBossS600.ProfileRevision, FloBossS600.InputContract, JsonSerializer.Deserialize<JsonElement>("{}"));
}
