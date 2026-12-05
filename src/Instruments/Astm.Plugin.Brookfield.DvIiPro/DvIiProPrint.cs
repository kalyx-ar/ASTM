using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Astm.Abstractions.Tracing;
using Astm.Operations;
using Astm.Protocol.Ascii;

namespace Astm.Plugin.Brookfield.DvIiPro;

public enum BrookfieldTorqueStatus { Normal, UnderRange, OverRange, NegativeTorque }

public sealed record BrookfieldReading(decimal Rpm, string TorqueRange, string SpindleCode, decimal? TorquePercent,
    decimal? Viscosity, string ViscosityUnit, decimal? ShearStress, string ShearStressUnit, decimal? ShearRatePerSecond,
    decimal? Temperature, string TemperatureUnit, string OriginalTime, BrookfieldTorqueStatus TorqueStatus);

public sealed record BrookfieldPrintResult(BrookfieldReading Reading, OperationReceipt Receipt, TraceRef Trace);

public static partial class DvIiProPrint
{
    public const string ProfileId = "brookfield.dv-ii-plus-pro.serial-print";
    public const string ProfileRevision = "1.0.0";
    public const string ReceiveReading = "metrology.viscosity.receive-reading";
    private const int MaxRecordBytes = 512;
    private const string Number = @"[+-]?[0-9]+(?:\.[0-9]+)?(?:[Ee][+-]?[0-9]+)?";
    private const string OptionalNumber = "(?:" + Number + "|EEEE|----)";

    public static OperationCatalog Catalog { get; } = new(
        [new(ReceiveReading, 1, OperationKind.Event, null, null, OperationCapabilities.Observe | OperationCapabilities.Decode,
            OperationCompletionScope.MessageExchange, ProfileId, ProfileRevision,
            ["AMETEK Brookfield DV-II+Pro M03-165-F0612, Fig. II-18, II-21 and Appendix H: https://www.brookfieldengineering.com/-/media/ametekbrookfield/manuals/obsolete%20manuals/dviipro%20m03165f0612.pdf?l="])
        { Initiator = OperationInitiator.Instrument }], []);

    /// <summary>Receives one unsolicited print line delimited by LF or CRLF. The host controls the physical port.</summary>
    public static async Task<BrookfieldPrintResult> ReceiveAsync(Guid receptionId, Stream transport, ITraceSink trace,
        TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        ValidateReception(receptionId);
        var response = await AsciiLineQuery.ReceiveAsync(transport, trace, timeout, MaxRecordBytes, cancellationToken).ConfigureAwait(false);
        return Interpret(receptionId, response.Line, response.Trace);
    }

    /// <summary>Accepts one complete print record already delimited by the host.</summary>
    public static BrookfieldPrintResult Decode(Guid receptionId, ReadOnlyMemory<byte> record, ITraceSink trace)
    {
        ValidateReception(receptionId);
        ArgumentNullException.ThrowIfNull(trace);
        if (record.IsEmpty || record.Length > MaxRecordBytes) throw new ArgumentOutOfRangeException(nameof(record));
        trace.EnsureReady();
        var sequence = trace.Write(TraceDirection.Received, record.Span, "brookfield.print.record");
        if (!System.Text.Ascii.IsValid(record.Span)) throw new InvalidDataException("brookfield.reply.encoding");
        var line = Encoding.ASCII.GetString(record.Span).TrimEnd('\r', '\n');
        return Interpret(receptionId, line, new(trace.TraceId, sequence, sequence));
    }

