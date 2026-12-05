using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;

namespace Astm.Plugin.Kern.Dab;

public sealed record DabMoistureReading(int ReportSlot, string MachineType, string HeatingMode, string StopMode,
    decimal HeatingTemperatureCelsius, string ElapsedTimeText, decimal WetGrams, decimal DryGrams, decimal MoisturePercent);
public sealed record DabMoistureResult(DabMoistureReading Reading, OperationReceipt Receipt, TraceRef Trace);

public static class DabMoistureReport
{
    public const string ProfileId = "kern.dab-100-3.serial-print";
    public const string ProfileRevision = "1.0.0";
    public const string ReceiveMoisture = "metrology.moisture.receive-final-report";
    private const int MaxReportBytes = 2048;
    private const string MachineType = "DAB 100-3";
    private const string Header = "MOISTURE DETERMINATION (";
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    public static OperationContractReference OutputContract { get; } = new("metrology.moisture.kern-dab.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReceiveMoisture, 1, OperationKind.Event, null, OutputContract, OperationCapabilities.Decode,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["KERN DAB-BA-e-2014, §§12.1–12.4: https://dok.kern-sohn.com/manuals/files/English/dab-ba-e-2014.pdf#page=40"])
        { Initiator = OperationInitiator.Instrument }],
        [new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["reportSlot"] = new(new(OperationDataKind.Integer), OperationFieldRequirement.Required),
                ["machineType"] = new(new(OperationDataKind.String) { AllowedValues = [MachineType] }, OperationFieldRequirement.Required),
                ["heatingMode"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["stopMode"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["heatingTemperatureCelsius"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["elapsedTimeText"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["wetGrams"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["dryGrams"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["moisturePercent"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required)
            }
        })]);

    /// <summary>Decodes one complete final serial print report delimited by the host. Captures its original bytes before decoding.</summary>
    public static DabMoistureResult Decode(Guid receptionId, ReadOnlyMemory<byte> report, ITraceSink trace)
    {
        if (receptionId == Guid.Empty) throw new ArgumentException("kern.dab.reception.invalid", nameof(receptionId));
        ArgumentNullException.ThrowIfNull(trace);
        if (report.IsEmpty || report.Length > MaxReportBytes) throw new ArgumentOutOfRangeException(nameof(report));
        trace.EnsureReady();
        var sequence = trace.Write(TraceDirection.Received, report.Span, "kern.dab.print.report");
        var reading = ReadReport(ReadText(report.Span));
        var receipt = new OperationReceipt(receptionId, ReceiveMoisture, OperationState.Completed, OperationCompletionScope.MessageExchange,
            OperationEvidence.DeviceReported, false, sequence, "kern.dab.moisture.received");
        return new(reading, receipt, new(trace.TraceId, sequence, sequence));
    }

    private static string ReadText(ReadOnlySpan<byte> report)
    {
        string text;
        try { text = StrictUtf8.GetString(report); }
        catch (DecoderFallbackException exception) { throw new InvalidDataException("kern.dab.report.encoding", exception); }
        foreach (var character in text)
        {
            if (character is not ('\t' or '\r' or '\n' or '°') && (character is < ' ' or > '~'))
                throw new InvalidDataException("kern.dab.report.encoding");
        }
        return text;
    }

    private static DabMoistureReading ReadReport(string text)
    {
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0 || lines[0].Length != Header.Length + 2 || !lines[0].StartsWith(Header, StringComparison.Ordinal) ||
            lines[0][^2] is < '1' or > '5' || lines[0][^1] != ')')
            throw new InvalidDataException("kern.dab.report.header");

        var index = 1;
        var machine = ReadField("Machine Type:");
        if (machine != MachineType) throw new InvalidDataException("kern.dab.report.machine");
        var heatingMode = ReadField("Heating Mode:");
        var stopMode = ReadField("Stop Mode:");
        var temperatureText = ReadField("Heating Temp:");
        var temperature = ReadAmount(temperatureText, temperatureText.EndsWith("°C", StringComparison.Ordinal) ? "°C" : "C");
        var time = ReadField("Time elapsed:");
        var wet = ReadAmount(ReadField("Wet W:"), "g");
        var dry = ReadAmount(ReadField("Dry W:"), "g");
        var moisture = ReadAmount(ReadField("Moisture:"), "%M");
        if (wet <= 0m || dry < 0m) throw new InvalidDataException("kern.dab.report.mass");
        if (index != lines.Length) throw new InvalidDataException("kern.dab.report.trailing-data");
        return new(lines[0][^2] - '0', machine, heatingMode, stopMode, temperature, time, wet, dry, moisture);

        string ReadField(string label)
        {
            if (index >= lines.Length || !lines[index].StartsWith(label, StringComparison.Ordinal))
                throw new InvalidDataException("kern.dab.report.field");
            var value = lines[index++][label.Length..].Trim();
            if (value.Length != 0) return value;
            if (index >= lines.Length) throw new InvalidDataException("kern.dab.report.field");
            return lines[index++];
        }
    }

    private static decimal ReadAmount(string original, string unit)
    {
        if (!original.EndsWith(unit, StringComparison.Ordinal) ||
            !decimal.TryParse(original.AsSpan(0, original.Length - unit.Length).TrimEnd(),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            throw new InvalidDataException("kern.dab.report.amount-or-unit");
        return value;
    }
}
