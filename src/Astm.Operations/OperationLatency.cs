using System.Diagnostics;

namespace Astm.Operations;

public enum OperationLatencyMode { Quick, Extended }

public enum OperationLatencyOutcome { Completed, TimedOut, ProtocolError, TransportError, OperationFailed, ResponseUnconfirmed }

public sealed record OperationLatencySample(TimeSpan Duration, OperationLatencyOutcome Outcome, string Code);

public sealed class OperationLatencyReport
{
    internal OperationLatencyReport(int requested, List<OperationLatencySample> samples)
    {
        Requested = requested;
        Samples = samples.AsReadOnly();
        var completed = samples.Where(sample => sample.Outcome == OperationLatencyOutcome.Completed)
            .Select(sample => sample.Duration).Order().ToArray();
        if (completed.Length == 0)
            return;

        Min = completed[0];
        Max = completed[^1];
        var middle = completed.Length / 2;
        Median = completed.Length % 2 == 0 ? (completed[middle - 1] + completed[middle]) / 2 : completed[middle];
        P95 = completed[(int)Math.Ceiling(completed.Length * 0.95) - 1];
    }

    public int Requested { get; }
    public IReadOnlyList<OperationLatencySample> Samples { get; }
    public TimeSpan? Min { get; }
    public TimeSpan? Median { get; }
    public TimeSpan? P95 { get; }
    public TimeSpan? Max { get; }
}

public static class OperationLatency
{
    /// <summary>Measures an executable query enabled by the profile for repeated diagnosis.</summary>
    /// <param name="definition">Profile definition of the selected operation.</param>
    /// <param name="execute">Executes one query with the supplied operation id and its own profile deadline. Returns a receipt of the interpreted result.</param>
    /// <param name="mode">Preset for sample count and spacing.</param>
    /// <param name="cancellationToken">Cancels the current operation and the remaining measurements.</param>
    public static Task<OperationLatencyReport> MeasureAsync(OperationDefinition definition,
        Func<Guid, CancellationToken, Task<OperationReceipt>> execute, OperationLatencyMode mode = OperationLatencyMode.Quick,
        CancellationToken cancellationToken = default) => mode switch
    {
        OperationLatencyMode.Quick => MeasureAsync(definition, execute, 3, cancellationToken: cancellationToken),
        OperationLatencyMode.Extended => MeasureAsync(definition, execute, 40, TimeSpan.FromMilliseconds(250), cancellationToken),
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    public static async Task<OperationLatencyReport> MeasureAsync(OperationDefinition definition,
        Func<Guid, CancellationToken, Task<OperationReceipt>> execute, int samples, TimeSpan? sampleInterval = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(execute);
        ArgumentOutOfRangeException.ThrowIfLessThan(samples, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(samples, 100);
        var interval = sampleInterval ?? TimeSpan.Zero;
        if (interval < TimeSpan.Zero || interval > TimeSpan.FromSeconds(30))
            throw new ArgumentOutOfRangeException(nameof(sampleInterval));

        const OperationCapabilities required = OperationCapabilities.Execute | OperationCapabilities.MeasureLatency;
        if (definition.Kind != OperationKind.Query || definition.Initiator != OperationInitiator.Host ||
            (definition.Capabilities & required) != required)
            throw new NotSupportedException("operation.latency.unsupported");

        var observed = new List<OperationLatencySample>(samples);
        for (var sample = 0; sample < samples; sample++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (sample > 0 && interval > TimeSpan.Zero)
                await Task.Delay(interval, cancellationToken).ConfigureAwait(false);

            var result = await MeasureSampleAsync(definition, execute, cancellationToken).ConfigureAwait(false);
            observed.Add(result);
            if (result.Outcome != OperationLatencyOutcome.Completed)
                break;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new(samples, observed);
    }

    private static async Task<OperationLatencySample> MeasureSampleAsync(OperationDefinition definition,
        Func<Guid, CancellationToken, Task<OperationReceipt>> execute, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var started = Stopwatch.GetTimestamp();
        try
        {
            var receipt = await execute(id, cancellationToken).ConfigureAwait(false);
            var elapsed = Stopwatch.GetElapsedTime(started);
            if (receipt.OperationId != id || receipt.Purpose != definition.Id || receipt.Scope != definition.CompletionScope)
                return new(elapsed, OperationLatencyOutcome.ResponseUnconfirmed, "operation.latency.receipt-mismatch");
            if (receipt.Evidence != OperationEvidence.DeviceReported)
                return new(elapsed, OperationLatencyOutcome.ResponseUnconfirmed, "operation.latency.device-response-required");
            return new(elapsed, receipt.State == OperationState.Completed
                ? OperationLatencyOutcome.Completed : OperationLatencyOutcome.OperationFailed, receipt.Code);
        }
        catch (TimeoutException)
        {
            return new(Stopwatch.GetElapsedTime(started), OperationLatencyOutcome.TimedOut, "operation.latency.timeout");
        }
        catch (InvalidDataException)
        {
            return new(Stopwatch.GetElapsedTime(started), OperationLatencyOutcome.ProtocolError, "operation.latency.invalid-response");
        }
        catch (IOException)
        {
            return new(Stopwatch.GetElapsedTime(started), OperationLatencyOutcome.TransportError, "operation.latency.transport-error");
        }
    }
}
