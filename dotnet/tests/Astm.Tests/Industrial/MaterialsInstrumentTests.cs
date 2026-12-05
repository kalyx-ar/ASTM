using System.Text;
using System.Text.Json;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Plugin.Brookfield.DvIiPro;
using Astm.Plugin.DeFelsko.PosiTector;
using Astm.Plugin.Mark10.Series5;
using Astm.Runtime.Tracing;
using Astm.Testing;

namespace Astm.Tests.Industrial;

public sealed class MaterialsInstrumentTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);

    [Theory]
    [InlineData(Series5Gauge.ReadCurrent, "?C\r", "-0.486 lbF", "-0.486", "lbF")]
    [InlineData(Series5Gauge.ReadPeakTension, "?PT\r", "-1.724 N", "-1.724", "N")]
    [InlineData(Series5Gauge.ReadPeakCompression, "?PC\r", "1.724 N", "1.724", "N")]
    [InlineData(Series5Gauge.ReadAverage, "?A\r", "0.287 COF", "0.287", "COF")]
    public async Task Mark10_reads_the_requested_quantity_and_keeps_its_sign_and_unit(string purpose, string command,
        string reply, string original, string unit)
    {
        var (host, gauge) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var gaugeStream = gauge;
        using var deadline = new CancellationTokenSource(Deadline);
        var request = new OperationEnvelope(Guid.NewGuid(), purpose, 1, Series5Gauge.ProfileId,
            Series5Gauge.ProfileRevision, Series5Gauge.InputContract, JsonSerializer.Deserialize<JsonElement>("{}"));
        var trace = new MemoryTraceSink();
        var pending = Series5Gauge.ReadAsync(request, host, trace, Deadline, deadline.Token);
        var actual = new byte[command.Length];
        await gauge.ReadExactlyAsync(actual, deadline.Token);
        Assert.Equal(command, Encoding.ASCII.GetString(actual));
        await gauge.WriteAsync(Encoding.ASCII.GetBytes(reply), deadline.Token);
        await gauge.WriteAsync("\r\n"u8.ToArray(), deadline.Token);

        var result = await pending;
        Assert.Equal(new Series5Reading(decimal.Parse(original, System.Globalization.CultureInfo.InvariantCulture), original, unit), result.Reading);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(request.OperationId, result.Receipt.OperationId);
        Assert.Equal(reply + "\r\n", Encoding.ASCII.GetString(trace.Snapshot()[1].Data.Span));
    }

    [Theory]
    [InlineData("*11\r\n", true)]
    [InlineData("1.724\r\n", false)]
    public async Task Mark10_reports_an_instrument_error_and_rejects_a_numeric_only_reading(string reply, bool errorResponse)
    {
        var (host, gauge) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var gaugeStream = gauge;
        var trace = new MemoryTraceSink();
        var request = new OperationEnvelope(Guid.NewGuid(), Series5Gauge.ReadCurrent, 1, Series5Gauge.ProfileId,
            Series5Gauge.ProfileRevision, Series5Gauge.InputContract, JsonSerializer.Deserialize<JsonElement>("{}"));
        Assert.Throws<OperationCompatibilityException>(() => Series5Gauge.Prepare(request with { Purpose = "Z" }));
        var resultTask = Series5Gauge.ReadAsync(request, host, trace, Deadline);
        await gauge.WriteAsync(Encoding.ASCII.GetBytes(reply));
        if (errorResponse)
        {
            var result = await resultTask;
            Assert.Equal("*11", result.DeviceError);
            Assert.Equal(OperationState.Failed, result.Receipt.State);
            Assert.Null(result.Reading);
        }
        else
        {
            var error = await Assert.ThrowsAsync<InvalidDataException>(() => resultTask);
            Assert.Equal("series5.reply.numeric-with-unit-required", error.Message);
        }
        Assert.Equal(reply, Encoding.ASCII.GetString(trace.Snapshot()[1].Data.Span));
    }

    [Theory]
    [InlineData(PosiInstrument.Coating6000, "Thickness 50 microns F", "coating-thickness", 50, "microns", "F")]
    [InlineData(PosiInstrument.SurfaceProfileSpg, "Roughness 0.72 mm", "surface-profile", 0.72, "mm", null)]
    [InlineData(PosiInstrument.ShoreHardnessShd, "HD 82 Shore_D\nt 3 s", "shore-d", 82, "Shore_D", null)]
    [InlineData(PosiInstrument.PullOffAtA, "Pressure 2.41 MPa\nStatus 1\nP/F 0", "pull-off-pressure", 2.41, "MPa", null)]
    [InlineData(PosiInstrument.WallThicknessUtg, "Thickness 2.50 mm", "wall-thickness", 2.50, "mm", null)]
    [InlineData(PosiInstrument.ReplicaTapeRtrH, "HL 73 microns XC", "linearized-replica-height", 73, "microns", "XC")]
    [InlineData(PosiInstrument.ReplicaTapeRtrH, "H/HL 3.1 mils C", "reported-replica-profile", 3.1, "mils", "C")]
    [InlineData(PosiInstrument.DewPointDpm, "Ta 23 C\nTs 25 C\nTd 17 C\nTs-Td 8 C\nRH 68.5 %", "relative-humidity", 68.5, "%", null)]
    [InlineData(PosiInstrument.SolubleSaltsSst, "Conductivity1 1.2 uS/cm\nConductivity2 3.5 uS/cm\nSurface Density 4.1 mg/m2", "soluble-salt-surface-density", 4.1, "mg/m2", null)]
    [InlineData(PosiInstrument.PowderCoatingPc, "Thickness 53 microns", "predicted-cured-coating-thickness", 53, "microns", null)]
    public async Task Posi_reads_only_the_fields_supported_by_the_configured_model(PosiInstrument model, string body,
        string code, double value, string unit, string? material)
    {
        var data = PosiFrame(body, "\n");
        using var source = new MemoryStream(data, writable: false);
        var trace = new MemoryTraceSink();
        var reception = Guid.NewGuid();
        var result = await PosiSerialStreaming.ReceiveAsync(reception, model, source, trace, Deadline);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(reception, result.Receipt.OperationId);
        var measurement = Assert.Single(result.Measurements, reading => reading.Code == code);
        Assert.Equal((decimal)value, measurement.Value);
        Assert.Equal(unit, measurement.Unit);
        Assert.Equal(material, measurement.Material);
        var entry = Assert.Single(trace.Snapshot());
        Assert.Equal(TraceDirection.Received, entry.Direction);
        Assert.Equal(data, entry.Data.ToArray());
        if (model == PosiInstrument.PullOffAtA)
            Assert.Equal(0m, Assert.Single(result.Measurements, reading => reading.Code == "pass-fail").Value);
    }

    [Fact]
    public async Task Posi_captures_two_consecutive_frames_without_adding_or_losing_readings()
    {
        var first = PosiFrame("Thickness 120 um\nLayer_1 50 um\nLayer_2 70 um", "\r\n");
        var next = PosiFrame("Thickness 62 um", "\r");
        byte[] contents = [.. first, .. next];
        using var source = new MemoryStream(contents, writable: false);
        var trace = new MemoryTraceSink();
        var initial = await PosiSerialStreaming.ReceiveAsync(Guid.NewGuid(), PosiInstrument.Ultrasonic200, source, trace, Deadline);
        var following = await PosiSerialStreaming.ReceiveAsync(Guid.NewGuid(), PosiInstrument.Ultrasonic200, source, trace, Deadline);
        Assert.Equal(new[] { "coating-thickness", "layer-1-thickness", "layer-2-thickness" }, initial.Measurements.Select(reading => reading.Code));
        Assert.Equal(62m, Assert.Single(following.Measurements).Value);
        Assert.Equal(contents, trace.Snapshot().SelectMany(entry => entry.Data.ToArray()).ToArray());
    }

    [Fact]
    public async Task Posi_powder_checker_zero_is_below_range()
    {
        using var source = new MemoryStream(PosiFrame("Thickness 0 microns", "\r"), writable: false);
        var result = await PosiSerialStreaming.ReceiveAsync(Guid.NewGuid(), PosiInstrument.PowderCoatingPc, source, new MemoryTraceSink(), Deadline);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
        Assert.Equal("posi.powder.below-range", result.Receipt.Code);
        Assert.Equal("0", Assert.Single(result.Measurements).OriginalValue);
    }

    [Theory]
    [InlineData(PosiInstrument.WallThicknessUtg, "Layer_1 30 mm")]
    [InlineData(PosiInstrument.ReplicaTapeRtrH, "H 30 microns F")]
    [InlineData(PosiInstrument.DewPointDpm, "RH 30 mm")]
    [InlineData(PosiInstrument.SolubleSaltsSst, "Conductivity1 30 C")]
    [InlineData(PosiInstrument.PowderCoatingPc, "Thickness -- microns")]
    public async Task Posi_rejects_frames_incompatible_with_the_new_probe(PosiInstrument instrument, string body)
    {
        var frame = PosiFrame(body, "\r");
        using var source = new MemoryStream(frame, writable: false);
        var trace = new MemoryTraceSink();
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            PosiSerialStreaming.ReceiveAsync(Guid.NewGuid(), instrument, source, trace, Deadline));
        Assert.Equal(frame, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Theory]
    [InlineData("Status 0", OperationState.Failed)]
    [InlineData("Pressure 1.25 MPa\nStatus 2", OperationState.Cancelled)]
    public async Task Posi_pull_off_status_distinguishes_a_valid_measurement_from_an_unfinished_test(string body, OperationState state)
    {
        using var source = new MemoryStream(PosiFrame(body, "\r"), writable: false);
        var result = await PosiSerialStreaming.ReceiveAsync(Guid.NewGuid(), PosiInstrument.PullOffAtA, source, new MemoryTraceSink(), Deadline);
        Assert.Equal(state, result.Receipt.State);
    }

    [Theory]
    [InlineData("Thickness 30 MPa", "posi.reply.field-or-unit-unsupported")]
    [InlineData("Thickness 30 mm\nThickness 31 mm", "posi.reply.duplicate-field")]
    public async Task Posi_rejects_unknown_units_and_duplicates_after_tracing_the_frame(string body, string code)
    {
        var frame = PosiFrame(body, "\r");
        using var source = new MemoryStream(frame, writable: false);
        var trace = new MemoryTraceSink();
        var result = PosiSerialStreaming.ReceiveAsync(Guid.NewGuid(), PosiInstrument.Ultrasonic200, source, trace, Deadline);
        Assert.Equal(code, (await Assert.ThrowsAsync<InvalidDataException>(() => result)).Message);
        Assert.Equal(frame, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Fact]
    public async Task Posi_traces_a_partial_frame_when_the_device_stops_transmitting()
    {
        var wire = "\u0002\rThickness 25"u8.ToArray();
        using var source = new MemoryStream(wire, writable: false);
        var trace = new MemoryTraceSink();
        await Assert.ThrowsAsync<EndOfStreamException>(() =>
            PosiSerialStreaming.ReceiveAsync(Guid.NewGuid(), PosiInstrument.Coating6000, source, trace, Deadline));
        Assert.Equal(wire, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Fact]
    public async Task Brookfield_passive_serial_capture_keeps_viscosity_and_test_conditions()
    {
        var bytes = "RPM=50 M=RV S=29 %=51.4 cP=10280 D/CM2=1285 1/SEC=12.3 T=135.1C Z00:30\r\n"u8.ToArray();
        using var source = new MemoryStream(bytes, writable: false);
        var trace = new MemoryTraceSink();
        var result = await DvIiProPrint.ReceiveAsync(Guid.NewGuid(), source, trace, Deadline);
        Assert.Equal(new BrookfieldReading(50m, "RV", "29", 51.4m, 10280m, "cP", 1285m, "D/CM2", 12.3m, 135.1m,
            "C", "00:30", BrookfieldTorqueStatus.Normal), result.Reading);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(bytes, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Theory]
    [InlineData("? RPM=50 M=RV S=29 %=5.2 mPas=1.04e3 N/M2=13 1/SEC=12.3 T=135.1C Z00:30",
        BrookfieldTorqueStatus.UnderRange, OperationState.Completed, 1040)]
    [InlineData("RPM=50 M=RV S=29 %=EEEE cP=EEEE D/CM2=EEEE 1/SEC=12.3 T=20.1C Z00:30",
        BrookfieldTorqueStatus.OverRange, OperationState.Failed, null)]
    [InlineData("RPM=50 M=RV S=29 %=-0.1 cP=---- D/CM2=---- 1/SEC=12.3 T=----F Z00:30",
        BrookfieldTorqueStatus.NegativeTorque, OperationState.Failed, null)]
    public void Brookfield_keeps_range_flags_separate_from_numeric_results(string line, BrookfieldTorqueStatus status,
        OperationState state, int? viscosity)
    {
        var result = DvIiProPrint.Decode(Guid.NewGuid(), Encoding.ASCII.GetBytes(line), new MemoryTraceSink());
        Assert.Equal(status, result.Reading.TorqueStatus);
        Assert.Equal(state, result.Receipt.State);
        Assert.Equal((decimal?)viscosity, result.Reading.Viscosity);
        if (status == BrookfieldTorqueStatus.NegativeTorque) Assert.Null(result.Reading.Temperature);
    }

    [Fact]
    public void Brookfield_rejects_mixed_unit_systems_without_losing_the_print_record()
    {
        var bytes = "RPM=50 M=RV S=29 %=51.4 mPas=10280 D/CM2=1285 1/SEC=12.3 T=20.1C Z00:30"u8.ToArray();
        var trace = new MemoryTraceSink();
        var error = Assert.Throws<InvalidDataException>(() => DvIiProPrint.Decode(Guid.NewGuid(), bytes, trace));
        Assert.Equal("brookfield.reply.unit-system", error.Message);
        Assert.Equal(bytes, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    private static byte[] PosiFrame(string fields, string eol) =>
        Encoding.ASCII.GetBytes("\u0002" + eol + fields.Replace("\n", eol, StringComparison.Ordinal) + eol + "\u0004" + eol);
}
