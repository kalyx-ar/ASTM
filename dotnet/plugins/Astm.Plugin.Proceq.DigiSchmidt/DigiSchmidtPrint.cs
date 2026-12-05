using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Astm.Abstractions.Tracing;
using Astm.Operations;

namespace Astm.Plugin.Proceq.DigiSchmidt;

public sealed record DigiSchmidtReading(string InstrumentIdentification, DateTime InstrumentTime, string SeriesId,
    string ImpactDirection, string AveragingMode, string OriginalSettings, IReadOnlyList<int> ReboundValues,
    decimal MeanRebound, decimal EstimatedStrengthMpa, decimal StandardDeviation, int MinimumRebound, int MaximumRebound);

public sealed record DigiSchmidtPrintResult(DigiSchmidtReading Reading, OperationReceipt Receipt, TraceRef Trace);

public static partial class DigiSchmidtPrint
{
    public const string ProfileId = "proceq.digi-schmidt-2000.serial-print";
    public const string ProfileRevision = "1.0.0";
    public const string ReceiveSeries = "metrology.concrete.receive-rebound-series";
    public static OperationContractReference OutputContract { get; } = new("metrology.concrete.digi-schmidt.series", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReceiveSeries, 1, OperationKind.Event, null, OutputContract, OperationCapabilities.Decode,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["Proceq Digi-Schmidt Operating Instructions, §5.2.4 Fig. 5.9: https://media.screeningeagle.com/asset/Downloads/DigiSchmidt_Operating%20Instructions_Multilingual_high.pdf"])
        { Initiator = OperationInitiator.Instrument }],
        [new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["instrumentIdentification"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["instrumentTime"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["seriesId"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["impactDirection"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["averagingMode"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["originalSettings"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["reboundValues"] = new(new(OperationDataKind.Array) { Items = new(OperationDataKind.Integer), MinItems = 1, MaxItems = 10 },
                    OperationFieldRequirement.Required),
                ["meanRebound"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["estimatedStrengthMpa"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["standardDeviation"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["minimumRebound"] = new(new(OperationDataKind.Integer), OperationFieldRequirement.Required),
                ["maximumRebound"] = new(new(OperationDataKind.Integer), OperationFieldRequirement.Required)
            }
        })]);

    /// <summary>Decodes one complete English metric print report bounded by the host. The instrument time has no offset.</summary>
    public static DigiSchmidtPrintResult Decode(Guid receptionId, ReadOnlyMemory<byte> report, ITraceSink trace)
    {
        if (receptionId == Guid.Empty) throw new ArgumentException("digischmidt.reception.invalid", nameof(receptionId));
        ArgumentNullException.ThrowIfNull(trace);
        if (report.IsEmpty || report.Length > 2048) throw new ArgumentOutOfRangeException(nameof(report));
        trace.EnsureReady();
        var sequence = trace.Write(TraceDirection.Received, report.Span, "digischmidt.print.series");
        // The manufacturer prints a superscript 2. Accept its ASCII, Latin-1 and UTF-8 renderings.
        var content = Encoding.Latin1.GetString(report.Span).Replace("\u00C2\u00B2", "²", StringComparison.Ordinal);
        foreach (var character in content)
        {
            if (character is not ('\r' or '\n' or '\t' or '²') && (character is < ' ' or > '~'))
                throw new InvalidDataException("digischmidt.print.encoding");
        }

        var lines = content.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length < 12 || !IsRule(lines[0], '*') || !IsRule(lines[3], '*') || !IsRule(lines[^1], '-') ||
            Unbox(lines[1]) != "DIGI-SCHMIDT 2000") throw new InvalidDataException("digischmidt.print.structure");
        var instrument = Unbox(lines[2]);
        var series = lines[5].Split('/', StringSplitOptions.TrimEntries);
        var time = string.Join(' ', Tokens(lines[4]));
        if (!DateTime.TryParseExact(time, "d.M.yyyy H:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp) ||
            series is not [var id, { Length: > 0 } direction, { Length: > 0 } mode] || id.Length < 2 || id[0] != '#')
            throw new InvalidDataException("digischmidt.print.series");

        var rebounds = lines[7..^4].SelectMany(Tokens).Select(ReadRebound).ToArray();
        if (rebounds.Length is < 1 or > 10) throw new InvalidDataException("digischmidt.print.reading-count");
        var summary = MeanPattern().Match(lines[^4]);
        var deviation = DeviationPattern().Match(lines[^3]);
        var extremes = ExtremesPattern().Match(lines[^2]);
        if (!summary.Success || !deviation.Success || !extremes.Success) throw new InvalidDataException("digischmidt.print.summary");

        var reading = new DigiSchmidtReading(instrument, timestamp, id[1..], direction, mode, lines[6], Array.AsReadOnly(rebounds),
            ReadDecimal(summary.Groups[1].Value), ReadDecimal(summary.Groups[2].Value), ReadDecimal(deviation.Groups[1].Value),
            ReadRebound(extremes.Groups[1].Value), ReadRebound(extremes.Groups[2].Value));
        var receipt = new OperationReceipt(receptionId, ReceiveSeries, OperationState.Completed, OperationCompletionScope.MessageExchange,
            OperationEvidence.DeviceReported, false, sequence, "digischmidt.rebound-series.received");
        return new(reading, receipt, new(trace.TraceId, sequence, sequence));
    }

    private static bool IsRule(string line, char value) => line.Length >= 3 && line.All(character => character == value);

    private static string Unbox(string line)
    {
        if (line.Length < 3 || line[0] != '*' || line[^1] != '*') throw new InvalidDataException("digischmidt.print.header");
        var field = line[1..^1].Trim();
        return field.Length > 0 ? field : throw new InvalidDataException("digischmidt.print.header");
    }

    private static string[] Tokens(string line) => line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);

    private static int ReadRebound(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        ? value : throw new InvalidDataException("digischmidt.print.rebound");

    private static decimal ReadDecimal(string text) => decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
        ? value : throw new InvalidDataException("digischmidt.print.number");

    private const string Number = @"([0-9]+(?:\.[0-9]+)?)";

    [GeneratedRegex(@"\AMean:[ \t]*" + Number + @"[ \t]*R[ \t]+" + Number + @"[ \t]*N/mm[2²]\z", RegexOptions.CultureInvariant)]
    private static partial Regex MeanPattern();

    [GeneratedRegex(@"\As:[ \t]*\+/-[ \t]*" + Number + @"\z", RegexOptions.CultureInvariant)]
    private static partial Regex DeviationPattern();

    [GeneratedRegex(@"\AMin/Max:[ \t]*([0-9]+)[ \t]*/[ \t]*([0-9]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex ExtremesPattern();
}
