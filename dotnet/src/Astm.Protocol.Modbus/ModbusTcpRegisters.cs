using System.Buffers.Binary;
using Astm.Abstractions.Tracing;

namespace Astm.Protocol.Modbus;

public enum ModbusRegisterTable : byte { Holding = 3, Input = 4 }

public readonly record struct ModbusRegisterRequest(ushort TransactionId, byte UnitId,
    ModbusRegisterTable Table, ushort Address, ushort AddressCount);

public sealed record ModbusRegisterResponse(ReadOnlyMemory<byte> Data, byte? ExceptionCode, TraceRef Trace);

public static class ModbusTcpRegisters
{
    private const int HeaderSize = 7;
    private const int MaxFrameSize = 260;

    public static byte[] EncodeRead(ModbusRegisterRequest request)
    {
        if (request.Table is not (ModbusRegisterTable.Holding or ModbusRegisterTable.Input) ||
            request.AddressCount is < 1 or > 125 || request.Address + request.AddressCount > 65_536)
            throw new ArgumentException("modbus.read.request", nameof(request));

        var bytes = new byte[12];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, request.TransactionId);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(4), 6);
        bytes[6] = request.UnitId;
        bytes[7] = (byte)request.Table;
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(8), request.Address);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(10), request.AddressCount);
        return bytes;
    }

    /// <summary>Reads one request at a time on the caller's exclusive TCP stream, using the standard 8-bit byte count.</summary>
    public static async Task<ModbusRegisterResponse> ReadAsync(ModbusRegisterRequest request, int expectedDataBytes,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        if (expectedDataBytes is < 1 or > 250) throw new ArgumentOutOfRangeException(nameof(expectedDataBytes));
        if (!transport.CanRead || !transport.CanWrite) throw new ArgumentException("modbus.transport.duplex", nameof(transport));

        var query = EncodeRead(request);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var token = deadline.Token;
        token.ThrowIfCancellationRequested();
        trace.EnsureReady();

        try
        {
            trace.Write(TraceDirection.Transmitted, query, "modbus.tcp.query");
            await transport.WriteAsync(query, token).ConfigureAwait(false);
            await transport.FlushAsync(token).ConfigureAwait(false);
            return await ReadFrameAsync(request, expectedDataBytes, transport, trace, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("modbus.tcp.timeout");
        }
    }

    private static async Task<ModbusRegisterResponse> ReadFrameAsync(ModbusRegisterRequest request, int expectedBytes,
        Stream transport, ITraceSink trace, CancellationToken token)
    {
        var frame = new byte[MaxFrameSize];
        var received = 0;
        long sequence = -1;
        try
        {
            await ReadToAsync(HeaderSize).ConfigureAwait(false);
            var length = BinaryPrimitives.ReadUInt16BigEndian(frame.AsSpan(4));
            if (length is < 3 or > MaxFrameSize - HeaderSize + 1)
                throw new InvalidDataException("modbus.tcp.length");
            await ReadToAsync(HeaderSize + length - 1).ConfigureAwait(false);
        }
        finally
        {
            if (received > 0) sequence = trace.Write(TraceDirection.Received, frame.AsSpan(0, received), "modbus.tcp.reply");
        }

        if (BinaryPrimitives.ReadUInt16BigEndian(frame) != request.TransactionId ||
            BinaryPrimitives.ReadUInt16BigEndian(frame.AsSpan(2)) != 0 || frame[6] != request.UnitId)
            throw new InvalidDataException("modbus.tcp.correlation");

        var reference = new TraceRef(trace.TraceId, sequence, sequence);
        var function = (byte)request.Table;
        if (frame[7] == (function | 0x80) && received == HeaderSize + 2 && frame[8] != 0)
            return new(ReadOnlyMemory<byte>.Empty, frame[8], reference);
        if (frame[7] != function || frame[8] != expectedBytes || received != HeaderSize + 2 + expectedBytes)
            throw new InvalidDataException("modbus.tcp.reply-format");
        return new(frame.AsMemory(HeaderSize + 2, expectedBytes), null, reference);

        async ValueTask ReadToAsync(int end)
        {
            while (received < end)
            {
                var read = await transport.ReadAsync(frame.AsMemory(received, end - received), token).ConfigureAwait(false);
                if (read == 0) throw new EndOfStreamException("modbus.tcp.incomplete");
                received += read;
            }
        }
    }
}
