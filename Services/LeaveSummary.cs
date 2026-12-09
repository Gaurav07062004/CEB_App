using System.Globalization;

namespace MyEmploylog.Services;

/// <summary>One leave type with its totals (all rows of that type added together).</summary>
public class LeaveCategory
{
    public required string Type { get; init; }
    public double? Entitled { get; init; }
    public double? Used { get; init; }
    public double? Balance { get; init; }
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }

    /// <summary>Absence type used to fetch the dates taken (see LeaveFields.QuotaToSubty).</summary>
    public string? Subty { get; init; }
    public bool HasDetails => !string.IsNullOrEmpty(Subty);

    /// <summary>Colour of the card; set by the view from AppTheme (LeaveAccent1..6).</summary>
    public Color Accent { get; set; } = Colors.SteelBlue;

    public string BalanceText => LeaveSummary.Format(Balance);

    public bool HasValidity => StartDate is not null || EndDate is not null;
    public string ValidityText =>
        $"Valid {LeaveSummary.FormatDate(StartDate)} – {LeaveSummary.FormatDate(EndDate)}";
    public bool HasProgress => Entitled > 0 && Used is not null;
    public double UsedFraction => HasProgress ? Math.Clamp(Used!.Value / Entitled!.Value, 0, 1) : 0;

    public string DetailText
    {
        get
        {
            var unit = LeaveFields.Unit;
            if (Used is not null && Entitled is not null)
                return $"Used {LeaveSummary.Format(Used)} of {LeaveSummary.Format(Entitled)} {unit}";
            if (Entitled is not null) return $"Entitled {LeaveSummary.Format(Entitled)} {unit}";
            if (Used is not null) return $"Used {LeaveSummary.Format(Used)} {unit}";
            return "";
        }
    }
}

/// <summary>Everything the leave view shows: the person once, then one total per leave type.</summary>
public class LeaveSummary
{
    public required string EmployeeName { get; init; }
    public string? Email { get; init; }
    public string? EmployeeId { get; init; }
    public string? Position { get; init; }
    public bool HasPosition => !string.IsNullOrWhiteSpace(Position);
    public required IReadOnlyList<LeaveCategory> Categories { get; init; }
    public required IReadOnlyList<LeaveRecord> UnmappedRecords { get; init; }

    public string Initials =>
        string.Concat(EmployeeName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2).Select(w => char.ToUpperInvariant(w[0]))) is { Length: > 0 } i ? i : "?";

    public string SubtitleText => Email ?? "";
    public bool HasSubtitle => SubtitleText.Length > 0;

    public bool HasCategories => Categories.Count > 0;
    public bool HasUnmapped => UnmappedRecords.Count > 0;

    public string TotalBalanceText => Format(SumOf(c => c.Balance));
    public string TotalEntitledText => Format(SumOf(c => c.Entitled));
    public string TotalUsedText => Format(SumOf(c => c.Used));
    public string UnitText => LeaveFields.Unit;

    double? SumOf(Func<LeaveCategory, double?> pick)
    {
        var values = Categories.Select(pick).Where(v => v is not null).ToList();
        return values.Count == 0 ? null : values.Sum();
    }

    public static string Format(double? value) =>
        value is null ? "–" : value.Value.ToString("0.##", CultureInfo.CurrentCulture);

    public static string FormatDate(DateTime? value) =>
        value is null ? "?" : value.Value.ToString("d MMM yyyy", CultureInfo.CurrentCulture);

    /// <summary>Groups the service rows by leave type using the names in LeaveFields.</summary>
    public static LeaveSummary Build(IReadOnlyList<LeaveRecord> records, UserInfo? user, string? employeeId)
    {
        string? First(string[] names) => records.Select(r => Find(r, names))
            .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

        var name = First(LeaveFields.EmployeeName) ?? user?.Name ?? "";
        var persNo = First(LeaveFields.PersonnelNumber) ?? employeeId;

        var typed = new List<(string Type, LeaveRecord Row)>();
        var unmapped = new List<LeaveRecord>();
        foreach (var row in records)
        {
            var type = Find(row, LeaveFields.LeaveType);
            if (string.IsNullOrWhiteSpace(type)) unmapped.Add(row);
            else typed.Add((type.Trim(), row));
        }

        var categories = typed
            .GroupBy(x => x.Type, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var rows = g.Select(x => x.Row).ToList();
                var entitled = Sum(rows, LeaveFields.Entitled);
                var used = Sum(rows, LeaveFields.Used);
                var balance = Sum(rows, LeaveFields.Balance)
                              ?? (entitled is not null ? entitled - (used ?? 0) : null);
                var starts = rows.Select(r => ParseDate(Find(r, LeaveFields.StartDate))).OfType<DateTime>().ToList();
                var ends = rows.Select(r => ParseDate(Find(r, LeaveFields.EndDate))).OfType<DateTime>().ToList();
                return new LeaveCategory
                {
                    Type = g.Key, Entitled = entitled, Used = used, Balance = balance,
                    Subty = LeaveDetails.SubtyFor(g.Key),
                    StartDate = starts.Count > 0 ? starts.Min() : null,
                    EndDate = ends.Count > 0 ? ends.Max() : null,
                };
            })
            .OrderByDescending(c => c.Balance ?? 0)
            .ToList();

        return new LeaveSummary
        {
            EmployeeName = name,
            Email = user?.Email,
            EmployeeId = string.IsNullOrWhiteSpace(persNo) ? null : persNo,
            Position = First(LeaveFields.Position),
            Categories = categories,
            UnmappedRecords = unmapped,
        };
    }

    static string Normalize(string key) =>
        new string(key.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    internal static string? Find(LeaveRecord row, string[] names)
    {
        foreach (var name in names)
        {
            var field = row.Fields.FirstOrDefault(f => Normalize(f.Key) == name);
            if (field is not null && !string.IsNullOrWhiteSpace(field.Value))
                return field.Value;
        }
        return null;
    }

    static double? Sum(IEnumerable<LeaveRecord> rows, string[] names)
    {
        double? total = null;
        foreach (var row in rows)
            if (ParseNumber(Find(row, names)) is double v)
                total = (total ?? 0) + v;
        return total;
    }

    // Handles "2026-01-01", "01/01/2026", "20260101" and ASMX's "/Date(1735689600000)/"
    internal static DateTime? ParseDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();

        if (text.StartsWith("/Date(") && text.EndsWith(")/"))
        {
            var inner = text[6..^2];
            var cut = inner.IndexOfAny(['+', '-'], 1);
            if (long.TryParse(cut > 0 ? inner[..cut] : inner, out var ms))
                return DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime.Date;
        }
        if (text.Length == 8 && DateTime.TryParseExact(text, "yyyyMMdd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var sap))
            return sap;
        if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var d)) return d.Date;
        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d.Date;
        return null;
    }

    static double? ParseNumber(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return v;
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out v)) return v;
        if (double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
        return null;
    }
}
