using System.Globalization;
using System.Text;
using System.Text.Json;
using Astm.Abstractions.Tracing;
using Astm.Operations;

namespace Astm.Plugin.MettlerToledo.MtSics;

public sealed record StableWeight(decimal Value, string OriginalValue, string Unit);
public sealed record StableWeightResult(StableWeight? Weight, OperationReceipt Receipt, TraceRef Trace);

public static class MtSicsBalance
{
    public const string ProfileId = "mettler-toledo.xpr.mt-sics";
    public const string ProfileRevision = "1.0.0";
    public const string ReadStableWeight = "metrology.weight.read-stable";

    private const string Manual = "https://www.mt.com/dam/P5/labtec/04_Micro_And_Ultra_Micro_Balances/03_Documentations/06_Guides/Reference_Manual_MT-SICS-XPR_EN.pdf";
    // The XPR manual, sections 2.2.1 and S, documents 12 characters for extended weight, up to 5 for the unit, and CRLF.
    private const int MaxReplyBytes = 4 + 12 + 1 + 5 + 2;
    public static OperationContractReference InputContract { get; } = new("metrology.weight.read-stable.input", 1);
    public static OperationContractReference OutputContract { get; } = new("metrology.weight.read-stable.result", 1);

    public static OperationCatalog Catalog { get; } = new(
        [new(ReadStableWeight, 1, OperationKind.Query, InputContract, OutputContract,
            OperationCapabilities.Prepare | OperationCapabilities.Execute | OperationCapabilities.MeasureLatency, OperationCompletionScope.MessageExchange,
            ProfileId, ProfileRevision, [$"METTLER TOLEDO XPR / XPR Essential, MT-SICS Interface Commands, §2 and S: {Manual}"])],
        [new(InputContract, new(OperationDataKind.Object)),
            new(OutputContract, new(OperationDataKind.Object)
            {
                Fields = new Dictionary<string, OperationDataField>
                {
                    ["value"] = new(new(OperationDataKind.Number), OperationFieldRequirement.Required),
                    ["originalValue"] = new(new(OperationDataKind.String) { MinLength = 1, MaxLength = 12 }, OperationFieldRequirement.Required),
                    ["unit"] = new(new(OperationDataKind.String) { MinLength = 1, MaxLength = 5 }, OperationFieldRequirement.Required)
                }
            })]);

    public static PreparedOperationMessage Prepare(OperationEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var definition = Catalog.Select(request.ProfileId, request.ProfileRevision, request.Purpose, request.Major,
            request.Contract, OperationCapabilities.Prepare);
        if (request.OperationId == Guid.Empty || OperationDataValidator.Validate(Catalog.Resolve(InputContract), request.Data).Count != 0)
            throw new ArgumentException("mt-sics.request.invalid", nameof(request));
        return new(request, definition, "mt-sics", "S\r\n"u8);
    }

    /// <summary>Uses an exclusive, synchronized stream owned by the caller. After an interrupted exchange,
    /// the caller must reestablish synchronization before sending another request.</summary>
    public static async Task<StableWeightResult> ReadAsync(OperationEnvelope request, Stream transport, ITraceSink trace,
        TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        var prepared = Prepare(request);
        if (!transport.CanRead || !transport.CanWrite)
            throw new ArgumentException("mt-sics.transport.duplex-required", nameof(transport));

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var token = deadline.Token;
        token.ThrowIfCancellationRequested();
        trace.EnsureReady();

        try
        {
            var command = prepared.Bytes;
            trace.Write(TraceDirection.Transmitted, command.Span);
            await transport.WriteAsync(command, token).ConfigureAwait(false);
            await transport.FlushAsync(token).ConfigureAwait(false);
            return await ReadReplyAsync(prepared, transport, trace, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("mt-sics.reply.timeout");
        }
    }

    /// <summary>Measures repeated stable-weight queries through the caller's exclusive, synchronized transport.</summary>
    /// <remarks>Uses the read deadline supplied by the caller. Reestablish synchronization after an interrupted exchange.</remarks>
    public static async Task<OperationLatencyReport> MeasureLatencyAsync(Stream transport, ITraceSink trace, TimeSpan operationTimeout,
        OperationLatencyMode mode = OperationLatencyMode.Quick, CancellationToken cancellationToken = default)
    {
        var definition = Catalog.Describe(ProfileId).Single(operation => operation.Id == ReadStableWeight);
        using var input = JsonDocument.Parse("{}");
        return await OperationLatency.MeasureAsync(definition, async (operationId, token) =>
        {
            var request = new OperationEnvelope(operationId, ReadStableWeight, definition.Major, ProfileId,
                ProfileRevision, InputContract, input.RootElement);
            var result = await ReadAsync(request, transport, trace, operationTimeout, token).ConfigureAwait(false);
            return result.Receipt;
        }, mode, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<StableWeightResult> ReadReplyAsync(PreparedOperationMessage operation,
        Stream transport, ITraceSink trace, CancellationToken cancellationToken)
    {
        var reply = new byte[MaxReplyBytes];
        var length = 0;
        long lastSequence = -1;
        try
        {
            // Consume just one response so later exchanges never lose bytes to read-ahead.
            while (length < reply.Length)
            {
                if (await transport.ReadAsync(reply.AsMemory(length, 1), cancellationToken).ConfigureAwait(false) == 0)
                    throw new EndOfStreamException("mt-sics.reply.incomplete");
                if (reply[length++] == (byte)'\n')
                    break;
            }
        }
        finally
        {
            if (length > 0)
                lastSequence = trace.Write(TraceDirection.Received, reply.AsSpan(0, length));
        }

        if (length < 2 || !reply.AsSpan(length - 2, 2).SequenceEqual("\r\n"u8))
            throw new InvalidDataException("mt-sics.reply.framing");

        var (weight, code) = DecodeReply(reply.AsSpan(0, length - 2));
        var receipt = new OperationReceipt(operation.Request.OperationId, operation.Definition.Id,
            weight is null ? OperationState.Failed : OperationState.Completed, operation.Definition.CompletionScope,
            OperationEvidence.DeviceReported, true, lastSequence, code);
        return new(weight, receipt, new(trace.TraceId, lastSequence, lastSequence));
    }

    private static (StableWeight? Weight, string Code) DecodeReply(ReadOnlySpan<byte> reply)
    {
        if (!Ascii.IsValid(reply))
            throw new InvalidDataException("mt-sics.reply.encoding");

        var line = Encoding.ASCII.GetString(reply);
        if (line.Any(character => character is < ' ' or > '~'))
            throw new InvalidDataException("mt-sics.reply.encoding");

        var error = line switch
        {
            "S I" => "mt-sics.weight.unavailable",
            "S L" => "mt-sics.weight.rejected",
            "S +" => "mt-sics.weight.overload",
            "S -" => "mt-sics.weight.underload",
            _ => null
        };
        if (error is not null)
            return (null, error);

        var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (!line.StartsWith("S S ", StringComparison.Ordinal) ||
            fields is not ["S", "S", { Length: <= 12 } raw, { Length: <= 5 } unit] ||
            !decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var value))
            throw new InvalidDataException("mt-sics.reply.unrecognized");

        return (new(value, raw, unit), "mt-sics.weight.stable");
    }
}
