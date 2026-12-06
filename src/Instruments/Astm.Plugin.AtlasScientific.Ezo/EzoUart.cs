using System.Globalization;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.AtlasScientific.Ezo;

public enum EzoCircuit { Ph, DissolvedOxygen }

public sealed record EzoReading(decimal? Value, string? OriginalValue, string Unit, OperationReceipt Receipt, TraceRef Trace);

/// <summary>Single UART readings with continuous output disabled and response codes enabled on the circuit.</summary>
public static class EzoUart
{
    public const string Revision = "1.0.0";
    public const string ReadPh = "water.ph.read-current";
    public const string ReadDissolvedOxygen = "water.dissolved-oxygen.read-current";
    private const string PhManual = "https://files.atlas-scientific.com/pH_EZO_Datasheet.pdf#page=13";
    private const string DoManual = "https://files.atlas-scientific.com/DO_EZO_Datasheet.pdf#page=11";
    public static OperationContractReference Input { get; } = new("atlas.ezo.read.input", 1);

    public static string ProfileId(EzoCircuit circuit) => circuit switch
    {
        EzoCircuit.Ph => "atlas-scientific.ezo-ph.uart",
        EzoCircuit.DissolvedOxygen => "atlas-scientific.ezo-do.uart",
        _ => throw new ArgumentOutOfRangeException(nameof(circuit))
    };

    public static OperationCatalog Catalog { get; } = new(
        [Definition(EzoCircuit.Ph, ReadPh, $"EZO-pH datasheet, UART data format, Single reading mode and Response codes: {PhManual}"),
         Definition(EzoCircuit.DissolvedOxygen, ReadDissolvedOxygen, $"EZO-DO datasheet pp. 11, 19, 26, 29: {DoManual}")],
        [new(Input, new(OperationDataKind.Object))]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request, EzoCircuit circuit)
    {
        ArgumentNullException.ThrowIfNull(request);
        var profile = ProfileId(circuit);
        var purpose = circuit == EzoCircuit.Ph ? ReadPh : ReadDissolvedOxygen;
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || definition.ProfileId != profile || definition.Id != purpose ||
            OperationDataValidator.Validate(Catalog.Resolve(Input), request.Data).Count != 0)
            throw new ArgumentException("ezo.request.invalid", nameof(request));
        return new(request, definition, "ezo-uart", "R\r"u8);
    }

    /// <summary>Reads one pH value or dissolved oxygen in mg/L from a synchronized UART stream.</summary>
    public static async Task<EzoReading> ReadAsync(OperationEnvelope request, EzoCircuit circuit,
        Stream transport, ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var operation = Prepare(request, circuit);
        var unit = circuit == EzoCircuit.Ph ? "pH" : "mg/L";
        string? data = null;
        // Include the measurement, both terminators and the response code in the budget.
        var maxBytes = (circuit == EzoCircuit.Ph ? 40 : 16) + 1 + 4;
        var reply = await AsciiLineQuery.ExchangeCarriageReturnAsync(operation.Bytes, transport, trace, timeout, maxBytes,
            cancellationToken, line =>
            {
                if (line.StartsWith('*')) return false;
                if (data is not null) throw new InvalidDataException("ezo.reply.multiple-readings");
                data = line;
                return true;
            }).ConfigureAwait(false);

        if (reply.Line is "*ER" or "*OV" or "*UV" or "*RS" or "*RE" or "*SL" or "*WA")
            return new(null, null, unit, Receipt(OperationState.Failed, reply.Line), reply.Trace);
        if (reply.Line != "*OK" || data is null ||
            !decimal.TryParse(data, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ||
            (circuit == EzoCircuit.DissolvedOxygen && value < 0))
            throw new InvalidDataException("ezo.reply.invalid-reading");

        return new(value, data, unit, Receipt(OperationState.Completed, "ezo.reading.received"), reply.Trace);

        OperationReceipt Receipt(OperationState state, string code) => new(request.OperationId, operation.Definition.Id, state,
            operation.Definition.CompletionScope, OperationEvidence.DeviceReported, true, reply.Trace.LastSequence, code);
    }

    private static OperationDefinition Definition(EzoCircuit circuit, string purpose, string evidence) =>
        new(purpose, 1, OperationKind.Query, Input, null, OperationCapabilities.Prepare | OperationCapabilities.Execute |
            OperationCapabilities.MeasureLatency, OperationCompletionScope.MessageExchange, ProfileId(circuit), Revision, [evidence]);
}
