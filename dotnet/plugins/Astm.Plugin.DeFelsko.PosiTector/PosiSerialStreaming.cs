using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Astm.Abstractions.Tracing;
using Astm.Operations;

namespace Astm.Plugin.DeFelsko.PosiTector;

public enum PosiInstrument
{
    Coating6000, Ultrasonic200, SurfaceProfileSpg, ShoreHardnessShd, PullOffAtA,
    WallThicknessUtg, ReplicaTapeRtrH, DewPointDpm, SolubleSaltsSst, PowderCoatingPc
}

public sealed record PosiMeasurement(string Code, string OriginalLabel, decimal Value, string OriginalValue,
    string? Unit, string? Material);

public sealed record PosiSerialResult(IReadOnlyList<PosiMeasurement> Measurements, OperationReceipt Receipt, TraceRef Trace);

public static partial class PosiSerialStreaming
{
    public const string ProfileRevision = "1.0.0";
    public const string ReceiveReading = "metrology.materials.receive-reading";
    private const int MaxReceiveBytes = 1024;
    private const byte Stx = 0x02;
    private const byte Eot = 0x04;
    private static readonly string[] LengthUnits = ["mils", "um", "micron", "microns", "mm", "inch"];

    public static string ProfileId(PosiInstrument instrument) => instrument switch
    {
        PosiInstrument.Coating6000 => "defelsko.positector-6000.usb-serial",
        PosiInstrument.Ultrasonic200 => "defelsko.positector-200.usb-serial",
        PosiInstrument.SurfaceProfileSpg => "defelsko.positector-spg.usb-serial",
        PosiInstrument.ShoreHardnessShd => "defelsko.positector-shd.usb-serial",
        PosiInstrument.PullOffAtA => "defelsko.positest-at-a.usb-serial",
        PosiInstrument.WallThicknessUtg => "defelsko.positector-utg.usb-serial",
        PosiInstrument.ReplicaTapeRtrH => "defelsko.positector-rtr-h.usb-serial",
        PosiInstrument.DewPointDpm => "defelsko.positector-dpm.usb-serial",
        PosiInstrument.SolubleSaltsSst => "defelsko.positector-sst.usb-serial",
        PosiInstrument.PowderCoatingPc => "defelsko.positector-pc.usb-serial",
        _ => throw new ArgumentOutOfRangeException(nameof(instrument))
    };

    public static OperationCatalog Catalog { get; } = new(Enum.GetValues<PosiInstrument>().Select(instrument =>
        new OperationDefinition(ReceiveReading, 1, OperationKind.Event, null, null, OperationCapabilities.Observe,
            OperationCompletionScope.MessageExchange, ProfileId(instrument), ProfileRevision,
            ["DeFelsko USB Serial Streaming, Data Stream Format: https://www.defelsko.com/resource-pages/setup-usb-serial-streaming-mode",
             "DeFelsko PosiTector Advanced USB Serial guide, pp. 8–11: https://dl.defelsko.com/resources/PosiTectorAdvanced-USBserial.pdf"])
        { Initiator = OperationInitiator.Instrument }), []);

