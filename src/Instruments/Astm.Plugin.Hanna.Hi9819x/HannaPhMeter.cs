using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;

namespace Astm.Plugin.Hanna.Hi9819x;

public enum HannaRangeStatus { InRange, OverRange, UnderRange }

public sealed record HannaPhReading(int ResolutionDigits, byte MeterStatus, HannaRangeStatus PhStatus, decimal? Ph, string OriginalPh,
    HannaRangeStatus MillivoltStatus, decimal? Millivolts, string OriginalMillivolts, decimal Celsius, string OriginalCelsius)
{
    public bool TemperatureProbeConnected => (MeterStatus & 0x10) != 0;
    public bool OutOfCalibrationRange => (MeterStatus & 0x04) != 0;
}

public sealed record HannaPhResult(HannaPhReading? Reading, OperationReceipt Receipt, TraceRef Trace);

/// <summary>Reads HI98190 or HI98191 using the RAS USB terminal command in a pH measurement mode.</summary>
public static class HannaPhMeter
{
    public const string ProfileId = "hanna.hi98190-hi98191.usb-ras";
    public const string Revision = "1.0.0";
    public const string ReadPh = "water.ph.read-hanna";
    public static OperationContractReference Input { get; } = new("hanna.hi9819x.ras.input", 1);
    private const int PhPayloadSize = 2 + 2 + 2 + 11 + 7 + 7;
    private const int MaxFrameSize = 1 + PhPayloadSize + 2 + 1;

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadPh, 1, OperationKind.Query, Input, null, OperationCapabilities.Prepare | OperationCapabilities.Execute |
            OperationCapabilities.MeasureLatency, OperationCompletionScope.MessageExchange, ProfileId, Revision,
            ["Hanna Instruments MAN98191, PC Interface pp. 49–51 and response notes p. 54: https://www.hannainst.com/hubfs/product-manuals/MAN98191_05_19.pdf#page=49"])],
        [new(Input, new(OperationDataKind.Object))]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(Input), request.Data).Count != 0)
            throw new ArgumentException("hanna.ras.request", nameof(request));
        return new(request, definition, "hanna-ras", "\u0010RAS\r"u8);
    }

    /// <summary>Uses the instrument's exclusive, synchronized USB terminal stream.</summary>
    public static async Task<HannaPhResult> ReadAsync(OperationEnvelope request, Stream transport, ITraceSink trace,
        TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        var operation = Prepare(request);
        if (!transport.CanRead || !transport.CanWrite) throw new ArgumentException("hanna.ras.transport", nameof(transport));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var token = deadline.Token;
        token.ThrowIfCancellationRequested();
        trace.EnsureReady();
        try
        {
            var command = operation.Bytes;
            trace.Write(TraceDirection.Transmitted, command.Span);
            await transport.WriteAsync(command, token).ConfigureAwait(false);
            await transport.FlushAsync(token).ConfigureAwait(false);
            var (frame, reference) = await ReadFrameAsync(transport, trace, token).ConfigureAwait(false);
            var (reading, code) = Decode(frame);
            var receipt = new OperationReceipt(request.OperationId, operation.Definition.Id, reading?.Ph is not null
                ? OperationState.Completed : OperationState.Failed, operation.Definition.CompletionScope, OperationEvidence.DeviceReported,
                true, reference.LastSequence, code);
            return new(reading, receipt, reference);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("hanna.ras.timeout");
        }
    }

    private static async Task<(byte[] Frame, TraceRef Trace)> ReadFrameAsync(Stream stream, ITraceSink trace, CancellationToken token)
    {
        var buffer = new byte[MaxFrameSize];
        var count = 0;
        long sequence = -1;
        try
        {
            while (count < buffer.Length)
            {
                if (await stream.ReadAsync(buffer.AsMemory(count, 1), token).ConfigureAwait(false) == 0)
                    throw new EndOfStreamException("hanna.ras.incomplete");
                var next = buffer[count++];
                if (count == 1 && next != 0x02)
                    throw new InvalidDataException("hanna.ras.start");
                if (next == 0x03) break;
            }
        }
        finally
        {
            if (count > 0) sequence = trace.Write(TraceDirection.Received, buffer.AsSpan(0, count));
        }
        if (count < 3 || buffer[count - 1] != 0x03)
            throw new InvalidDataException("hanna.ras.framing");
        return (buffer[..count], new(trace.TraceId, sequence, sequence));
    }

    private static (HannaPhReading? Reading, string Code) Decode(ReadOnlySpan<byte> frame)
    {
        if (frame.Length == 3 && frame[1] is 0x15 or 0x18)
            return (null, frame[1] == 0x15 ? "hanna.ras.nak" : "hanna.ras.cancelled");
        if (frame.Length < 5) throw new InvalidDataException("hanna.ras.framing");
        var data = frame[1..^3];
        var sum = 0;
        foreach (var value in data)
        {
            if (value is < 0x20 or > 0x7E) throw new InvalidDataException("hanna.ras.encoding");
            sum += value;
        }
        var checksum = Encoding.ASCII.GetString(frame[^3..^1]);
        if (!byte.TryParse(checksum, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var expected) || expected != (sum & 0xFF))
            throw new InvalidDataException("hanna.ras.checksum");

        var text = Encoding.ASCII.GetString(data);
        if (text is "Err3" or "Err4" or "Err6" or "Err8" or "Err9")
            return (null, "hanna.ras." + text);
        if (text.Length != PhPayloadSize || text[0] != '0' || text[1] is < '0' or > '2')
            throw new InvalidDataException("hanna.ras.mode");
        if (!byte.TryParse(text.AsSpan(2, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var status))
            throw new InvalidDataException("hanna.ras.meter-status");

        var primary = Range(text[4]);
        var secondary = Range(text[5]);
        var ph = text.Substring(6, 11);
        var millivolts = text.Substring(17, 7);
        var celsius = text.Substring(24, 7);
        return (new(3 - (text[1] - '0'), status, primary, InRangeNumber(ph, primary), ph,
            secondary, InRangeNumber(millivolts, secondary), millivolts, Number(celsius), celsius),
            primary == HannaRangeStatus.InRange ? "hanna.ras.received" : "hanna.ras.ph-out-of-range");
    }

    private static HannaRangeStatus Range(char code) => code switch
    {
        'R' => HannaRangeStatus.InRange,
        'O' => HannaRangeStatus.OverRange,
        'U' => HannaRangeStatus.UnderRange,
        _ => throw new InvalidDataException("hanna.ras.range-status")
    };

    private static decimal Number(string text) =>
        decimal.TryParse(text.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
            CultureInfo.InvariantCulture, out var result) ? result : throw new InvalidDataException("hanna.ras.number");

    private static decimal? InRangeNumber(string text, HannaRangeStatus status) =>
        status == HannaRangeStatus.InRange ? Number(text) : null;
}
