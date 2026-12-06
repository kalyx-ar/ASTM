using System.Globalization;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;
using Microsoft.VisualBasic.FileIO;

namespace Astm.Plugin.DickeyJohn.Gac2500;

public enum GacTemperatureUnit { Celsius, Fahrenheit }
public enum GacTestWeightUnit { KilogramsPerHectolitre, PoundsPerBushel }

/// <summary>Zero-based positions confirmed against CSV01 from the installation.</summary>
public sealed record GacCsv01Layout(int FieldCount, int Sample, int Grain, int Moisture)
{
    public int? Temperature { get; init; }
    public GacTemperatureUnit? TemperatureUnit { get; init; }
    public int? TestWeight { get; init; }
    public GacTestWeightUnit? TestWeightUnit { get; init; }
    public int? Status { get; init; }
    public string? SuccessStatus { get; init; }
    public int? Timestamp { get; init; }
    public string CultureName { get; init; } = "";
}

public sealed record GacGrainReading(string? Sample, string? Grain, decimal? MoisturePercent, decimal? GrainTemperature,
    GacTemperatureUnit? TemperatureUnit, decimal? TestWeight, GacTestWeightUnit? TestWeightUnit, string? Status,
    string? OriginalTimestamp, IReadOnlyList<string> OriginalFields, OperationReceipt Receipt, TraceRef Trace);

public static class Gac2500Serial
{
    public const string ProfileId = "dickey-john.gac-2500-intl-c.csv01.rs232";
    public const string Revision = "1.0.0";
    public const string ReceiveGrain = "food.grain.receive-moisture";

    public static OperationCatalog Catalog { get; } = new(
        [new OperationDefinition(ReceiveGrain, 1, OperationKind.Event, null, null, OperationCapabilities.Observe,
            OperationCompletionScope.MessageExchange, ProfileId, Revision,
            ["DICKEY-john GAC 2500 INTL/C, 6017889 rev. A, Printer Setup and Units: https://dickey-john.com/getmedia/d8905c66-126f-4a40-bd8b-c4f5503077b2/6017889-GAC-2500-INTL-C-EN-Rev-A_Web.pdf#page=41"])
            { Initiator = OperationInitiator.Instrument }], []);

    /// <summary>Consumes one serial print record using the layout checked on the installed instrument.</summary>
    public static async Task<GacGrainReading> ReceiveAsync(Guid receptionId, GacCsv01Layout layout, Stream transport,
        ITraceSink trace, TimeSpan timeout, int maxRecordBytes, CancellationToken cancellationToken = default)
    {
        if (receptionId == Guid.Empty) throw new ArgumentException("gac2500.reception-id", nameof(receptionId));
        ArgumentNullException.ThrowIfNull(layout);
        if (layout.FieldCount < 3 || (layout.Status is null && layout.SuccessStatus is not null) ||
            layout.Temperature.HasValue != layout.TemperatureUnit.HasValue ||
            layout.TestWeight.HasValue != layout.TestWeightUnit.HasValue ||
            (layout.TemperatureUnit is { } tu && !Enum.IsDefined(tu)) ||
            (layout.TestWeightUnit is { } wu && !Enum.IsDefined(wu)))
            throw new ArgumentException("gac2500.layout", nameof(layout));
        int?[] configured = [layout.Sample, layout.Grain, layout.Moisture, layout.Temperature, layout.TestWeight, layout.Status, layout.Timestamp];
        var indices = configured.OfType<int>().ToArray();
        if (indices.Any(index => index < 0 || index >= layout.FieldCount) || indices.Distinct().Count() != indices.Length)
            throw new ArgumentException("gac2500.layout.columns", nameof(layout));
        var culture = CultureInfo.GetCultureInfo(layout.CultureName);
        var reply = await AsciiLineQuery.ReceiveAsync(transport, trace, timeout, maxRecordBytes, cancellationToken).ConfigureAwait(false);
        var fields = ParseCsv(reply.Line);
        if (fields.Length != layout.FieldCount) throw new InvalidDataException("gac2500.record.column-count");

        string? Field(int? column) => column is int i ? fields[i].Trim() : null;
        var status = Field(layout.Status);
        var success = layout.Status is null || status == (layout.SuccessStatus ?? "");
        var sample = Field(layout.Sample);
        var grain = Field(layout.Grain);
        decimal? moisture = null, temperature = null, testWeight = null;
        if (success)
        {
            if (string.IsNullOrEmpty(sample) || string.IsNullOrEmpty(grain)) throw new InvalidDataException("gac2500.record.identity");
            moisture = Number(fields[layout.Moisture], culture);
            if (moisture is < 0 or > 100) throw new InvalidDataException("gac2500.record.moisture");
            if (Field(layout.Temperature) is { Length: > 0 } t) temperature = Number(t, culture);
            if (Field(layout.TestWeight) is { Length: > 0 } w) testWeight = Number(w, culture);
        }

        var receipt = new OperationReceipt(receptionId, ReceiveGrain, success ? OperationState.Completed : OperationState.Failed,
            OperationCompletionScope.MessageExchange, OperationEvidence.DeviceReported, false, reply.Trace.LastSequence,
            success ? "gac2500.record.received" : "gac2500.record.device-error");
        return new(sample, grain, moisture, temperature, layout.TemperatureUnit, testWeight, layout.TestWeightUnit, status,
            Field(layout.Timestamp), Array.AsReadOnly(fields), receipt, reply.Trace);
    }

    private static string[] ParseCsv(string line)
    {
        using var parser = new TextFieldParser(new StringReader(line))
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");
        try { return parser.ReadFields() ?? throw new InvalidDataException("gac2500.record.empty"); }
        catch (MalformedLineException error) { throw new InvalidDataException("gac2500.record.csv", error); }
    }

    private static decimal Number(string field, CultureInfo culture) =>
        decimal.TryParse(field.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, culture, out var result)
            ? result : throw new InvalidDataException("gac2500.record.number");
}
