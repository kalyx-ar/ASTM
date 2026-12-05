using System.Text;
using Astm.Formats.Industrial;
using Astm.Operations;
using Astm.Plugin.AntonPaar.ApConnect;
using Astm.Plugin.Instron.Bluehill;
using Astm.Runtime.Tracing;

namespace Astm.Tests.Industrial;

public sealed class IndustrialCsvProfileTests
{
    [Fact]
    public void ApConnect_import_preserves_the_sample_density_temperature_method_and_source()
    {
        var content = "Muestra;Densidad;Unidad;Temperatura;Método;Fecha;Estado\r\n\"A;1\";0,84210;g/cm³;15,0;D4052;2026-12-05 16:10;Revisado\r\n"u8.ToArray();
        var layout = new CsvExportLayout("ap-campana-v1", "Muestra", ';', "es-AR")
        {
            MethodColumn = "Método", TimestampColumn = "Fecha", StatusColumn = "Estado"
        };
        var trace = new MemoryTraceSink();
        var reception = Guid.NewGuid();
        var batch = ApConnectDensityCsv.Import(reception, content, layout, new("Densidad", UnitColumn: "Unidad"),
            trace, new("Temperatura", FixedUnit: "°C"));

        var row = Assert.Single(batch.Records);
        Assert.Equal(2, row.SourceRecord);
        Assert.Equal("A;1", row.SubjectId);
        Assert.Equal("D4052", row.Method);
        Assert.Equal("2026-12-05 16:10", row.OriginalTimestamp);
        Assert.Equal("Revisado", row.Status);
        Assert.Equal(new IndustrialMeasurement("density", 0.84210m, "0,84210", "g/cm³"), row.Measurements[0]);
        Assert.Equal(new IndustrialMeasurement("temperature", 15.0m, "15,0", "°C"), row.Measurements[1]);
        Assert.Equal(reception, batch.Receipt.OperationId);
        Assert.Equal(OperationEvidence.ContentValidated, batch.Receipt.Evidence);
        Assert.Equal(layout.Id, batch.LayoutId);
        Assert.Equal(ApConnectDensityCsv.ProfileId, batch.ProfileId);
        var entry = Assert.Single(trace.Snapshot());
        Assert.Equal(entry.Sequence, batch.Trace.FirstSequence);
        Assert.Equal(content, entry.Data.ToArray());
    }

    [Fact]
    public void Bluehill_import_handles_utf16_report_heading_multiple_specimens_and_optional_results()
    {
        const string csv = "Results Table\r\nSpecimen\tBatch\tForce\tStrength\r\n\"Coupon \"\"A\"\"\"\tLot 7\t1.125e2\t28.50\r\nCoupon B\tLot 7\t95.0\t\r\n";
        byte[] content = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(csv)];
        var layout = new CsvExportLayout("bluehill-worksheet-v1", "Specimen", '\t',
            Encoding: CsvTextEncoding.Utf16LittleEndian, HeaderRecord: 2) { RunColumn = "Batch" };
        CsvMeasurementColumn[] columns = [new("maximum-force", new("Force", FixedUnit: "N")),
            new("tensile-strength", new("Strength", FixedUnit: "MPa", AllowEmpty: true))];

        var batch = BluehillResultsCsv.Import(Guid.NewGuid(), content, layout, columns, new MemoryTraceSink());
        Assert.Equal(BluehillResultsCsv.ProfileId, batch.ProfileId);
        Assert.Collection(batch.Records, row =>
        {
            Assert.Equal("Coupon \"A\"", row.SubjectId);
            Assert.Equal("Lot 7", row.RunId);
            Assert.Equal(new IndustrialMeasurement("maximum-force", 112.5m, "1.125e2", "N"), row.Measurements[0]);
            Assert.Equal(28.50m, row.Measurements[1].Value);
        }, row =>
        {
            Assert.Equal("Coupon B", row.SubjectId);
            Assert.Equal("maximum-force", Assert.Single(row.Measurements).Code);
        });
        Assert.Equal(OperationInitiator.Content, Assert.Single(BluehillResultsCsv.Catalog.Describe(batch.ProfileId)).Initiator);
    }

    [Theory]
    [InlineData("Sample,Density,Density\nA,1,2", "industrial.csv.header")]
    [InlineData("Sample,Another\nA,1", "industrial.csv.missing-column")]
    [InlineData("Sample,Density\nA,1,2", "industrial.csv.column-count")]
    [InlineData("Sample,Density\nA,\"1\nB,2", "industrial.csv.malformed-field")]
    [InlineData("Sample,Density\n,1", "industrial.csv.subject")]
    [InlineData("Sample,Density\nA,1\nB,", "industrial.csv.number")]
    [InlineData("Sample,Density\nA,\"1,001\"", "industrial.csv.number")]
    public void Malformed_or_ambiguous_export_keeps_original_without_returning_a_partial_batch(string csv, string code)
    {
        var content = Encoding.UTF8.GetBytes(csv);
        var trace = new MemoryTraceSink();
        var error = Assert.Throws<InvalidDataException>(() => ApConnectDensityCsv.Import(Guid.NewGuid(), content,
            new("density-v1", "Sample"), new("Density", FixedUnit: "g/cm3", AllowEmpty: true), trace));
        Assert.StartsWith(code, error.Message);
        Assert.Equal(content, Assert.Single(trace.Snapshot()).Data.ToArray());
    }

    [Fact]
    public void Invalid_utf8_and_unit_configuration_are_rejected()
    {
        var layout = new CsvExportLayout("density-v1", "Sample");
        var column = new CsvValueColumn("Density", FixedUnit: "g/cm3");
        var trace = new MemoryTraceSink();
        byte[] invalid = [.. "Sample,Density\n"u8, 0xFF, .. ",1"u8];
        Assert.Equal("industrial.csv.encoding", Assert.Throws<InvalidDataException>(() =>
            ApConnectDensityCsv.Import(Guid.NewGuid(), invalid, layout, column, trace)).Message);
        Assert.Throws<ArgumentException>(() => ApConnectDensityCsv.Import(Guid.NewGuid(), invalid, layout,
            column with { UnitColumn = "Unit" }, trace));
        Assert.Single(trace.Snapshot());
    }
}
