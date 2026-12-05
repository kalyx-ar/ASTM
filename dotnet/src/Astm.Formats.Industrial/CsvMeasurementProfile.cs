using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Microsoft.VisualBasic.FileIO;

namespace Astm.Formats.Industrial;

public enum CsvTextEncoding { Utf8, Utf16LittleEndian, Utf16BigEndian, Ascii }

public sealed record CsvExportLayout(string Id, string SubjectColumn, char Separator = ',', string CultureName = "",
    CsvTextEncoding Encoding = CsvTextEncoding.Utf8, int HeaderRecord = 1)
{
    public string? RunColumn { get; init; }
    public string? MethodColumn { get; init; }
    public string? TimestampColumn { get; init; }
    public string? StatusColumn { get; init; }
}

public sealed record CsvValueColumn(string ValueColumn, string? UnitColumn = null, string? FixedUnit = null, bool AllowEmpty = false);
public sealed record CsvMeasurementColumn(string Code, CsvValueColumn Source);
public sealed record IndustrialMeasurement(string Code, decimal Value, string OriginalValue, string Unit);
public sealed record IndustrialExportRecord(int SourceRecord, string SubjectId, string? RunId, string? Method,
    string? OriginalTimestamp, string? Status, IReadOnlyList<IndustrialMeasurement> Measurements);
public sealed record IndustrialExportBatch(string ProfileId, string ProfileRevision, string LayoutId,
    TraceRef Trace, OperationReceipt Receipt, IReadOnlyList<IndustrialExportRecord> Records);

public sealed class CsvMeasurementProfile(string id, string revision, string evidence)
{
    public const string ImportOperation = "metrology.measurements.import-delimited";
    // Bound host-supplied content independently of any instrument settings.
    private const int MaxContentBytes = 16 * 1024 * 1024;
    private const int MaxRecords = 100_000;
    private const int MaxColumns = 256;
    private const int MaxMeasurements = 250_000;

    public OperationCatalog Catalog { get; } = new(
        [new(ImportOperation, 1, OperationKind.Import, null, null, OperationCapabilities.Decode,
            OperationCompletionScope.ContentImport, id, revision, [evidence]) { Initiator = OperationInitiator.Content }], []);

    public IndustrialExportBatch Import(Guid receptionId, ReadOnlyMemory<byte> content, CsvExportLayout layout,
        IReadOnlyList<CsvMeasurementColumn> measurements, ITraceSink trace)
    {
        if (receptionId == Guid.Empty) throw new ArgumentException("industrial.csv.reception-id", nameof(receptionId));
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(measurements);
        ArgumentNullException.ThrowIfNull(trace);
        if (content.IsEmpty || content.Length > MaxContentBytes)
            throw new ArgumentOutOfRangeException(nameof(content), "industrial.csv.content-length");
        if (string.IsNullOrWhiteSpace(layout.Id) || string.IsNullOrWhiteSpace(layout.SubjectColumn) ||
            layout.HeaderRecord is < 1 or >= MaxRecords || layout.Separator is '"' or ' ' ||
            (char.IsControl(layout.Separator) && layout.Separator != '\t'))
            throw new ArgumentException("industrial.csv.layout", nameof(layout));

        var encoding = ResolveEncoding(layout.Encoding);
        var culture = CultureInfo.GetCultureInfo(layout.CultureName);
        var columns = measurements.ToArray();
        ValidateMeasurements(columns);

        trace.EnsureReady();
        var sequence = trace.Write(TraceDirection.Received, content.Span, "industrial.csv.content");
        var reference = new TraceRef(trace.TraceId, sequence, sequence);
        var records = Parse(content.Span, layout, columns, encoding, culture);
        var receipt = new OperationReceipt(receptionId, ImportOperation, OperationState.Completed,
            OperationCompletionScope.ContentImport, OperationEvidence.ContentValidated, false, sequence, "industrial.csv.decoded");
        return new(id, revision, layout.Id, reference, receipt, records);
    }

