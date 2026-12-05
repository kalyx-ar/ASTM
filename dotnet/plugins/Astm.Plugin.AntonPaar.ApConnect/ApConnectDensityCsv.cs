using Astm.Abstractions.Tracing;
using Astm.Formats.Industrial;
using Astm.Operations;

namespace Astm.Plugin.AntonPaar.ApConnect;

public static class ApConnectDensityCsv
{
    public const string ProfileId = "anton-paar.dma.ap-connect.csv";
    public const string ProfileRevision = "1.0.0";
    private static readonly CsvMeasurementProfile Profile = new(ProfileId, ProfileRevision,
        "Anton Paar AP Connect, configurable CSV export: https://www.anton-paar.com/us-en/products/details/ap-connect/");

    public static OperationCatalog Catalog => Profile.Catalog;

    public static IndustrialExportBatch Import(Guid receptionId, ReadOnlyMemory<byte> content, CsvExportLayout layout,
        CsvValueColumn density, ITraceSink trace, CsvValueColumn? temperature = null)
    {
        ArgumentNullException.ThrowIfNull(density);
        CsvMeasurementColumn[] columns = temperature is null
            ? [new("density", density with { AllowEmpty = false })]
            : [new("density", density with { AllowEmpty = false }), new("temperature", temperature)];
        return Profile.Import(receptionId, content, layout, columns, trace);
    }
}
