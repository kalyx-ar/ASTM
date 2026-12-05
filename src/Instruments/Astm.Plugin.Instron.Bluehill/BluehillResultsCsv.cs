using Astm.Abstractions.Tracing;
using Astm.Formats.Industrial;
using Astm.Operations;

namespace Astm.Plugin.Instron.Bluehill;

public static class BluehillResultsCsv
{
    public const string ProfileId = "instron.bluehill-universal.results.csv";
    public const string ProfileRevision = "1.0.0";
    private static readonly CsvMeasurementProfile Profile = new(ProfileId, ProfileRevision,
        "Instron Bluehill Universal Results and Raw Data Export Options: https://www.instron.com/wp-content/uploads/2024/06/bluehill-universal-results-and-raw-data-exports.pdf");

    public static OperationCatalog Catalog => Profile.Catalog;

    public static IndustrialExportBatch Import(Guid receptionId, ReadOnlyMemory<byte> content, CsvExportLayout layout,
        IReadOnlyList<CsvMeasurementColumn> results, ITraceSink trace) => Profile.Import(receptionId, content, layout, results, trace);
}