    public static async Task<PosiSerialResult> ReceiveAsync(Guid receptionId, PosiInstrument instrument, Stream transport,
        ITraceSink trace, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        if (receptionId == Guid.Empty) throw new ArgumentException("posi.reception.invalid", nameof(receptionId));
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        if (!transport.CanRead) throw new ArgumentException("posi.transport.read", nameof(transport));
        var definition = Catalog.Select(ProfileId(instrument), ProfileRevision, ReceiveReading, 1, null, OperationCapabilities.Observe);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var token = deadline.Token;
        token.ThrowIfCancellationRequested();
        trace.EnsureReady();
        (ReadOnlyMemory<byte> Payload, TraceRef Trace) response;
        try { response = await ReadFrameAsync(transport, trace, token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        { throw new TimeoutException("posi.reply.timeout"); }

        var measurements = Interpret(instrument, response.Payload.Span);
        var (state, code) = ResultState(instrument, measurements);
        var receipt = new OperationReceipt(receptionId, definition.Id, state, definition.CompletionScope,
            OperationEvidence.DeviceReported, false, response.Trace.LastSequence, code);
        return new(measurements, receipt, response.Trace);
    }

    private static async Task<(ReadOnlyMemory<byte>, TraceRef)> ReadFrameAsync(Stream transport, ITraceSink trace,
        CancellationToken token)
    {
        var bytes = new byte[MaxReceiveBytes];
        var received = 0;
        var start = -1;
        var end = -1;
        var complete = false;
        long sequence = -1;
        try
        {
            while (received < bytes.Length)
            {
                if (await transport.ReadAsync(bytes.AsMemory(received, 1), token).ConfigureAwait(false) == 0)
                    throw new EndOfStreamException("posi.reply.incomplete");
                var value = bytes[received++];
                if (end >= 0)
                {
                    if (!IsLineEnd(value)) throw new InvalidDataException("posi.reply.trailer");
                    complete = true;
                    break;
                }
                if (value == Stx) start = received;
                if (value == Eot && start >= 0) end = received - 1;
            }
        }
        finally
        {
            if (received > 0) sequence = trace.Write(TraceDirection.Received, bytes.AsSpan(0, received), "posi.usb.frame");
        }

        if (!complete) throw new InvalidDataException("posi.reply.frame-limit");
        return (bytes.AsMemory(start, end - start), new(trace.TraceId, sequence, sequence));
    }

    private static IReadOnlyList<PosiMeasurement> Interpret(PosiInstrument instrument, ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 3 || !IsLineEnd(payload[0]) || !IsLineEnd(payload[^1]) || !Ascii.IsValid(payload))
            throw new InvalidDataException("posi.reply.framing");

        var lines = Encoding.ASCII.GetString(payload).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        var readings = new List<PosiMeasurement>(lines.Length);
        var labels = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var match = FieldPattern().Match(line);
            if (!match.Success) throw new InvalidDataException("posi.reply.field");
            var label = match.Groups[1].Value;
            if (!labels.Add(label)) throw new InvalidDataException("posi.reply.duplicate-field");
            var raw = match.Groups[2].Value;
            var unit = match.Groups[3].Success ? match.Groups[3].Value : null;
            var material = match.Groups[4].Success ? match.Groups[4].Value : null;
            if (!AcceptsMaterial(instrument, material))
                throw new InvalidDataException("posi.reply.substrate");
            if (!decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var value)) throw new InvalidDataException("posi.reply.number");
            readings.Add(new(Map(instrument, label, unit), label, value, raw, unit, material));
        }
        if (readings.Count == 0) throw new InvalidDataException("posi.reply.no-readings");
        return readings.AsReadOnly();
    }

    private static string Map(PosiInstrument instrument, string label, string? unit) => (instrument, label) switch
    {
        (PosiInstrument.Coating6000, "Thickness") when IsLength(unit) => "coating-thickness",
        (PosiInstrument.Coating6000, "N") when IsLength(unit) => "nonferrous-layer-thickness",
        (PosiInstrument.Coating6000, "Zn") when IsLength(unit) => "zinc-layer-thickness",
        (PosiInstrument.Ultrasonic200, "Thickness") when IsLength(unit) => "coating-thickness",
        (PosiInstrument.Ultrasonic200, "Layer_1") when IsLength(unit) => "layer-1-thickness",
        (PosiInstrument.Ultrasonic200, "Layer_2") when IsLength(unit) => "layer-2-thickness",
        (PosiInstrument.Ultrasonic200, "Layer_3") when IsLength(unit) => "layer-3-thickness",
        (PosiInstrument.SurfaceProfileSpg, "Roughness") when IsLength(unit) => "surface-profile",
        (PosiInstrument.WallThicknessUtg, "Thickness") when IsLength(unit) => "wall-thickness",
        (PosiInstrument.PowderCoatingPc, "Thickness") when IsLength(unit) => "predicted-cured-coating-thickness",
        (PosiInstrument.ReplicaTapeRtrH, "H") when IsLength(unit) => "replica-height",
        (PosiInstrument.ReplicaTapeRtrH, "HL") when IsLength(unit) => "linearized-replica-height",
        (PosiInstrument.ReplicaTapeRtrH, "H/HL" or "Roughness") when IsLength(unit) => "reported-replica-profile",
        (PosiInstrument.DewPointDpm, "Ta") when IsTemperature(unit) => "air-temperature",
        (PosiInstrument.DewPointDpm, "Ts") when IsTemperature(unit) => "surface-temperature",
        (PosiInstrument.DewPointDpm, "Td") when IsTemperature(unit) => "dew-point",
        (PosiInstrument.DewPointDpm, "Ts-Td") when IsTemperature(unit) => "surface-dew-point-difference",
        (PosiInstrument.DewPointDpm, "Tw") when IsTemperature(unit) => "wet-bulb-temperature",
        (PosiInstrument.DewPointDpm, "RH") when unit is null or "%" or "%RH" or "%rH" => "relative-humidity",
        (PosiInstrument.SolubleSaltsSst, "Conductivity1") when IsConductivity(unit) => "reference-conductivity",
        (PosiInstrument.SolubleSaltsSst, "Conductivity2") when IsConductivity(unit) => "sample-conductivity",
        (PosiInstrument.SolubleSaltsSst, "Temperature1") when IsTemperature(unit) => "reference-temperature",
        (PosiInstrument.SolubleSaltsSst, "Temperature2") when IsTemperature(unit) => "sample-temperature",
        (PosiInstrument.SolubleSaltsSst, "Duration") when unit is null or "s" => "duration",
        (PosiInstrument.SolubleSaltsSst, "Volume") when unit is "ml" => "sample-volume",
        (PosiInstrument.SolubleSaltsSst, "Surface Density") when unit is "mg/m2" or "ug/cm2" => "soluble-salt-surface-density",
        (PosiInstrument.ShoreHardnessShd, "HA") when unit == "Shore_A" => "shore-a",
        (PosiInstrument.ShoreHardnessShd, "HD") when unit == "Shore_D" => "shore-d",
        (PosiInstrument.ShoreHardnessShd, "t") when unit is null or "s" => "duration",
        (PosiInstrument.PullOffAtA, "Pressure") when unit is "psi" or "MPa" or "N/mm2" or "N/mm^2" => "pull-off-pressure",
        (PosiInstrument.PullOffAtA, "Pressure") when unit == "N" => "pull-off-force",
        (PosiInstrument.PullOffAtA, "Limit") when unit is "psi" or "MPa" or "N/mm2" or "N/mm^2" or "N" => "pull-limit",
        (PosiInstrument.PullOffAtA, "Duration" or "In Hold" or "Hold_Time") when unit is null or "s" => label switch
        {
            "Duration" => "duration",
            "In Hold" => "hold-elapsed",
            _ => "hold-time"
        },
        (PosiInstrument.PullOffAtA, "Status") when unit is null => "pull-status",
        (PosiInstrument.PullOffAtA, "Dolly_Size") when unit is null or "mm" => "dolly-size",
        (PosiInstrument.PullOffAtA, "Rate") when unit is "psi/s" or "MPa/s" or "N/mms" or "N/s" => "pull-rate",
        (PosiInstrument.PullOffAtA, "P/F") when unit is null => "pass-fail",
        _ => throw new InvalidDataException("posi.reply.field-or-unit-unsupported")
    };

    private static (OperationState State, string Code) ResultState(PosiInstrument instrument, IReadOnlyList<PosiMeasurement> readings)
    {
        if (instrument == PosiInstrument.ShoreHardnessShd && readings.Count(reading => reading.Code is "shore-a" or "shore-d") != 1)
            throw new InvalidDataException("posi.reply.shore-value");
        if (instrument == PosiInstrument.PowderCoatingPc)
        {
            var thickness = readings.Single().Value;
            if (thickness < 0m) throw new InvalidDataException("posi.reply.powder-thickness");
            if (thickness == 0m) return (OperationState.Failed, "posi.powder.below-range");
        }
        if (instrument != PosiInstrument.PullOffAtA) return (OperationState.Completed, "posi.reading.received");
        if (readings.Any(reading => reading.Code == "pass-fail" && reading.Value is not (0m or 1m)))
            throw new InvalidDataException("posi.reply.pass-fail");

        var status = readings.SingleOrDefault(reading => reading.Code == "pull-status")?.Value;
        return status switch
        {
            0m => (OperationState.Failed, "posi.pull.not-performed"),
            1m when readings.Any(reading => reading.Code is "pull-off-pressure" or "pull-off-force") => (OperationState.Completed, "posi.pull.completed"),
            2m => (OperationState.Cancelled, "posi.pull.cancelled"),
            _ => throw new InvalidDataException("posi.reply.pull-status")
        };
    }

    private static bool IsLength(string? unit) => unit is not null && LengthUnits.Contains(unit, StringComparer.Ordinal);
    private static bool IsTemperature(string? unit) => unit is "C" or "F";
    private static bool IsConductivity(string? unit) => unit is "uS/cm" or "mS/m";

    private static bool AcceptsMaterial(PosiInstrument instrument, string? material) => material is null || instrument switch
    {
        PosiInstrument.Coating6000 => material is "F" or "N",
        PosiInstrument.ReplicaTapeRtrH => material is "C" or "XC",
        _ => false
    };

    private static bool IsLineEnd(byte value) => value is (byte)'\r' or (byte)'\n';

    [GeneratedRegex(@"\A[ \t]*([A-Za-z][A-Za-z0-9_ /\-]*?)[ \t]+([+-]?[0-9]+(?:\.[0-9]+)?)(?:[ \t]+([!-~]+))?(?:[ \t]+([!-~]+))?[ \t]*\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex FieldPattern();
}
