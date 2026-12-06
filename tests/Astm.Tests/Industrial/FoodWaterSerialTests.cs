using System.Text;
using System.Text.Json;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Plugin.AtlasScientific.Ezo;
using Astm.Plugin.DickeyJohn.Gac2500;
using Astm.Plugin.Hanna.Hi9819x;
using Astm.Plugin.Minolta.Cr300;
using Astm.Runtime.Tracing;
using Astm.Testing;

namespace Astm.Tests.Industrial;

public sealed class FoodWaterSerialTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);
    private static readonly JsonElement Empty = JsonSerializer.Deserialize<JsonElement>("{}");

    [Theory]
    [InlineData(EzoCircuit.Ph, EzoUart.ReadPh, "7.183", "pH")]
    [InlineData(EzoCircuit.DissolvedOxygen, EzoUart.ReadDissolvedOxygen, "8.42", "mg/L")]
    public async Task Ezo_reads_through_the_final_cr_and_ack_without_consuming_the_next_frame(
        EzoCircuit circuit, string purpose, string value, string unit)
    {
        var request = Request(EzoUart.ProfileId(circuit), purpose, EzoUart.Input);
        var trace = new MemoryTraceSink();
        using var deadline = new CancellationTokenSource(Timeout);
        var (host, peer) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrument = peer;
        var pending = EzoUart.ReadAsync(request, circuit, host, trace, Timeout, deadline.Token);
        var command = new byte[2];
        await peer.ReadExactlyAsync(command, deadline.Token);
        Assert.Equal("R\r"u8.ToArray(), command);
        await peer.WriteAsync(Encoding.ASCII.GetBytes(value), deadline.Token);
        Assert.False(pending.IsCompleted);
        await peer.WriteAsync("\r*OK\rX"u8.ToArray(), deadline.Token);
        var result = await pending;
        Assert.Equal(value, result.OriginalValue);
        Assert.Equal(unit, result.Unit);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(value + "\r*OK\r", Encoding.ASCII.GetString(trace.Snapshot()[1].Data.Span));
        Assert.Equal('X', host.ReadByte());
    }

    [Fact]
    public async Task Ezo_distinguishes_a_device_error_and_rejects_an_ambiguous_output_layout()
    {
        var request = Request(EzoUart.ProfileId(EzoCircuit.DissolvedOxygen), EzoUart.ReadDissolvedOxygen, EzoUart.Input);
        var failure = await WithResponseAsync("*UV\r"u8.ToArray(), host =>
            EzoUart.ReadAsync(request, EzoCircuit.DissolvedOxygen, host, new MemoryTraceSink(), Timeout));
        Assert.Null(failure.Value);
        Assert.Equal("*UV", failure.Receipt.Code);
        Assert.Equal(OperationState.Failed, failure.Receipt.State);

        await Assert.ThrowsAsync<InvalidDataException>(() => WithResponseAsync("6.25,93.1\r*OK\r"u8.ToArray(), host =>
            EzoUart.ReadAsync(request, EzoCircuit.DissolvedOxygen, host, new MemoryTraceSink(), Timeout)));
    }

    [Fact]
    public async Task Minolta_asks_for_the_display_and_preserves_signed_color_coordinates()
    {
        using var deadline = new CancellationTokenSource(Timeout);
        var trace = new MemoryTraceSink();
        var request = Request(Cr300Chroma.ProfileId, Cr300Chroma.ReadColor, Cr300Chroma.Input);
        var (host, peer) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrument = peer;
        var pending = Cr300Chroma.ReadAsync(request, ColorIlluminant.D65, host, trace, Timeout, deadline.Token);
        var command = new byte[3];
        await peer.ReadExactlyAsync(command, deadline.Token);
        Assert.Equal("X\r\n"u8.ToArray(), command);
        var screen = "017      L 61.24a-11.63  b +4.21";
        await peer.WriteAsync(Encoding.ASCII.GetBytes(screen + "00\r\n"), deadline.Token);

        var result = await pending;
        Assert.Equal(17, result.DisplayNumber);
        Assert.Equal(61.24m, result.LStar);
        Assert.Equal(-11.63m, result.AStar);
        Assert.Equal(4.21m, result.BStar);
        Assert.Equal(ColorIlluminant.D65, result.Illuminant);
        Assert.Equal(screen, result.OriginalDisplay);
        Assert.Equal(trace.Snapshot()[1].Sequence, result.Trace.LastSequence);
    }

    [Theory]
    [InlineData("017      L 61.24a-11.63  b +4.2107\r\n")]
    [InlineData("CAL ch00 Y 93.30x .3134  y .3212 00\r\n")]
    public async Task Minolta_does_not_report_an_editor_or_a_calibration_screen(string screen)
    {
        var request = Request(Cr300Chroma.ProfileId, Cr300Chroma.ReadColor, Cr300Chroma.Input);
        await Assert.ThrowsAsync<InvalidDataException>(() => WithResponseAsync(Encoding.ASCII.GetBytes(screen), host =>
            Cr300Chroma.ReadAsync(request, ColorIlluminant.C, host, new MemoryTraceSink(), Timeout)));
    }

    [Fact]
    public async Task Hanna_sends_ras_and_preserves_mode_compensation_ranges_and_trace()
    {
        var request = Request(HannaPhMeter.ProfileId, HannaPhMeter.ReadPh, HannaPhMeter.Input);
        var trace = new MemoryTraceSink();
        var (host, peer) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrument = peer;
        using var deadline = new CancellationTokenSource(Timeout);
        var pending = HannaPhMeter.ReadAsync(request, host, trace, Timeout, deadline.Token);
        var command = new byte[5];
        await peer.ReadExactlyAsync(command, deadline.Token);
        Assert.Equal(new byte[] { 0x10, (byte)'R', (byte)'A', (byte)'S', 0x0D }, command);
        const string ph = "+7.1230E+00";
        var frame = HannaFrame("0014RU" + ph + "-------" + "+023.50");
        await peer.WriteAsync(frame.AsMemory(0, 7), deadline.Token);
        await peer.WriteAsync(frame.AsMemory(7), deadline.Token);

        var result = await pending;
        Assert.NotNull(result.Reading);
        Assert.Equal(3, result.Reading.ResolutionDigits);
        Assert.Equal(7.123m, result.Reading.Ph);
        Assert.Equal(ph, result.Reading.OriginalPh);
        Assert.True(result.Reading.TemperatureProbeConnected);
        Assert.True(result.Reading.OutOfCalibrationRange);
        Assert.Equal(HannaRangeStatus.UnderRange, result.Reading.MillivoltStatus);
        Assert.Null(result.Reading.Millivolts);
        Assert.Equal(23.50m, result.Reading.Celsius);
        Assert.Equal(frame, trace.Snapshot()[1].Data.ToArray());
    }

    [Fact]
    public async Task Hanna_rejects_corruption_and_classifies_a_device_refusal()
    {
        var request = Request(HannaPhMeter.ProfileId, HannaPhMeter.ReadPh, HannaPhMeter.Input);
        var corrupt = HannaFrame("Err8");
        corrupt[1] = (byte)'F';
        await Assert.ThrowsAsync<InvalidDataException>(() => WithResponseAsync(corrupt, host =>
            HannaPhMeter.ReadAsync(request, host, new MemoryTraceSink(), Timeout)));
        var error = await WithResponseAsync(HannaFrame("Err8"), host =>
            HannaPhMeter.ReadAsync(request, host, new MemoryTraceSink(), Timeout));
        Assert.Null(error.Reading);
        Assert.Equal("hanna.ras.Err8", error.Receipt.Code);
        Assert.Equal(OperationState.Failed, error.Receipt.State);
    }

    [Fact]
    public async Task Gac_serial_records_follow_the_confirmed_layout_and_do_not_send_commands()
    {
        var trace = new MemoryTraceSink();
        var layout = new GacCsv01Layout(7, 1, 0, 2)
        {
            CultureName = "es-AR", Temperature = 3, TemperatureUnit = GacTemperatureUnit.Celsius,
            TestWeight = 4, TestWeightUnit = GacTestWeightUnit.KilogramsPerHectolitre, Status = 5, Timestamp = 6, SuccessStatus = "OK"
        };
        var report = await WithResponseAsync("CORN,\"LOTE,7\",\"14,25\",\"24,1\",\"74,6\",OK,2026-11-09 13:00\r\n"u8.ToArray(), host =>
            Gac2500Serial.ReceiveAsync(Guid.NewGuid(), layout, host, trace, Timeout, 256));

        Assert.Equal("LOTE,7", report.Sample);
        Assert.Equal("CORN", report.Grain);
        Assert.Equal(14.25m, report.MoisturePercent);
        Assert.Equal(24.1m, report.GrainTemperature);
        Assert.Equal(74.6m, report.TestWeight);
        Assert.Equal("2026-11-09 13:00", report.OriginalTimestamp);
        Assert.Equal("74,6", report.OriginalFields[4]);
        Assert.Equal(TraceDirection.Received, Assert.Single(trace.Snapshot()).Direction);
    }

    [Fact]
    public async Task Gac_strictly_checks_the_row_shape_and_preserves_device_errors()
    {
        var layout = new GacCsv01Layout(4, 0, 1, 2) { Status = 3, SuccessStatus = "OK" };
        var error = await WithResponseAsync("M-91,WHEAT,0,E-12\r\n"u8.ToArray(), host =>
            Gac2500Serial.ReceiveAsync(Guid.NewGuid(), layout, host, new MemoryTraceSink(), Timeout, 256));
        Assert.Equal("E-12", error.Status);
        Assert.Null(error.MoisturePercent);
        Assert.Equal(OperationState.Failed, error.Receipt.State);
        await Assert.ThrowsAsync<InvalidDataException>(() => WithResponseAsync("M-91,WHEAT,14.21,OK,EXTRA\r\n"u8.ToArray(), host =>
            Gac2500Serial.ReceiveAsync(Guid.NewGuid(), layout, host, new MemoryTraceSink(), Timeout, 256)));
    }

    private static OperationEnvelope Request(string profile, string purpose, OperationContractReference contract) =>
        new(Guid.NewGuid(), purpose, 1, profile, "1.0.0", contract, Empty);

    private static byte[] HannaFrame(string text)
    {
        var payload = Encoding.ASCII.GetBytes(text);
        return [0x02, .. payload, .. Encoding.ASCII.GetBytes($"{payload.Sum(b => b) & 0xFF:X2}"), 0x03];
    }

    private static async Task<T> WithResponseAsync<T>(byte[] response, Func<Stream, Task<T>> read)
    {
        var (host, peer) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var sender = peer;
        await peer.WriteAsync(response);
        return await read(host);
    }
}
