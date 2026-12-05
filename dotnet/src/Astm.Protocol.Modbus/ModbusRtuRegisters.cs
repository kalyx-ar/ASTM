using System.Buffers.Binary;
using Astm.Abstractions.Tracing;

namespace Astm.Protocol.Modbus;

public static class ModbusRtuInputRegisters
{
    public static byte[] EncodeRead(byte unitId, ushort address, ushort registerCount) =>
        ModbusRtuRegisters.EncodeRead(unitId, ModbusRegisterTable.Input, address, registerCount);

    /// <summary>Reads input registers on a synchronized, exclusive RTU stream opened by the host.</summary>
    public static Task<ModbusRegisterResponse> ReadAsync(byte unitId, ushort address, ushort registerCount,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default) =>
        ModbusRtuRegisters.ReadAsync(unitId, ModbusRegisterTable.Input, address, registerCount, transport, trace, timeout, cancellationToken);
}

public static class ModbusRtuRegisters
{
    public static byte[] EncodeRead(byte unitId, ModbusRegisterTable table, ushort address, ushort registerCount)
    {
        if (unitId is < 1 or > 247) throw new ArgumentOutOfRangeException(nameof(unitId));
        if (table is not (ModbusRegisterTable.Holding or ModbusRegisterTable.Input)) throw new ArgumentOutOfRangeException(nameof(table));
        if (registerCount is < 1 or > 125 || address + registerCount > 65_536)
            throw new ArgumentOutOfRangeException(nameof(registerCount));
        var request = new byte[8];
        request[0] = unitId;
        request[1] = (byte)table;
        BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(2), address);
        BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(4), registerCount);
        BinaryPrimitives.WriteUInt16LittleEndian(request.AsSpan(6), ComputeCrc(request.AsSpan(0, 6)));
        return request;
    }

    /// <summary>Reads holding or input registers on a synchronized, exclusive RTU stream opened by the host.</summary>
    public static async Task<ModbusRegisterResponse> ReadAsync(byte unitId, ModbusRegisterTable table, ushort address, ushort registerCount,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        if (!transport.CanRead || !transport.CanWrite) throw new ArgumentException("modbus.rtu.duplex", nameof(transport));
        var request = EncodeRead(unitId, table, address, registerCount);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var token = deadline.Token;
        token.ThrowIfCancellationRequested();
        trace.EnsureReady();
        try
        {
            trace.Write(TraceDirection.Transmitted, request, "modbus.rtu.query");
            await transport.WriteAsync(request, token).ConfigureAwait(false);
            await transport.FlushAsync(token).ConfigureAwait(false);
            return await ReadFrameAsync(unitId, (byte)table, registerCount * 2, transport, trace, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("modbus.rtu.timeout");
        }
    }

    private static async Task<ModbusRegisterResponse> ReadFrameAsync(byte unitId, byte function, int expectedBytes,
        Stream transport, ITraceSink trace, CancellationToken token)
    {
        var frame = new byte[255];
        var exceptionFunction = (byte)(function | 0x80);
        var received = 0;
        long sequence = -1;
        try
        {
            await ReadToAsync(3).ConfigureAwait(false);
            var total = frame[1] switch
            {
                var replyFunction when replyFunction == exceptionFunction => 5,
                var replyFunction when replyFunction == function && frame[2] is >= 2 and <= 250 && frame[2] % 2 == 0 => 5 + frame[2],
                _ => throw new InvalidDataException("modbus.rtu.reply-format")
            };
            await ReadToAsync(total).ConfigureAwait(false);
        }
        finally
        {
            if (received > 0) sequence = trace.Write(TraceDirection.Received, frame.AsSpan(0, received), "modbus.rtu.reply");
        }

        if (ComputeCrc(frame.AsSpan(0, received - 2)) != BinaryPrimitives.ReadUInt16LittleEndian(frame.AsSpan(received - 2)))
            throw new InvalidDataException("modbus.rtu.crc");
        if (frame[0] != unitId) throw new InvalidDataException("modbus.rtu.correlation");
        var reference = new TraceRef(trace.TraceId, sequence, sequence);
        if (frame[1] == exceptionFunction && frame[2] != 0)
            return new(ReadOnlyMemory<byte>.Empty, frame[2], reference);
        if (frame[1] != function || frame[2] != expectedBytes) throw new InvalidDataException("modbus.rtu.reply-format");
        return new(frame.AsMemory(3, expectedBytes), null, reference);

        async ValueTask ReadToAsync(int end)
        {
            while (received < end)
            {
                var read = await transport.ReadAsync(frame.AsMemory(received, end - received), token).ConfigureAwait(false);
                if (read == 0) throw new EndOfStreamException("modbus.rtu.incomplete");
                received += read;
            }
        }
    }

    private static ushort ComputeCrc(ReadOnlySpan<byte> bytes)
    {
        ushort crc = 0xFFFF;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
                crc = (ushort)((crc >> 1) ^ ((crc & 1) == 0 ? 0 : 0xA001));
        }
        return crc;
    }
}
