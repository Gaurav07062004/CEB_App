using System.Globalization;
using System.Xml;

namespace MyEmploylog.Services;

/// <summary>One leave taken (one item from getLeavesBySubty).</summary>
public class LeaveTaken
{
    public DateTime? Start { get; init; }
    public DateTime? End { get; init; }
    public string? StartTime { get; init; }      // "09:00", or null for a full day
    public string? EndTime { get; init; }
    public DateTime? RecordedOn { get; init; }

    /// <summary>Calendar days from start to end, both included.</summary>
    public int? Days => Start is null ? null : (int)((End ?? Start.Value) - Start.Value).TotalDays + 1;

    public bool IsPartDay => StartTime is not null && EndTime is not null;

    public string DateText
    {
        get
        {
            if (Start is null) return "Date unknown";
            var s = Start.Value;
            var e = End ?? s;
            if (e.Date == s.Date) return s.ToString("ddd d MMM yyyy", CultureInfo.CurrentCulture);
            if (s.Year == e.Year && s.Month == e.Month)
                return $"{s:ddd d} – {e.ToString("ddd d MMM yyyy", CultureInfo.CurrentCulture)}";
            return $"{s.ToString("ddd d MMM", CultureInfo.CurrentCulture)} – {e.ToString("ddd d MMM yyyy", CultureInfo.CurrentCulture)}";
        }
    }

    public string DurationText =>
        IsPartDay ? $"{StartTime} – {EndTime}"
        : Days == 1 ? $"1 {LeaveFields.Unit.TrimEnd('s')}"
        : $"{Days} {LeaveFields.Unit}";

    public bool HasRecorded => RecordedOn is not null;
    public string RecordedText => $"Recorded {LeaveSummary.FormatDate(RecordedOn)}";
}

public static class LeaveDetails
{
    /// <summary>SUBTY for a quota card name, from LeaveFields.QuotaToSubty; null if none.</summary>
    public static string? SubtyFor(string quotaName)
    {
        foreach (var (contains, subty) in LeaveFields.QuotaToSubty)
            if (quotaName.Contains(contains, StringComparison.OrdinalIgnoreCase))
                return string.IsNullOrWhiteSpace(subty) ? null : subty;
        return null;
    }

    /// <summary>Turns getLeavesBySubty rows into leaves, most recent first.</summary>
    public static IReadOnlyList<LeaveTaken> Build(IReadOnlyList<LeaveRecord> rows) =>
        rows.Select(row => new LeaveTaken
            {
                Start = LeaveSummary.ParseDate(LeaveSummary.Find(row, LeaveFields.LeaveStart)),
                End = LeaveSummary.ParseDate(LeaveSummary.Find(row, LeaveFields.LeaveEnd)),
                StartTime = ParseTime(LeaveSummary.Find(row, LeaveFields.LeaveStartTime)),
                EndTime = ParseTime(LeaveSummary.Find(row, LeaveFields.LeaveEndTime)),
                RecordedOn = LeaveSummary.ParseDate(LeaveSummary.Find(row, LeaveFields.LeaveRecordedOn)),
            })
            .OrderByDescending(l => l.Start ?? DateTime.MinValue)
            .ToList();

    /// <summary>Total full days in a list (part-days not counted).</summary>
    public static int TotalDays(IEnumerable<LeaveTaken> leaves) =>
        leaves.Where(l => !l.IsPartDay).Sum(l => l.Days ?? 0);

    // "09:00:00", "090000", "PT9H" -> "09:00"; "00:00" / empty -> null (full day)
    static string? ParseTime(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        TimeSpan t;
        if (text.StartsWith("PT", StringComparison.OrdinalIgnoreCase))
        {
            try { t = XmlConvert.ToTimeSpan(text); } catch (FormatException) { return null; }
        }
        else if (text.Length == 6 && text.All(char.IsDigit))
            t = new TimeSpan(int.Parse(text[..2]), int.Parse(text[2..4]), 0);
        else if (!TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out t))
            return null;

        return t == TimeSpan.Zero ? null : $"{(int)t.TotalHours:00}:{t.Minutes:00}";
    }
}
