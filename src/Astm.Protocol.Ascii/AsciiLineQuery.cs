using System.Text;
using Astm.Abstractions.Tracing;

namespace Astm.Protocol.Ascii;

public sealed record AsciiLineReply(string Line, TraceRef Trace);

public static class AsciiLineQuery
{
    /// <summary>Reads one LF-terminated reply from the caller's synchronized stream. The response budget includes any skipped lines.</summary>
    public static Task<AsciiLineReply> ExchangeAsync(ReadOnlyMemory<byte> command, Stream transport, ITraceSink trace,
        TimeSpan timeout, int maxResponseBytes, CancellationToken cancellationToken = default, Func<string, bool>? skipLine = null) =>
        CommunicateAsync(command, transport, trace, timeout, maxResponseBytes, cancellationToken, skipLine, 0x0A);

    /// <summary>Captures an unsolicited LF-terminated line. The receive stream can be read-only.</summary>
    public static Task<AsciiLineReply> ReceiveAsync(Stream transport, ITraceSink trace, TimeSpan timeout, int maxResponseBytes,
        CancellationToken cancellationToken = default) =>
        CommunicateAsync(null, transport, trace, timeout, maxResponseBytes, cancellationToken, null, 0x0A);

    /// <summary>Exchanges CR-terminated lines with equipment that uses carriage return alone.</summary>
    public static Task<AsciiLineReply> ExchangeCarriageReturnAsync(ReadOnlyMemory<byte> command, Stream transport, ITraceSink trace,
        TimeSpan timeout, int maxResponseBytes, CancellationToken cancellationToken = default, Func<string, bool>? skipLine = null) =>
        CommunicateAsync(command, transport, trace, timeout, maxResponseBytes, cancellationToken, skipLine, 0x0D);

    private static async Task<AsciiLineReply> CommunicateAsync(ReadOnlyMemory<byte>? command, Stream transport, ITraceSink trace,
        TimeSpan timeout, int maxResponseBytes, CancellationToken cancellationToken, Func<string, bool>? skipLine, byte terminator)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        if (maxResponseBytes is < 1 or > 65_536) throw new ArgumentOutOfRangeException(nameof(maxResponseBytes));
        if (command is { } query && (query.IsEmpty || !System.Text.Ascii.IsValid(query.Span)))
            throw new ArgumentException("ascii.query.command", nameof(command));
        if (!transport.CanRead || (command.HasValue && !transport.CanWrite))
            throw new ArgumentException(command.HasValue ? "ascii.query.duplex" : "ascii.receive.read", nameof(transport));

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var token = deadline.Token;
        token.ThrowIfCancellationRequested();
        trace.EnsureReady();

        try
        {
            if (command is { } bytes)
            {
                trace.Write(TraceDirection.Transmitted, bytes.Span);
                await transport.WriteAsync(bytes, token).ConfigureAwait(false);
                await transport.FlushAsync(token).ConfigureAwait(false);
            }
            return await ReadReplyAsync(transport, trace, maxResponseBytes, skipLine, terminator, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("ascii.reply.timeout");
        }
    }

    private static async Task<AsciiLineReply> ReadReplyAsync(Stream transport, ITraceSink trace, int limit,
        Func<string, bool>? skipLine, byte terminator, CancellationToken token)
    {
        var bytes = new byte[limit];
        var received = 0;
        var start = 0;
        string? line = null;
        long sequence = -1;
        try
        {
            while (received < bytes.Length)
            {
                if (await transport.ReadAsync(bytes.AsMemory(received, 1), token).ConfigureAwait(false) == 0)
                    throw new EndOfStreamException("ascii.reply.incomplete");
                if (bytes[received++] != terminator) continue;

                var candidate = DecodeLine(bytes.AsSpan(start, received - start - 1));
                if (skipLine?.Invoke(candidate) != true)
                {
                    line = candidate;
                    break;
                }
                start = received;
            }
        }
        finally
        {
            if (received > 0) sequence = trace.Write(TraceDirection.Received, bytes.AsSpan(0, received));
        }

        if (line is null) throw new InvalidDataException("ascii.reply.line-limit");
        return new(line, new(trace.TraceId, sequence, sequence));
    }

    private static string DecodeLine(ReadOnlySpan<byte> line)
    {
        if (!line.IsEmpty && line[^1] == (byte)'\r') line = line[..^1];
        foreach (var value in line)
        {
            if (value != (byte)'\t' && (value < (byte)' ' || value > (byte)'~'))
                throw new InvalidDataException("ascii.reply.encoding");
        }
        return Encoding.ASCII.GetString(line);
    }
}