    private static BrookfieldPrintResult Interpret(Guid receptionId, string line, TraceRef trace)
    {
        var fields = PrintPattern().Match(line);
        if (!fields.Success) throw new InvalidDataException("brookfield.reply.format");
        var unit = fields.Groups["viscosityUnit"].Value;
        var stressUnit = fields.Groups["stressUnit"].Value;
        if ((unit == "cP") != (stressUnit == "D/CM2")) throw new InvalidDataException("brookfield.reply.unit-system");

        var torqueText = fields.Groups["torque"].Value;
        var torque = ReadAvailable(torqueText);
        var viscosity = ReadAvailable(fields.Groups["viscosity"].Value);
        var stress = ReadAvailable(fields.Groups["stress"].Value);
        var torqueStatus = torque switch
        {
            null when torqueText == "EEEE" => BrookfieldTorqueStatus.OverRange,
            null => throw new InvalidDataException("brookfield.reply.torque"),
            > 100m => BrookfieldTorqueStatus.OverRange,
            < 0m => BrookfieldTorqueStatus.NegativeTorque,
            < 10m => BrookfieldTorqueStatus.UnderRange,
            _ when fields.Groups["under"].Success => BrookfieldTorqueStatus.UnderRange,
            _ => BrookfieldTorqueStatus.Normal
        };
        if ((torqueStatus is BrookfieldTorqueStatus.OverRange or BrookfieldTorqueStatus.NegativeTorque) &&
            (viscosity.HasValue || stress.HasValue)) throw new InvalidDataException("brookfield.reply.torque-contradiction");

        var reading = new BrookfieldReading(ReadNumber(fields.Groups["rpm"].Value), fields.Groups["range"].Value,
            fields.Groups["spindle"].Value, torque, viscosity, unit, stress, stressUnit,
            ReadAvailable(fields.Groups["rate"].Value), ReadAvailable(fields.Groups["temperature"].Value),
            fields.Groups["temperatureUnit"].Value, fields.Groups["time"].Value, torqueStatus);
        var state = viscosity.HasValue ? OperationState.Completed : OperationState.Failed;
        var code = torqueStatus switch
        {
            BrookfieldTorqueStatus.OverRange => "brookfield.torque.over-range",
            BrookfieldTorqueStatus.NegativeTorque => "brookfield.torque.negative",
            BrookfieldTorqueStatus.UnderRange => "brookfield.torque.under-range",
            _ when !viscosity.HasValue => "brookfield.viscosity.unavailable",
            _ => "brookfield.reading.received"
        };
        return new(reading, new(receptionId, ReceiveReading, state, OperationCompletionScope.MessageExchange,
            OperationEvidence.DeviceReported, false, trace.LastSequence, code), trace);
    }

    private static decimal? ReadAvailable(string value) => value is "EEEE" or "----" ? null : ReadNumber(value);
    private static decimal ReadNumber(string value) => decimal.TryParse(value, NumberStyles.AllowLeadingSign |
        NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var number)
        ? number : throw new InvalidDataException("brookfield.reply.number");

    private static void ValidateReception(Guid receptionId)
    {
        if (receptionId == Guid.Empty) throw new ArgumentException("brookfield.reception.invalid", nameof(receptionId));
    }

    [GeneratedRegex(@"\A[ \t]*(?<under>\?)?[ \t]*RPM=[ \t]*(?<rpm>" + Number + @")[ \t]+M=[ \t]*(?<range>[A-Z0-9]+)" +
        @"[ \t]+S=[ \t]*(?<spindle>[0-9]{1,2})[ \t]+%=[ \t]*(?<torque>" + OptionalNumber + @")" +
        @"[ \t]+(?<viscosityUnit>cP|mPas)=[ \t]*(?<viscosity>" + OptionalNumber + @")" +
        @"[ \t]+(?<stressUnit>D/CM2|N/M2)=[ \t]*(?<stress>" + OptionalNumber + @")[ \t]+1/SEC=[ \t]*(?<rate>" + OptionalNumber + @")" +
        @"[ \t]+T=[ \t]*(?<temperature>" + OptionalNumber + @")[ \t]*(?<temperatureUnit>[CF])[ \t]+Z[ \t]*=?(?<time>[0-9]+[:=][0-9]{2})[ \t]*\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex PrintPattern();
}
