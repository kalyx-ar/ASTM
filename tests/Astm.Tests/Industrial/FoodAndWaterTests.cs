using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Astm.Operations;
using Astm.Plugin.Addium.Aqualab;
using Astm.Plugin.Vaisala.Pr33;
using Astm.Plugin.Ysi.Exo;
using Astm.Protocol.Modbus;
using Astm.Runtime.Tracing;
using Astm.Testing;

namespace Astm.Tests.Industrial;

public sealed class FoodAndWaterTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(4);
    private const uint PacketNumber = 0x12345678;

    [Theory]
    [InlineData(AqualabModel.Series4Te)]
    [InlineData(AqualabModel.Lite)]
    [InlineData(AqualabModel.Tdl)]
    public async Task Aqualab_reads_documented_serial_fields_and_leaves_the_next_record(AqualabModel model)
    {
        using var terminal = new MemoryStream("3.1, 24.3, 0.862\r\n4.0, 25.0, 0.921\n"u8.ToArray());
        var trace = new MemoryTraceSink();
        var id = Guid.NewGuid();
        var first = await AqualabSerial.ReceiveAsync(id, model, terminal, trace, Timeout);
        var second = await AqualabSerial.ReceiveAsync(Guid.NewGuid(), model, terminal, trace, Timeout);
        Assert.Equal(id, first.Receipt.OperationId);
        Assert.Equal(3.1m, first.ElapsedMinutes);
        Assert.Equal(24.3m, first.SampleTemperatureCelsius);
        Assert.Equal(0.862m, first.WaterActivity);
        Assert.Equal(0.921m, second.WaterActivity);
        Assert.Equal("3.1, 24.3, 0.862\r\n", Encoding.ASCII.GetString(trace.Snapshot()[0].Data.Span));
    }

    [Theory]
    [InlineData("3.1,24.3,1.01")]
    [InlineData("-1.0,24.3,0.52")]
    [InlineData("3.1,24.3,0,52")]
    [InlineData("3.1,24.3,0.52\r\n3.2,24.3,0.52")]
    public void Aqualab_rejects_invalid_records_and_keeps_the_input(string line)
    {
        var trace = new MemoryTraceSink();
        Assert.Throws<InvalidDataException>(() =>
            AqualabSerial.Decode(Guid.NewGuid(), AqualabModel.Series4Te, Encoding.ASCII.GetBytes(line), trace));
        Assert.Equal(line, Encoding.ASCII.GetString(Assert.Single(trace.Snapshot()).Data.Span));
    }

    [Fact]
    public void Aqualab_accepts_a_complete_record_delimited_by_the_host()
    {
        var actual = AqualabSerial.Decode(Guid.NewGuid(), AqualabModel.Tdl, "2.25, 24.3, 0.021\r"u8.ToArray(), new MemoryTraceSink());
        Assert.Equal(0.021m, actual.WaterActivity);
    }

    [Fact]
    public async Task Exo_matches_sensor_codes_statuses_and_values_by_slot()
    {
        var trace = new MemoryTraceSink();
        (string, string)[] exchanges =
        [
            ("01030080002045FA", "010340001200DF00D2FFFE" + new string('0', 112) + "476A"),
            ("01030100000445F5", "0103080000000200000000EC17"),
            ("0103018000084418", "01031040E8000041A800007FC0000042C80000FB97")
        ];
        var result = await ExoExchange(trace, ModbusFloatOrder.BigEndian, exchanges);
        Assert.Equal("exo.readings.partial", result.Receipt.Code);
        Assert.Collection(result.Parameters,
            value => Assert.Equal(new ExoParameter(1, 18, 0, "ph", "pH", 7.25f), value),
            value => Assert.Equal(new ExoParameter(2, 223, 2, "turbidity", "FNU", null), value),
            value => Assert.Equal(new ExoParameter(3, 210, 0, null, null, null), value),
            value => Assert.Equal(new ExoParameter(4, 65534, 0, null, null, 100f), value));
        Assert.Equal(trace.Snapshot()[5].Sequence, result.Trace.LastSequence);
    }

    [Fact]
    public async Task Exo_interprets_an_explicit_word_order()
    {
        var result = await ExoExchange(new MemoryTraceSink(), ModbusFloatOrder.WordSwap,
            ("01030080002045FA", "0103400012" + new string('0', 124) + "5BEC"),
            ("01030100000185F6", "0103020000B844"),
            ("010301800002C41F", "010304000040E8CBBD"));
        Assert.Equal(7.25f, Assert.Single(result.Parameters).Value);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Exo_distinguishes_a_modbus_exception_from_an_unconfigured_adapter(bool exception)
    {
        var result = await ExoExchange(new MemoryTraceSink(), ModbusFloatOrder.BigEndian,
            ("01030080002045FA", exception ? "018302C0F1" : "010340" + new string('0', 128) + "C9E8"));
        Assert.Empty(result.Parameters);
        Assert.Equal(exception ? (byte?)2 : null, result.ModbusExceptionCode);
        Assert.Equal(exception ? "exo.modbus.parameter-types" : "exo.no-parameters", result.Receipt.Code);
    }

    [Theory]
    [InlineData("Status = \"Normal Operation\"", OperationState.Completed)]
    [InlineData("Status = \"No Sample\"", OperationState.Failed)]
    [InlineData("Status = \"Prism Coated\"", OperationState.Unknown)]
    [InlineData("ok", OperationState.Unknown)]
    public void Pr33_ties_concentration_to_the_configured_curve_and_device_state(string status, OperationState state)
    {
        var trace = new MemoryTraceSink();
        var datagram = Datagram($"Nd = 1.342\r\n{status}\r\nconc = 7.25\r\nT = 23.5\r\n");
        var request = Pr33Request();
        Assert.Equal("123456780000000400000000", Convert.ToHexString(Pr33Refractometer.Prepare(request, PacketNumber).Bytes.Span));
        var result = Pr33Refractometer.Decode(request, PacketNumber, datagram, trace, "°Bx");
        Assert.Equal(state, result.Receipt.State);
        Assert.Equal(7.25, result.Measurement?.Concentration);
        Assert.Equal("°Bx", result.Measurement?.ConcentrationUnit);
        Assert.Equal(23.5, result.Measurement?.TemperatureCelsius);
        Assert.Equal(1.342, result.Measurement?.RefractiveIndex);
        Assert.Equal(datagram, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Fact]
    public void Pr33_surfaces_device_errors_without_a_measurement()
    {
        var result = Pr33Refractometer.Decode(Pr33Request(), PacketNumber,
            Datagram("Error=0x00000001\nErrorMsg=\"Invalid request\"\n"), new MemoryTraceSink());
        Assert.Equal(1u, result.DeviceError);
        Assert.Null(result.Measurement);
        Assert.Equal(OperationState.Failed, result.Receipt.State);
    }

    [Fact]
    public void Pr33_rejects_an_unrelated_packet_and_duplicate_readings()
    {
        var trace = new MemoryTraceSink();
        var packet = Datagram("CONC=7.25\nconc=8.25\n");
        Assert.Equal("pr33.reply.correlation", Assert.Throws<InvalidDataException>(() =>
            Pr33Refractometer.Decode(Pr33Request(), 0, packet, trace)).Message);
        Assert.Equal("pr33.reply.field", Assert.Throws<InvalidDataException>(() =>
            Pr33Refractometer.Decode(Pr33Request(), PacketNumber, packet, trace)).Message);
        Assert.Equal(2, trace.Snapshot().Count);
    }

    private static async Task<ExoWaterQualityResult> ExoExchange(MemoryTraceSink trace, ModbusFloatOrder order,
        params (string Request, string Response)[] frames)
    {
        var (host, instrument) = DuplexStream.CreatePair();
        using var hostStream = host;
        using var instrumentStream = instrument;
        using var deadline = new CancellationTokenSource(Timeout);
        var request = new OperationEnvelope(Guid.NewGuid(), ExoWaterQuality.ReadWaterQuality, 1, ExoWaterQuality.ProfileId,
            ExoWaterQuality.ProfileRevision, ExoWaterQuality.InputContract, JsonSerializer.SerializeToElement(new { }));
        Assert.Equal(frames[0].Request, Convert.ToHexString(ExoWaterQuality.Prepare(request, 1).Bytes.Span));
        var result = ExoWaterQuality.ReadAsync(request, 1, order, host, trace, Timeout, deadline.Token);
        foreach (var (command, response) in frames)
        {
            var bytes = new byte[8];
            var receive = instrument.ReadExactlyAsync(bytes, deadline.Token).AsTask();
            await (await Task.WhenAny(receive, result)).ConfigureAwait(false);
            await receive;
            Assert.Equal(command, Convert.ToHexString(bytes));
            var payload = Convert.FromHexString(response);
            await instrument.WriteAsync(payload.AsMemory(0, 2), deadline.Token);
            await instrument.WriteAsync(payload.AsMemory(2), deadline.Token);
        }
        return await result;
    }

    private static OperationEnvelope Pr33Request() =>
        new(Guid.NewGuid(), Pr33Refractometer.ReadMeasurement, 1, Pr33Refractometer.ProfileId,
            Pr33Refractometer.ProfileRevision, Pr33Refractometer.InputContract, JsonSerializer.SerializeToElement(new { }));

    private static byte[] Datagram(string data)
    {
        var bytes = new byte[4 + data.Length];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, PacketNumber);
        Encoding.ASCII.GetBytes(data.AsSpan(), bytes.AsSpan(4));
        return bytes;
    }
}
