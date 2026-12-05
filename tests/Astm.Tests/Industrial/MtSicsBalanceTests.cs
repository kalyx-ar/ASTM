using System.Text;
using System.Text.Json;
using Astm.Abstractions.Tracing;
using Astm.Diagnostics;
using Astm.Operations;
using Astm.Plugin.MettlerToledo.MtSics;
using Astm.Runtime.Tracing;
using Astm.Testing;
using Astm.Tests.PortGate;

namespace Astm.Tests.Industrial;

public sealed class MtSicsBalanceTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);

    [Fact]
    public void Neutral_catalog_prepares_the_query_and_rejects_incompatible_or_mutating_input()
    {
        var request = Request();
        var prepared = MtSicsBalance.Prepare(request);
        Assert.Equal("S\r\n"u8.ToArray(), prepared.Bytes.ToArray());
        Assert.Equal(OperationKind.Query, prepared.Definition.Kind);
        Assert.Throws<OperationCompatibilityException>(() => MtSicsBalance.Prepare(request with { ProfileRevision = "2.0.0" }));
        Assert.Throws<ArgumentException>(() => MtSicsBalance.Prepare(request with { Data = Json("{\"command\":\"T\"}") }));

        var output = MtSicsBalance.Catalog.Resolve(MtSicsBalance.OutputContract);
        Assert.Empty(OperationDataValidator.Validate(output, Json("{\"value\":-14.25,\"originalValue\":\"-14.250\",\"unit\":\"g\"}")));
        Assert.DoesNotContain(typeof(MtSicsBalance).Assembly.GetReferencedAssemblies(), assembly =>
            assembly.Name is "Astm.Formats.Medical" or "Astm.Runtime" or "PortGate.Client");
    }

    [Fact]
    public async Task Stable_weight_keeps_precision_unit_and_original_bytes_across_fragmented_reads()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        using var deadline = new CancellationTokenSource(Deadline);
        var trace = new MemoryTraceSink();
        var request = Request();

        var reading = MtSicsBalance.ReadAsync(request, host, trace, Deadline, deadline.Token);
        var command = new byte[3];
        await instrument.ReadExactlyAsync(command, deadline.Token);
        Assert.Equal("S\r\n"u8.ToArray(), command);
        await instrument.WriteAsync("S S    -14."u8.ToArray(), deadline.Token);
        await instrument.WriteAsync("250 g\r"u8.ToArray(), deadline.Token);
        await instrument.WriteAsync("\n"u8.ToArray(), deadline.Token);

        var result = await reading;
        Assert.Equal(new StableWeight(-14.250m, "-14.250", "g"), result.Weight);
        Assert.Equal(request.OperationId, result.Receipt.OperationId);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(OperationEvidence.DeviceReported, result.Receipt.Evidence);
        var entries = trace.Snapshot();
        Assert.Equal(TraceDirection.Transmitted, entries[0].Direction);
        var received = Assert.Single(entries, entry => entry.Direction == TraceDirection.Received);
        Assert.Equal("S S    -14.250 g\r\n"u8.ToArray(), received.Data.ToArray());
        Assert.Equal(new TraceRef(trace.TraceId, received.Sequence, received.Sequence), result.Trace);
    }

    [Theory]
    [InlineData("S I", "mt-sics.weight.unavailable")]
    [InlineData("S L", "mt-sics.weight.rejected")]
    [InlineData("S +", "mt-sics.weight.overload")]
    [InlineData("S -", "mt-sics.weight.underload")]
    public async Task Device_status_returns_evidence_without_a_numeric_reading(string line, string code)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var resultTask = MtSicsBalance.ReadAsync(Request(), host, new MemoryTraceSink(), Deadline);
        await instrument.WriteAsync(Encoding.ASCII.GetBytes(line + "\r\n"));
        var result = await resultTask;
        Assert.Null(result.Weight);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
        Assert.Equal(code, result.Receipt.Code);
    }

    [Theory]
    [InlineData("S D     14.250 g\r\n", "mt-sics.reply.unrecognized")]
    [InlineData("S S     14,250 g\r\n", "mt-sics.reply.unrecognized")]
    [InlineData("S S     14.250\0 g\r\n", "mt-sics.reply.encoding")]
    [InlineData("S S     14.250 g\n", "mt-sics.reply.framing")]
    [InlineData("S S 123456789012345678901234567890 g\r\n", "mt-sics.reply.framing")]
    public async Task Malformed_response_preserves_received_bytes_but_cannot_be_used(string line, string code)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        var resultTask = MtSicsBalance.ReadAsync(Request(), host, trace, Deadline);
        await instrument.WriteAsync(Encoding.ASCII.GetBytes(line));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => resultTask);
        Assert.Equal(code, error.Message);
        Assert.NotEmpty(Assert.Single(trace.Snapshot(), entry => entry.Direction == TraceDirection.Received).Data.ToArray());
    }

    [Fact]
    public async Task Deadline_preserves_partial_response_and_reports_timeout()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        await instrument.WriteAsync("S S "u8.ToArray());
        await Assert.ThrowsAsync<TimeoutException>(() => MtSicsBalance.ReadAsync(Request(), host, trace, TimeSpan.FromMilliseconds(250)));
        var received = Assert.Single(trace.Snapshot(), entry => entry.Direction == TraceDirection.Received);
        Assert.Equal("S S "u8.ToArray(), received.Data.ToArray());
    }

    [Fact]
    public async Task Caller_cancellation_remains_distinct_from_instrument_timeout()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        using var caller = new CancellationTokenSource();
        using var deadline = new CancellationTokenSource(Deadline);
        var result = MtSicsBalance.ReadAsync(Request(), host, new MemoryTraceSink(), Deadline, caller.Token);
        await instrument.ReadExactlyAsync(new byte[3], deadline.Token);
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
    }

    [Fact]
    public async Task Operation_latency_measures_three_valid_interpreted_replies_and_traces_each_exchange()
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        using var deadline = new CancellationTokenSource(Deadline);
        await AssertMeasuredOperationAsync(host, instrument, deadline.Token);
    }

    [PortGateFact]
    public async Task Operation_latency_reaches_a_simulated_instrument_through_the_native_tunnel()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await PortGateBench.RunAsync(PortGateProcess.Executable()!, new Astm.Abstractions.Transport.SerialSettings(),
            async (host, peer, token) =>
            {
                await AssertMeasuredOperationAsync(host, peer, token);
                return true;
            }, deadline.Token);
    }

    private static async Task AssertMeasuredOperationAsync(Stream host, Stream instrument, CancellationToken token)
    {
        var trace = new MemoryTraceSink();
        var measure = MtSicsBalance.MeasureLatencyAsync(host, trace, Deadline, cancellationToken: token);
        for (var sample = 0; sample < 3; sample++)
        {
            var command = new byte[3];
            await instrument.ReadExactlyAsync(command, token);
            Assert.Equal("S\r\n"u8.ToArray(), command);
            await instrument.WriteAsync("S S    -14.250 g\r\n"u8.ToArray(), token);
        }

        var report = await measure;
        Assert.Equal(3, report.Requested);
        Assert.Equal(3, report.Samples.Count);
        Assert.All(report.Samples, sample => Assert.Equal(OperationLatencyOutcome.Completed, sample.Outcome));
        Assert.NotNull(report.P95);
        Assert.Equal(6, trace.Snapshot().Count);
    }

    [Theory]
    [InlineData("", OperationLatencyOutcome.TimedOut)]
    [InlineData("S S ??? g\r\n", OperationLatencyOutcome.ProtocolError)]
    [InlineData("S I\r\n", OperationLatencyOutcome.OperationFailed)]
    public async Task Operation_latency_stops_after_an_unconfirmed_exchange(string reply, OperationLatencyOutcome outcome)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        var trace = new MemoryTraceSink();
        using var deadline = new CancellationTokenSource(Deadline);
        var measure = MtSicsBalance.MeasureLatencyAsync(host, trace, TimeSpan.FromMilliseconds(500), cancellationToken: deadline.Token);
        await instrument.ReadExactlyAsync(new byte[3], deadline.Token);
        if (reply.Length != 0)
            await instrument.WriteAsync(Encoding.ASCII.GetBytes(reply), deadline.Token);

        var report = await measure;
        Assert.Equal(3, report.Requested);
        Assert.Equal(outcome, Assert.Single(report.Samples).Outcome);
        Assert.Null(report.P95);
        Assert.Single(trace.Snapshot(), entry => entry.Direction == TraceDirection.Transmitted);
    }

    [Fact]
    public async Task Operation_latency_rejects_unmarked_queries_and_acknowledgements()
    {
        var definition = MtSicsBalance.Prepare(Request()).Definition;
        Task<OperationReceipt> Ack(Guid id, CancellationToken token) => Task.FromResult(new OperationReceipt(id, definition.Id,
            OperationState.Completed, definition.CompletionScope, OperationEvidence.MessageAcknowledged, true, 1, "ack"));

        await Assert.ThrowsAsync<NotSupportedException>(() => OperationLatency.MeasureAsync(
            definition with { Capabilities = OperationCapabilities.Execute }, Ack));
        var report = await OperationLatency.MeasureAsync(definition, Ack);
        Assert.Equal(OperationLatencyOutcome.ResponseUnconfirmed, Assert.Single(report.Samples).Outcome);
        Assert.Null(report.Median);
    }

    private static OperationEnvelope Request() => new(Guid.NewGuid(), MtSicsBalance.ReadStableWeight, 1,
        MtSicsBalance.ProfileId, MtSicsBalance.ProfileRevision, MtSicsBalance.InputContract, Json("{}"));

    private static JsonElement Json(string json) => JsonSerializer.Deserialize<JsonElement>(json);
}
