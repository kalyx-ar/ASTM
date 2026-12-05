using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;

namespace Astm.Plugin.Zehntner.Zol1150;

public sealed record Zol1150Reading(DateTime InstrumentTime, int AngleDegrees, decimal GlossUnits, decimal MaximumGlossUnits,
    decimal MinimumGlossUnits, decimal StandardDeviation, bool GlossAlarm, bool InstrumentError);

public sealed record Zol1150Result(Zol1150Reading Reported, OperationReceipt Receipt, TraceRef Trace);

public static class Zol1150Telemetry
{
    public const int UdpPort = 4450;
    public const string ProfileId = "zehntner.zol-1150.udp-dsm";
    public const string ProfileRevision = "1.0.0";
    public const string ReceiveGloss = "metrology.gloss.receive-measurement";
    public static OperationContractReference OutputContract { get; } = new("metrology.gloss.zol-1150.dsm", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReceiveGloss, 1, OperationKind.Event, null, OutputContract, OperationCapabilities.Decode,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["Proceq ZOL 1150 Manual V1.5, §10.2.1: https://media.screeningeagle.com/asset/Downloads/220315_ZOL1150-Manual_V1_5.pdf#page=32"])
        { Initiator = OperationInitiator.Instrument }],
        [new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["instrumentTime"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["angleDegrees"] = new(new(OperationDataKind.Integer), OperationFieldRequirement.Required),
                ["glossUnits"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["maximumGlossUnits"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["minimumGlossUnits"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["standardDeviation"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["glossAlarm"] = new(new(OperationDataKind.Boolean), OperationFieldRequirement.Required),
                ["instrumentError"] = new(new(OperationDataKind.Boolean), OperationFieldRequirement.Required)
            }
        })]);

    /// <summary>Decodes one complete DSM sentence from the host's UDP receiver. All reported values remain available when the device flags an error.</summary>
    public static Zol1150Result Decode(Guid receptionId, ReadOnlyMemory<byte> sentence, ITraceSink trace)
    {
        if (receptionId == Guid.Empty) throw new ArgumentException("zol1150.reception.invalid", nameof(receptionId));
        ArgumentNullException.ThrowIfNull(trace);
        if (sentence.IsEmpty || sentence.Length > 256) throw new ArgumentOutOfRangeException(nameof(sentence));
        trace.EnsureReady();
        var sequence = trace.Write(TraceDirection.Received, sentence.Span, "zol1150.dsm.frame");
        // The manual shows a degree symbol. Accept it in Latin-1 and UTF-8, or bare angles.
        var text = Encoding.Latin1.GetString(sentence.Span).TrimEnd('\r', '\n');
        if (text.Length == 0 || text[^1] != ';') throw new InvalidDataException("zol1150.dsm.terminator");
        var fields = text[..^1].Split('|');
        if (fields is not ["DSM", var time, var angle, var gloss, var max, var min, var deviation, var alarm, var error])
            throw new InvalidDataException("zol1150.dsm.fields");
        if (!DateTime.TryParseExact(time, "dd.MM.yyyy HH:mm:ss.fff", CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp))
            throw new InvalidDataException("zol1150.dsm.instrument-time");
        var angleDegrees = angle.Replace("\u00C2\u00B0", "°", StringComparison.Ordinal) switch
        {
            "20" or "20°" => 20,
            "60" or "60°" => 60,
            "85" or "85°" => 85,
            _ => throw new InvalidDataException("zol1150.dsm.angle")
        };

        var reading = new Zol1150Reading(timestamp, angleDegrees, ReadNumber(gloss), ReadNumber(max), ReadNumber(min),
            ReadNumber(deviation), ReadFlag(alarm), ReadFlag(error));
        var receipt = new OperationReceipt(receptionId, ReceiveGloss, reading.InstrumentError ? OperationState.Failed : OperationState.Completed,
            OperationCompletionScope.MessageExchange, OperationEvidence.DeviceReported, false, sequence,
            reading.InstrumentError ? "zol1150.device.error" : "zol1150.gloss.received");
        return new(reading, receipt, new(trace.TraceId, sequence, sequence));
    }

    private static decimal ReadNumber(string field) => !field.Contains('\0') && decimal.TryParse(field, NumberStyles.AllowLeadingSign |
        NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var number)
        ? number : throw new InvalidDataException("zol1150.dsm.number");

    private static bool ReadFlag(string field) => field switch
    {
        "0" => false,
        "1" => true,
        _ => throw new InvalidDataException("zol1150.dsm.flag")
    };
}
