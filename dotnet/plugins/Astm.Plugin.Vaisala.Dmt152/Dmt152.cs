using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Vaisala.Dmt152;

public sealed record Dmt152Reading(decimal DewPoint, string DewPointUnit, decimal Moisture, string MoistureUnit);
public sealed record Dmt152Result(Dmt152Reading? Reading, OperationReceipt Receipt, TraceRef Trace);

public static partial class Dmt152
{
    public const string ProfileId = "vaisala.dmt152.send";
    public const string ProfileRevision = "1.0.0";
    public const string ReadDewPoint = "metrology.gas.read-dew-point";
    public static OperationContractReference InputContract { get; } = new("metrology.gas.read-dew-point.input", 1);
    public static OperationContractReference OutputContract { get; } = new("metrology.gas.read-dew-point.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadDewPoint, 1, OperationKind.Query, InputContract, OutputContract,
            OperationCapabilities.Prepare | OperationCapabilities.Execute, OperationCompletionScope.MessageExchange,
            ProfileId, ProfileRevision,
            ["Vaisala M210865EN-K, serial line operation: https://docs.vaisala.com/r/M210865EN-K/en-US",
             "DMT152 error-state output: https://docs.vaisala.com/r/M210865EN-K/en-US/GUID-D0930B33-5653-4637-A7D8-62B683E0F770"])],
        [new(InputContract, new(OperationDataKind.Object)), new(OutputContract, new(OperationDataKind.Object)
        {
            Fields = new Dictionary<string, OperationDataField>
            {
                ["dewPoint"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["dewPointUnit"] = new(new(OperationDataKind.String) { AllowedValues = ["'C", "'F"] }, OperationFieldRequirement.Required),
                ["moisture"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                ["moistureUnit"] = new(new(OperationDataKind.String) { AllowedValues = ["ppm"] }, OperationFieldRequirement.Required)
            }
        })]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request, byte? address = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (address is > 99) throw new ArgumentOutOfRangeException(nameof(address));
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("dmt152.request.invalid", nameof(request));

        var command = address is { } id ? $"SEND {id.ToString(CultureInfo.InvariantCulture)}\r" : "SEND\r";
        return new(request, definition, "ascii-line", Encoding.ASCII.GetBytes(command));
    }

    public static async Task<Dmt152Result> ReadAsync(OperationEnvelope request, Stream transport, ITraceSink trace,
        TimeSpan timeout, byte? address = null, CancellationToken cancellationToken = default)
    {
        var operation = Prepare(request, address);
        var bytes = operation.Bytes;
        var echo = Encoding.ASCII.GetString(bytes.Span[..^1]);
        // The device can echo commands and show its prompt. The budget is a local bound covering both as well as the measurement line.
        var response = await AsciiLineQuery.ExchangeAsync(bytes, transport, trace, timeout, 512, cancellationToken, line =>
        {
            var text = StripPrompt(line);
            return text.Length == 0 || text.Equals(echo, StringComparison.OrdinalIgnoreCase);
        }).ConfigureAwait(false);
        var match = ReadingPattern().Match(StripPrompt(response.Line));
        if (!match.Success) throw new InvalidDataException("dmt152.reply.format");

        var dewPoint = match.Groups[1].Value;
        var moisture = match.Groups[3].Value;
        var reading = dewPoint[0] == '*' || moisture[0] == '*' ? null
            : new Dmt152Reading(ParseValue(dewPoint), match.Groups[2].Value, ParseValue(moisture), "ppm");
        var receipt = new OperationReceipt(request.OperationId, operation.Definition.Id,
            reading is null ? OperationState.Failed : OperationState.Completed, operation.Definition.CompletionScope,
            OperationEvidence.DeviceReported, true, response.Trace.LastSequence,
            reading is null ? "dmt152.measurement.unavailable" : "dmt152.measurement.read");
        return new(reading, receipt, response.Trace);
    }

    private static string StripPrompt(string line)
    {
        var trimmed = line.Trim();
        return trimmed.StartsWith('>') ? trimmed[1..].TrimStart() : trimmed;
    }

    private static decimal ParseValue(string value) => decimal.TryParse(value,
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
        ? number : throw new InvalidDataException("dmt152.reply.number");

    [GeneratedRegex(@"\ATdf=[ \t]*([+-]?[0-9]+(?:\.[0-9]+)?|\*+)[ \t]+('[CF])[ \t]+H2O=[ \t]*([+-]?[0-9]+(?:\.[0-9]+)?|\*+)[ \t]+ppm\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex ReadingPattern();
}
