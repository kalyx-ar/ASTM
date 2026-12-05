using System.Globalization;
using System.Text;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Fluke.ReferenceThermometer;

public enum FlukeThermometerModel { Fluke1523 = 1523, Fluke1524 = 1524 }
public sealed record FlukeTemperature(int Channel, string ProbeConversion, decimal Value, string OriginalValue, string Unit);
public sealed record FlukeTemperatureResult(FlukeTemperature? Reading, string? DeviceStatus, OperationReceipt Receipt, TraceRef Trace);

public static class ReferenceThermometer
{
    public const string ProfileId = "fluke.1523-1524.rs232";
    public const string ProfileRevision = "1.0.0";
    public const string ReadTemperature = "metrology.temperature.read-reference";
    private static readonly string[] PrtConversions = ["ITS", "ITS5", "CVD", "RPRT"];
    private static readonly string[] ThermocoupleConversions = ["B", "C", "E", "J", "K", "L", "M", "N", "R", "S", "T", "U"];
    public static OperationContractReference InputContract { get; } = new("metrology.temperature.fluke.input", 1);
    public static OperationContractReference OutputContract { get; } = new("metrology.temperature.fluke.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadTemperature, 1, OperationKind.Query, InputContract, OutputContract, OperationCapabilities.Prepare | OperationCapabilities.Execute,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["Fluke 1523/1524 Technical Guide, §§6.1–6.4, Table 20: https://assets.fluke.com/manuals/1523-24_tgeng0200.pdf#page=53"])],
        [new(InputContract, new(OperationDataKind.Object)), new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["channel"] = new(new(OperationDataKind.Integer), OperationFieldRequirement.Required),
                ["probeConversion"] = new(new(OperationDataKind.String) { AllowedValues = [.. PrtConversions, .. ThermocoupleConversions] },
                    OperationFieldRequirement.Required),
                ["value"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["originalValue"] = new(new(OperationDataKind.String) { MinLength = 1 }, OperationFieldRequirement.Required),
                ["unit"] = new(new(OperationDataKind.String) { AllowedValues = ["C", "F"] }, OperationFieldRequirement.Required)
            }
        })]);

    public static PreparedOperation<(FlukeThermometerModel Model, int Channel)> Prepare(OperationEnvelope request,
        FlukeThermometerModel model, int channel)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (model is not (FlukeThermometerModel.Fluke1523 or FlukeThermometerModel.Fluke1524))
            throw new ArgumentOutOfRangeException(nameof(model));
        if (channel != 1 && (channel != 2 || model != FlukeThermometerModel.Fluke1524))
            throw new ArgumentOutOfRangeException(nameof(channel));
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("fluke.request.invalid", nameof(request));
        return new(request.OperationId, definition, (model, channel));
    }

    /// <summary>Reads the last measurement. The caller owns the stream exclusively for the complete sequence.</summary>
    public static async Task<FlukeTemperatureResult> ReadAsync(OperationEnvelope request, FlukeThermometerModel model,
        int channel, Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var operation = Prepare(request, model, channel);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            var probeNumber = operation.Input.Channel.ToString(CultureInfo.InvariantCulture);
            var probe = await QueryAsync($"CALC{probeNumber}:CONV:NAM?", transport, trace, timeout, deadline.Token).ConfigureAwait(false);
            var conversion = probe.Line.Trim();
            var supportsConversion = PrtConversions.Contains(conversion, StringComparer.Ordinal) ||
                (operation.Input.Channel == 1 && ThermocoupleConversions.Contains(conversion, StringComparer.Ordinal));
            if (!supportsConversion)
                return Result(null, conversion, "fluke.probe.temperature-conversion-required", probe.Trace);

            var unitReply = await QueryAsync("UNIT:TEMP?", transport, trace, timeout, deadline.Token).ConfigureAwait(false);
            var unit = unitReply.Line.Trim();
            if (unit is not ("C" or "F")) throw new InvalidDataException("fluke.reply.temperature-unit");

            var measurement = await QueryAsync($"READ? {probeNumber}", transport, trace, timeout, deadline.Token).ConfigureAwait(false);
            var evidence = probe.Trace with { LastSequence = measurement.Trace.LastSequence };
            var original = measurement.Line.Trim();
            if (original is "0.0,OL" or "0.0, OL") return Result(null, original, "fluke.reading.unavailable", evidence);
            if (!decimal.TryParse(original, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                CultureInfo.InvariantCulture, out var value)) throw new InvalidDataException("fluke.reply.temperature");

            return Result(new(operation.Input.Channel, conversion, value, original, unit), null, "fluke.temperature.received", evidence);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("fluke.reply.timeout");
        }

        FlukeTemperatureResult Result(FlukeTemperature? reading, string? status, string code, TraceRef evidence) =>
            new(reading, status, new(operation.OperationId, operation.Definition.Id, reading is null ? OperationState.Failed : OperationState.Completed,
                operation.Definition.CompletionScope, OperationEvidence.DeviceReported, true, evidence.LastSequence, code), evidence);
    }

    private static Task<AsciiLineReply> QueryAsync(string command, Stream transport, ITraceSink trace, TimeSpan timeout,
        CancellationToken cancellationToken) =>
        AsciiLineQuery.ExchangeAsync(Encoding.ASCII.GetBytes(command + "\r\n"), transport, trace, timeout, 128, cancellationToken);
}
