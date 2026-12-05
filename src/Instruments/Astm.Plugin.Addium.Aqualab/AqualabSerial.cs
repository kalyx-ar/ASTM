using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Addium.Aqualab;

public enum AqualabModel { Series4Te, Lite, Tdl }

public sealed record AqualabMeasurement(decimal ElapsedMinutes, decimal SampleTemperatureCelsius, decimal WaterActivity,
    OperationReceipt Receipt, TraceRef Trace);

public static class AqualabSerial
{
    public const string ProfileRevision = "1.0.0";
    public const string ReceiveWaterActivity = "food.water-activity.receive-reading";
    private const int MaxRecordBytes = 128;

    public static string ProfileId(AqualabModel model) => model switch
    {
        AqualabModel.Series4Te => "addium.aqualab-4te.serial-terminal",
        AqualabModel.Lite => "decagon.aqualab-lite.serial-terminal",
        AqualabModel.Tdl => "meter.aqualab-tdl.serial-terminal",
        _ => throw new ArgumentOutOfRangeException(nameof(model))
    };

    public static OperationCatalog Catalog { get; } = new(Enum.GetValues<AqualabModel>().Select(model =>
        new OperationDefinition(ReceiveWaterActivity, 1, OperationKind.Event, null, null,
            OperationCapabilities.Observe | OperationCapabilities.Decode, OperationCompletionScope.MessageExchange,
            ProfileId(model), ProfileRevision, [model switch
            {
                AqualabModel.Series4Te => "AquaLab Series Four, §11.3, Table 2: https://www.scribd.com/document/464704280/13484-AquaLab-Series-Four",
                AqualabModel.Lite => "AquaLab LITE, §5: https://device.report/m/d570f4581b0aac775910269d315b2ded0b0d2d4eedf8e6b7259b91752f4b8383.pdf#page=35",
                _ => "AquaLab TDL, §11.3, Table 2: https://mail.tms-lab.com.my/product/meter-aqualab-tdl-benchtop-water-activity-meter/?attachment_id=635&download_file=5cd51fc136034#page=61"
            }]) { Initiator = OperationInitiator.Instrument }), []);

    public static async Task<AqualabMeasurement> ReceiveAsync(Guid receptionId, AqualabModel model, Stream transport,
        ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var definition = Select(receptionId, model, OperationCapabilities.Observe);
        var response = await AsciiLineQuery.ReceiveAsync(transport, trace, timeout, MaxRecordBytes, cancellationToken)
            .ConfigureAwait(false);
        return Parse(receptionId, definition, response.Line, response.Trace);
    }

    /// <summary>Interprets one complete native terminal record whose boundary the host has identified.</summary>
    public static AqualabMeasurement Decode(Guid receptionId, AqualabModel model, ReadOnlyMemory<byte> record, ITraceSink trace)
    {
        var definition = Select(receptionId, model, OperationCapabilities.Decode);
        ArgumentNullException.ThrowIfNull(trace);
        if (record.IsEmpty || record.Length > MaxRecordBytes) throw new InvalidDataException("aqualab.record.length");
        trace.EnsureReady();
        var sequence = trace.Write(TraceDirection.Received, record.Span, "aqualab.terminal");
        if (!Ascii.IsValid(record.Span)) throw new InvalidDataException("aqualab.record.encoding");
        var line = Encoding.ASCII.GetString(record.Span);
        if (line.EndsWith("\r\n", StringComparison.Ordinal)) line = line[..^2];
        else if (line.EndsWith('\r') || line.EndsWith('\n')) line = line[..^1];
        return Parse(receptionId, definition, line, new(trace.TraceId, sequence, sequence));
    }

    private static OperationDefinition Select(Guid receptionId, AqualabModel model, OperationCapabilities required)
    {
        if (receptionId == Guid.Empty) throw new ArgumentException("aqualab.reception.invalid", nameof(receptionId));
        return Catalog.Select(ProfileId(model), ProfileRevision, ReceiveWaterActivity, 1, null, required);
    }

    private static AqualabMeasurement Parse(Guid receptionId, OperationDefinition definition, string line, TraceRef trace)
    {
        if (line.Any(ch => ch != '\t' && char.IsControl(ch))) throw new InvalidDataException("aqualab.record.encoding");
        if (line.Split(',') is not [var time, var temperature, var activity] ||
            !TryNumber(time, out var minutes) || minutes < 0 ||
            !TryNumber(temperature, out var celsius) ||
            !TryNumber(activity, out var aw) || aw is < 0 or > 1)
            throw new InvalidDataException("aqualab.record.measurement");

        var receipt = new OperationReceipt(receptionId, definition.Id, OperationState.Completed, definition.CompletionScope,
            OperationEvidence.DeviceReported, false, trace.LastSequence, "aqualab.reading.received");
        return new(minutes, celsius, aw, receipt, trace);
    }

    private static bool TryNumber(string input, out decimal number) =>
        decimal.TryParse(input.Trim(' ', '\t'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out number);
}
