using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Keysight.Truevolt;

public sealed record TruevoltReading(double Value, string Unit, string OriginalValue);
public sealed record TruevoltResult(TruevoltReading? Reading, OperationReceipt Receipt, TraceRef Trace);

public static class Truevolt34461A
{
    public const string ProfileId = "keysight.truevolt-34461a.scpi";
    public const string ProfileRevision = "1.0.0";
    public const string MeasureDcVoltage = "metrology.electrical.measure-dc-voltage";
    public const string MeasureAcVoltage = "metrology.electrical.measure-ac-voltage";
    public const string MeasureResistance = "metrology.electrical.measure-two-wire-resistance";

    private const string Manual = "Keysight Truevolt Series Operating and Service Guide (SCPI Programs Reference): https://www.keysight.com/us/en/assets/9018-03876/service-manuals/9018-03876.pdf";
    public static OperationContractReference InputContract { get; } = new("metrology.electrical.measure.input", 1);
    public static OperationContractReference OutputContract { get; } = new("metrology.electrical.measure.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        new[] { MeasureDcVoltage, MeasureAcVoltage, MeasureResistance }.Select(id => new OperationDefinition(id, 1,
            OperationKind.Query, InputContract, OutputContract, OperationCapabilities.Prepare | OperationCapabilities.Execute,
            OperationCompletionScope.DeviceExecution, ProfileId, ProfileRevision, [Manual])),
        [new(InputContract, new(OperationDataKind.Object)), new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["value"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["unit"] = new(new(OperationDataKind.String) { AllowedValues = ["V", "Ω"] }, OperationFieldRequirement.Required),
                ["originalValue"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required)
            }
        })]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request)
    {
        var (binding, definition) = Bind(request);
        return new(request, definition, "scpi", Encoding.ASCII.GetBytes(binding.Command));
    }

    public static async Task<TruevoltResult> ReadAsync(OperationEnvelope request, Stream transport, ITraceSink trace,
        TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var (binding, definition) = Bind(request);
        var command = Encoding.ASCII.GetBytes(binding.Command);
        // Host-side bound for a single ASCII numeric reading and line ending.
        var response = await AsciiLineQuery.ExchangeAsync(command, transport, trace, timeout, 128, cancellationToken)
            .ConfigureAwait(false);
        if (!double.TryParse(response.Line, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
            throw new InvalidDataException("truevolt.reply.number");

        var reading = Math.Abs(value) == 9.9e37 ? null : new TruevoltReading(value, binding.Unit, response.Line);
        var receipt = new OperationReceipt(request.OperationId, definition.Id,
            reading is null ? OperationState.Failed : OperationState.Completed, definition.CompletionScope,
            OperationEvidence.DeviceReported, true, response.Trace.LastSequence,
            reading is null ? "truevolt.measurement.overload" : "truevolt.measurement.read");
        return new(reading, receipt, response.Trace);
    }

    private static ((string Command, string Unit) Binding, OperationDefinition Definition) Bind(OperationEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("truevolt.request.invalid", nameof(request));

        var binding = definition.Id switch
        {
            MeasureDcVoltage => ("MEAS:VOLT:DC?\n", "V"),
            MeasureAcVoltage => ("MEAS:VOLT:AC?\n", "V"),
            MeasureResistance => ("MEAS:RES?\n", "Ω"),
            _ => throw new OperationCompatibilityException("truevolt.operation.unsupported")
        };
        return (binding, definition);
    }
}