    private static IReadOnlyList<IndustrialExportRecord> Parse(ReadOnlySpan<byte> content, CsvExportLayout layout,
        CsvMeasurementColumn[] columns, Encoding encoding, CultureInfo culture)
    {
        string text;
        try { text = encoding.GetString(content); }
        catch (DecoderFallbackException error) { throw new InvalidDataException("industrial.csv.encoding", error); }
        if (text.Length > 0 && text[0] == '\uFEFF') text = text[1..];
        if (text.Contains('\0')) throw new InvalidDataException("industrial.csv.encoding");

        using var parser = new TextFieldParser(new StringReader(text))
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(layout.Separator.ToString());

        var record = 1;
        while (record < layout.HeaderRecord)
            _ = ReadRequired(parser, record++);
        var header = ReadRequired(parser, record);
        var byName = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < header.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(header[i]) || !byName.TryAdd(header[i].Trim(), i))
                throw FormatError("header", record);
        }

        int Index(string? name) => name is null ? -1 : byName.TryGetValue(name, out var index) ? index
            : throw FormatError("missing-column", layout.HeaderRecord);
        var subject = Index(layout.SubjectColumn);
        var run = Index(layout.RunColumn);
        var method = Index(layout.MethodColumn);
        var timestamp = Index(layout.TimestampColumn);
        var status = Index(layout.StatusColumn);
        var mapped = columns.Select(column => new MappedColumn(column, Index(column.Source.ValueColumn), Index(column.Source.UnitColumn))).ToArray();

        var records = new List<IndustrialExportRecord>();
        var measurementCount = 0;
        while (!parser.EndOfData)
        {
            var row = ReadRequired(parser, ++record);
            if (row.Length != header.Length) throw FormatError("column-count", record);
            var subjectId = Required(row[subject], "subject", record);
            var values = ReadMeasurements(mapped, row, culture, record);
            measurementCount += values.Count;
            if (measurementCount > MaxMeasurements) throw FormatError("measurement-limit", record);
            records.Add(new(record, subjectId, Optional(row, run), Optional(row, method), Optional(row, timestamp),
                Optional(row, status), values));
        }
        if (records.Count == 0) throw FormatError("no-results", record);
        return records.AsReadOnly();
    }

    private static string[] ReadRequired(TextFieldParser parser, int record)
    {
        if (record > MaxRecords) throw FormatError("record-limit", record);
        try
        {
            var row = parser.ReadFields() ?? throw FormatError("missing-record", record);
            return row.Length <= MaxColumns ? row : throw FormatError("column-limit", record);
        }
        catch (MalformedLineException) { throw FormatError("malformed-field", record); }
    }

    private static IReadOnlyList<IndustrialMeasurement> ReadMeasurements(MappedColumn[] columns, string[] row,
        CultureInfo culture, int record)
    {
        var values = new List<IndustrialMeasurement>(columns.Length);
        foreach (var mapped in columns)
        {
            var raw = row[mapped.ValueIndex];
            if (string.IsNullOrWhiteSpace(raw) && mapped.Column.Source.AllowEmpty) continue;
            const NumberStyles styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
            if (!decimal.TryParse(raw.Trim(), styles, culture, out var value)) throw FormatError("number", record);
            var unit = mapped.UnitIndex < 0 ? mapped.Column.Source.FixedUnit! : Required(row[mapped.UnitIndex], "unit", record);
            values.Add(new(mapped.Column.Code, value, raw, unit));
        }
        if (values.Count == 0) throw FormatError("no-measurements", record);
        return values.AsReadOnly();
    }

    private static void ValidateMeasurements(CsvMeasurementColumn[] columns)
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);
        if (columns.Length is < 1 or > MaxColumns) throw new ArgumentException("industrial.csv.measurements");
        foreach (var column in columns)
        {
            if (column?.Source is null || string.IsNullOrWhiteSpace(column.Code) || !codes.Add(column.Code) ||
                string.IsNullOrWhiteSpace(column.Source.ValueColumn) ||
                (column.Source.UnitColumn is null) == (column.Source.FixedUnit is null) ||
                string.IsNullOrWhiteSpace(column.Source.UnitColumn ?? column.Source.FixedUnit))
                throw new ArgumentException("industrial.csv.measurement");
        }
    }

    private static Encoding ResolveEncoding(CsvTextEncoding encoding) => encoding switch
    {
        CsvTextEncoding.Utf8 => new UTF8Encoding(false, true),
        CsvTextEncoding.Utf16LittleEndian => new UnicodeEncoding(false, false, true),
        CsvTextEncoding.Utf16BigEndian => new UnicodeEncoding(true, false, true),
        CsvTextEncoding.Ascii => Encoding.GetEncoding(20127, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback),
        _ => throw new ArgumentOutOfRangeException(nameof(encoding))
    };

    private static string Required(string value, string code, int record) => string.IsNullOrWhiteSpace(value)
        ? throw FormatError(code, record) : value;
    private static string? Optional(string[] row, int index) => index < 0 || string.IsNullOrWhiteSpace(row[index]) ? null : row[index];
    private static InvalidDataException FormatError(string code, int record) => new($"industrial.csv.{code} (record {record})");
    private sealed record MappedColumn(CsvMeasurementColumn Column, int ValueIndex, int UnitIndex);
}
