using System.Net;
using System.Net.Sockets;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Plugin.Proceq.DigiSchmidt;
using Astm.Plugin.Zehntner.Zol1150;
using Astm.Runtime.Tracing;

namespace Astm.Tests.Industrial;

public sealed class ConcreteAndCoatingsTests
{
    private const string PrintReport = "************************\r\n* DIGI-SCHMIDT 2000 *\r\n* ND-1-7777/081-0021 *\r\n" +
        "************************\r\n\r\n5.10.2025   9:06\r\n#DS002/Horiz./M1\r\nf28/031.05/ct1.00/d0\r\n" +
        "\r\n41 42 39 40 41 42 39 40\r\n42 40\r\nMean: 40.6R  43.8N/mm²\r\ns: +/- 1.2\r\nMin/Max: 39/42\r\n------------------------\r\n";

    [Theory]
    [InlineData("ascii")]
    [InlineData("latin1")]
    [InlineData("utf8")]
    public void DigiSchmidt_decodes_a_metric_print_series_and_keeps_the_reported_strength(string encoding)
    {
        var bytes = encoding switch
        {
            "ascii" => Encoding.ASCII.GetBytes(PrintReport.Replace('²', '2')),
            "latin1" => Encoding.Latin1.GetBytes(PrintReport),
            _ => Encoding.UTF8.GetBytes(PrintReport)
        };
        var trace = new MemoryTraceSink();
        var receptionId = Guid.NewGuid();
        var result = DigiSchmidtPrint.Decode(receptionId, bytes, trace);

        Assert.Equal("ND-1-7777/081-0021", result.Reading.InstrumentIdentification);
        Assert.Equal(new DateTime(2025, 10, 5, 9, 6, 0), result.Reading.InstrumentTime);
        Assert.Equal(DateTimeKind.Unspecified, result.Reading.InstrumentTime.Kind);
        Assert.Equal("DS002", result.Reading.SeriesId);
        Assert.Equal("Horiz.", result.Reading.ImpactDirection);
        Assert.Equal("M1", result.Reading.AveragingMode);
        Assert.Equal("f28/031.05/ct1.00/d0", result.Reading.OriginalSettings);
        Assert.Equal(new[] { 41, 42, 39, 40, 41, 42, 39, 40, 42, 40 }, result.Reading.ReboundValues);
        Assert.Equal(40.6m, result.Reading.MeanRebound);
        Assert.Equal(43.8m, result.Reading.EstimatedStrengthMpa);
        Assert.Equal(1.2m, result.Reading.StandardDeviation);
        Assert.Equal(39, result.Reading.MinimumRebound);
        Assert.Equal(42, result.Reading.MaximumRebound);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(receptionId, result.Receipt.OperationId);
        Assert.Equal(bytes, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Theory]
    [InlineData("------------------------", "", "digischmidt.print.structure")]
    [InlineData("DIGI-SCHMIDT 2000", "DIGI-SCHMIDT 1000", "digischmidt.print.structure")]
    [InlineData("5.10.2025", "31.02.2025", "digischmidt.print.series")]
    [InlineData("42 40\r\nMean:", "42 40 40\r\nMean:", "digischmidt.print.reading-count")]
    [InlineData("N/mm²", "psi", "digischmidt.print.summary")]
    public void DigiSchmidt_does_not_publish_incomplete_or_incompatible_reports(string from, string to, string error)
    {
        var bytes = Encoding.UTF8.GetBytes(PrintReport.Replace(from, to, StringComparison.Ordinal));
        var trace = new MemoryTraceSink();
        Assert.Equal(error, Assert.Throws<InvalidDataException>(() => DigiSchmidtPrint.Decode(Guid.NewGuid(), bytes, trace)).Message);
        Assert.Equal(bytes, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Fact]
    public async Task Zol1150_decodes_a_DSM_received_over_UDP_and_keeps_the_device_alarm()
    {
        using var receiver = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        using var transmitter = new UdpClient(AddressFamily.InterNetwork);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var destination = (IPEndPoint)receiver.Client.LocalEndPoint!;
        var bytes = "DSM|06.08.2025 17:31:45.725|60°|88.75|88.84|88.55|0.03|1|0;"u8.ToArray();
        await transmitter.SendAsync(bytes, destination, deadline.Token);
        var message = await receiver.ReceiveAsync(deadline.Token);
        var trace = new MemoryTraceSink();
        var result = Zol1150Telemetry.Decode(Guid.NewGuid(), message.Buffer, trace);

        Assert.Equal(new Zol1150Reading(new DateTime(2025, 8, 6, 17, 31, 45, 725), 60, 88.75m, 88.84m, 88.55m, 0.03m, true, false), result.Reported);
        Assert.Equal(DateTimeKind.Unspecified, result.Reported.InstrumentTime.Kind);
        Assert.Equal(OperationState.Completed, result.Receipt.State);
        Assert.Equal(bytes, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Theory]
    [InlineData("20", 20, false)]
    [InlineData("85°", 85, true)]
    public void Zol1150_identifies_faulty_measurements_independently_of_zero_gloss(string wireAngle, int angle, bool error)
    {
        var bytes = Encoding.Latin1.GetBytes($"DSM|29.02.2024 01:15:00.000|{wireAngle}|0|0|0|0|0|{(error ? 1 : 0)};\r\n");
        var trace = new MemoryTraceSink();
        var result = Zol1150Telemetry.Decode(Guid.NewGuid(), bytes, trace);

        Assert.Equal(0m, result.Reported.GlossUnits);
        Assert.Equal(angle, result.Reported.AngleDegrees);
        Assert.Equal(error ? OperationState.Failed : OperationState.Completed, result.Receipt.State);
        Assert.Equal(bytes, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Theory]
    [InlineData("DSF|23.80;", "zol1150.dsm.fields")]
    [InlineData("DSM|06.08.2025 17:31:45.725|85|23.80|25.00|23.80|0.03|0|0", "zol1150.dsm.terminator")]
    [InlineData("DSM|06.08.2025 17:31:45.725|45|23.80|25.00|23.80|0.03|0|0;", "zol1150.dsm.angle")]
    [InlineData("DSM|06.08.2025 17:31:45.725|85|23,80|25.00|23.80|0.03|0|0;", "zol1150.dsm.number")]
    [InlineData("DSM|06.08.2025 17:31:45.725|85|23.80|25.00|23.80|0.03|0|2;", "zol1150.dsm.flag")]
    public void Zol1150_rejects_incompatible_messages_after_recording_the_original(string message, string error)
    {
        var bytes = Encoding.ASCII.GetBytes(message);
        var trace = new MemoryTraceSink();
        Assert.Equal(error, Assert.Throws<InvalidDataException>(() => Zol1150Telemetry.Decode(Guid.NewGuid(), bytes, trace)).Message);
        Assert.Equal(bytes, Assert.Single(trace.Snapshot()).Data.ToArray());
    }
}
