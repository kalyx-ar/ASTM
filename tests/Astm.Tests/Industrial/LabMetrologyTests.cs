using System.Text;
using System.Text.Json;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Plugin.Fluke.ReferenceThermometer;
using Astm.Plugin.Kern.Dab;
using Astm.Plugin.Mitutoyo.Litematic;
using Astm.Runtime.Tracing;
using Astm.Testing;

namespace Astm.Tests.Industrial;

public sealed class LabMetrologyTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);
    private const string KernReport = "MOISTURE DETERMINATION (3)\r\nMachine Type: DAB 100-3\r\nHeating Mode: STANDARD\r\n" +
        "Stop Mode: AUTO STOP\r\nHeating Temp: 120 °C\r\nTime elapsed: 03:52\r\nWet W: 10.145 g\r\nDry W: 10.010 g\r\nMoisture: 1.32 %M\r\n";

    [Theory]
    [InlineData(1, 'N', LitematicDisplayMode.Current, LitematicLengthUnit.Millimetre, "mm", "+00012.345")]
    [InlineData(9, 'X', LitematicDisplayMode.Maximum, LitematicLengthUnit.Inch, "in", "+0.0123456")]
    [InlineData(21, 'M', LitematicDisplayMode.Minimum, LitematicLengthUnit.Millimetre, "mm", "-00.123456")]
    [InlineData(99, 'W', LitematicDisplayMode.TotalIndicatorReading, LitematicLengthUnit.Millimetre, "mm", "+01234.567")]
    public async Task Litematic_preserves_the_address_display_mode_and_verified_unit(int channel, char letter,
        LitematicDisplayMode mode, LitematicLengthUnit configuredUnit, string unit, string original)
    {
        var (host, device) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var deviceStream = device;
        using var deadline = new CancellationTokenSource(Deadline);
        var trace = new MemoryTraceSink();
        var request = LitematicRequest();
        var response = FormattableString.Invariant($"G{letter}{channel:00},{original}\r\n");
        var task = LitematicGauge.ReadAsync(request, channel, configuredUnit, host, trace, Deadline, deadline.Token);
        await ExchangeAsync(device, FormattableString.Invariant($"GA{channel:00}\r\n"), response, deadline.Token);

        var result = await task;
        Assert.Equal(new LitematicReading(channel, mode, decimal.Parse(original, System.Globalization.CultureInfo.InvariantCulture), original, unit), result.Reading);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(request.OperationId, result.Receipt.OperationId);
        Assert.Equal(response, Encoding.ASCII.GetString(trace.Snapshot()[1].Data.Span));
    }

    [Theory]
    [InlineData("GN02,+01234.567\r\n")]
    [InlineData("GZ01,+01234.567\r\n")]
    [InlineData("GN01,01234.567\r\n")]
    public async Task Litematic_keeps_unknown_replies_in_the_trace_without_producing_a_reading(string response)
    {
        var (host, device) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var deviceStream = device;
        using var deadline = new CancellationTokenSource(Deadline);
        var trace = new MemoryTraceSink();
        var request = LitematicRequest();
        Assert.Throws<ArgumentOutOfRangeException>(() => LitematicGauge.Prepare(request, 0));
        var task = LitematicGauge.ReadAsync(request, 1, LitematicLengthUnit.Millimetre, host, trace, Deadline, deadline.Token);
        await ExchangeAsync(device, "GA01\r\n", response, deadline.Token);
        await Assert.ThrowsAsync<InvalidDataException>(() => task);
        Assert.Equal(response, Encoding.ASCII.GetString(trace.Snapshot()[1].Data.Span));
    }

    [Theory]
    [InlineData(FlukeThermometerModel.Fluke1523, 1, "CVD", "C", "0.0", 0d)]
    [InlineData(FlukeThermometerModel.Fluke1524, 1, "K", "F", "55.011", 55.011)]
    [InlineData(FlukeThermometerModel.Fluke1524, 2, "ITS5", "C", "-1.23e1", -12.3)]
    [InlineData(FlukeThermometerModel.Fluke1524, 2, "ITS", "C", "0.0,OL", null)]
    [InlineData(FlukeThermometerModel.Fluke1524, 1, "ITS", "C", "0.0, OL", null)]
    public async Task Fluke_reads_conversion_and_unit_before_the_addressed_measurement(FlukeThermometerModel model,
        int channel, string conversion, string unit, string reply, double? expectedValue)
    {
        var (host, device) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var deviceStream = device;
        using var deadline = new CancellationTokenSource(Deadline);
        var trace = new MemoryTraceSink();
        var task = ReferenceThermometer.ReadAsync(FlukeRequest(), model, channel, host, trace, Deadline, deadline.Token);
        await ExchangeAsync(device, $"CALC{channel}:CONV:NAM?\r\n", conversion + "\r\n", deadline.Token);
        await ExchangeAsync(device, "UNIT:TEMP?\r\n", unit + "\r\n", deadline.Token);
        await ExchangeAsync(device, $"READ? {channel}\r\n", reply + "\r\n", deadline.Token);

        var result = await task;
        if (expectedValue is { } value)
        {
            Assert.Equal(new FlukeTemperature(channel, conversion, (decimal)value, reply, unit), result.Reading);
            Assert.Null(result.DeviceStatus);
            Assert.Equal(OperationState.Completed, result.Receipt.State);
        }
        else
        {
            Assert.Null(result.Reading);
            Assert.Equal(reply, result.DeviceStatus);
            Assert.Equal(OperationState.Failed, result.Receipt.State);
        }
        var entries = trace.Snapshot();
        Assert.Equal(6, entries.Count);
        Assert.Equal(new TraceRef(trace.TraceId, entries[1].Sequence, entries[5].Sequence), result.Trace);
        Assert.Equal(reply + "\r\n", Encoding.ASCII.GetString(entries[5].Data.Span));
    }

    [Theory]
    [InlineData(1, "TRES")]
    [InlineData(1, "V")]
    [InlineData(2, "K")]
    public async Task Fluke_refuses_unsupported_conversions_for_the_channel(int channel, string conversion)
    {
        var (host, device) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var deviceStream = device;
        using var deadline = new CancellationTokenSource(Deadline);
        var trace = new MemoryTraceSink();
        var request = FlukeRequest();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            ReferenceThermometer.ReadAsync(request, FlukeThermometerModel.Fluke1523, 2, host, trace, Deadline, deadline.Token));
        Assert.Empty(trace.Snapshot());

        var task = ReferenceThermometer.ReadAsync(request, FlukeThermometerModel.Fluke1524, channel, host, trace, Deadline, deadline.Token);
        await ExchangeAsync(device, $"CALC{channel}:CONV:NAM?\r\n", conversion + "\r\n", deadline.Token);
        var result = await task;
        Assert.Null(result.Reading);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
        Assert.Equal(conversion, result.DeviceStatus);
        Assert.Equal(2, trace.Snapshot().Count);
    }

    [Fact]
    public async Task Fluke_times_out_without_publishing_a_partial_measurement_and_keeps_the_received_bytes()
    {
        var (host, device) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var deviceStream = device;
        using var deadline = new CancellationTokenSource(Deadline);
        var trace = new MemoryTraceSink();
        var task = ReferenceThermometer.ReadAsync(FlukeRequest(), FlukeThermometerModel.Fluke1523, 1, host, trace,
            TimeSpan.FromMilliseconds(600), deadline.Token);
        await ExchangeAsync(device, "CALC1:CONV:NAM?\r\n", "CVD\r\n", deadline.Token);
        await ExchangeAsync(device, "UNIT:TEMP?\r\n", "C\r\n", deadline.Token);
        await ExchangeAsync(device, "READ? 1\r\n", "55.", deadline.Token);
        await Assert.ThrowsAsync<TimeoutException>(() => task);
        Assert.Equal("55.", Encoding.ASCII.GetString(trace.Snapshot()[5].Data.Span));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Kern_decodes_the_final_print_report_and_preserves_original_bytes(bool wrapFields)
    {
        var print = wrapFields ? KernReport.Replace(": ", ":\r", StringComparison.Ordinal).Replace(" °C", " C", StringComparison.Ordinal) : KernReport;
        var input = Encoding.UTF8.GetBytes(print);
        var trace = new MemoryTraceSink();
        var reception = Guid.NewGuid();
        var result = DabMoistureReport.Decode(reception, input, trace);

        Assert.Equal(new DabMoistureReading(3, "DAB 100-3", "STANDARD", "AUTO STOP", 120m, "03:52", 10.145m, 10.010m, 1.32m), result.Reading);
        Assert.Equal(reception, result.Receipt.OperationId);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        var entry = Assert.Single(trace.Snapshot());
        Assert.Equal(entry.Sequence, result.Trace.LastSequence);
        Assert.Equal(input, entry.Data.ToArray());
    }

    [Theory]
    [InlineData("Moisture: 1.32 %M\r\n", "", "kern.dab.report.field")]
    [InlineData("%M", "%S", "kern.dab.report.amount-or-unit")]
    [InlineData("DAB 100-3", "DAB 200-2", "kern.dab.report.machine")]
    [InlineData("MOISTURE DETERMINATION (3)", "MOISTURE DETERMINATION (9)", "kern.dab.report.header")]
    [InlineData("Moisture: 1.32 %M", "Moisture: 1.32 %M\r\nMoisture: 1.33 %M", "kern.dab.report.trailing-data")]
    public void Kern_keeps_invalid_or_partial_print_reports_available_for_review(string from, string to, string code)
    {
        var input = Encoding.UTF8.GetBytes(KernReport.Replace(from, to, StringComparison.Ordinal));
        var trace = new MemoryTraceSink();
        var exception = Assert.Throws<InvalidDataException>(() => DabMoistureReport.Decode(Guid.NewGuid(), input, trace));
        Assert.Equal(code, exception.Message);
        Assert.Equal(input, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    private static OperationEnvelope LitematicRequest() => new(Guid.NewGuid(), LitematicGauge.ReadDisplay, 1,
        LitematicGauge.ProfileId, LitematicGauge.ProfileRevision, LitematicGauge.InputContract, JsonSerializer.Deserialize<JsonElement>("{}"));

    private static OperationEnvelope FlukeRequest() => new(Guid.NewGuid(), ReferenceThermometer.ReadTemperature, 1,
        ReferenceThermometer.ProfileId, ReferenceThermometer.ProfileRevision, ReferenceThermometer.InputContract, JsonSerializer.Deserialize<JsonElement>("{}"));

    private static async Task ExchangeAsync(Stream device, string command, string reply, CancellationToken token)
    {
        var actual = new byte[command.Length];
        await device.ReadExactlyAsync(actual, token);
        Assert.Equal(command, Encoding.ASCII.GetString(actual));
        await device.WriteAsync(Encoding.ASCII.GetBytes(reply), token);
    }
}
