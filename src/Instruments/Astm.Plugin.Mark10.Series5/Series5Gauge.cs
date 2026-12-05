using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Mark10.Series5;

public sealed record Series5Reading(decimal Value, string OriginalValue, string Unit);
public sealed record Series5Result(Series5Reading? Reading, string? DeviceError, OperationReceipt Receipt, TraceRef Trace);

public static class Series5Gauge
{
    public const string ProfileId = "mark-10.series-5.gcl2";
    public const string ProfileRevision = "1.0.0";
    public const string ReadCurrent = "metrology.force.read-current";
    public const string ReadPeakTension = "metrology.force.read-peak-tension";
    public const string ReadPeakCompression = "metrology.force.read-peak-compression";
    public const string ReadAverage = "metrology.force.read-average";
    private const string Manual = "Mark-10 Series 5 User’s Guide §§9.1, 9.6–9.7 and 13: https://mark-10.com/downloads/product-downloads/manualSeries5.pdf";
    private static readonly string[] Units = ["lbF", "lbf", "ozF", "kgF", "gF", "N", "kN", "mN", "COF"];
    public static OperationContractReference InputContract { get; } = new("metrology.force.series-5.input", 1);
    public static OperationContractReference OutputContract { get; } = new("metrology.force.series-5.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        new[] { ReadCurrent, ReadPeakTension, ReadPeakCompression, ReadAverage }.Select(operation => new OperationDefinition(
            operation, 1, OperationKind.Query, InputContract, OutputContract, OperationCapabilities.Prepare | OperationCapabilities.Execute,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision, [Manual])),
        [new(InputContract, new(OperationDataKind.Object)), new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["value"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["originalValue"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["unit"] = new(new(OperationDataKind.String) { AllowedValues = Units }, OperationFieldRequirement.Required)
            }
        })]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("series5.request.invalid", nameof(request));

        var command = definition.Id switch
        {
            ReadCurrent => "?C\r",
            ReadPeakTension => "?PT\r",
            ReadPeakCompression => "?PC\r",
            ReadAverage => "?A\r",
            _ => throw new OperationCompatibilityException("series5.operation.unsupported")
        };
        return new(request, definition, "gcl2", Encoding.ASCII.GetBytes(command));
    }

    public static async Task<Series5Result> ReadAsync(OperationEnvelope request, Stream transport, ITraceSink trace,
        TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var operation = Prepare(request);
        var response = await AsciiLineQuery.ExchangeAsync(operation.Bytes, transport, trace, timeout, 128, cancellationToken)
            .ConfigureAwait(false);
        var line = response.Line.Trim();
        var deviceError = line is "*10" or "*11" or "*21" or "*22" or "*51" ? line : null;
        var reading = deviceError is null ? ReadValue(line) : null;
        var receipt = new OperationReceipt(operation.Request.OperationId, operation.Definition.Id,
            reading is null ? OperationState.Failed : OperationState.Completed, operation.Definition.CompletionScope,
            OperationEvidence.DeviceReported, true, response.Trace.LastSequence,
            reading is null ? "series5.device.error" : "series5.reading.received");
        return new(reading, deviceError, receipt, response.Trace);
    }

    private static Series5Reading ReadValue(string line)
    {
        var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields is not [var raw, var unit] || !Units.Contains(unit, StringComparer.Ordinal) ||
            !decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            throw new InvalidDataException("series5.reply.numeric-with-unit-required");
        return new(value, raw, unit);
    }
}
