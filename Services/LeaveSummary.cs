using System.Globalization;

namespace MyEmploylog.Services;

/// <summary>One leave type with its totals (all rows of that type added together).</summary>
public class LeaveCategory
{
    public required string Type { get; init; }
    public double? Entitled { get; init; }
    public double? Used { get; init; }
    public double? Balance { get; init; }

    /// <summary>Colour of the card; set by the view from AppTheme (LeaveAccent1..6).</summary>
    public Color Accent { get; set; } = Colors.SteelBlue;

    public string BalanceText => LeaveSummary.Format(Balance);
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
    public required IReadOnlyList<LeaveCategory> Categories { get; init; }
    public required IReadOnlyList<LeaveRecord> UnmappedRecords { get; init; }

    public string Initials =>
        string.Concat(EmployeeName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2).Select(w => char.ToUpperInvariant(w[0]))) is { Length: > 0 } i ? i : "?";

    public string SubtitleText => string.Join("  ·  ",
        new[] { Email, EmployeeId is null ? null : $"Emp. No. {EmployeeId}" }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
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

    /// <summary>Groups the service rows by leave type using the names in LeaveFields.</summary>
    public static LeaveSummary Build(IReadOnlyList<LeaveRecord> records, UserInfo? user, string? employeeId)
    {
        var name = records.Select(r => Find(r, LeaveFields.EmployeeName))
                       .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim()
                   ?? user?.Name ?? "";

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
                return new LeaveCategory { Type = g.Key, Entitled = entitled, Used = used, Balance = balance };
            })
            .OrderByDescending(c => c.Balance ?? 0)
            .ToList();

        return new LeaveSummary
        {
            EmployeeName = name,
            Email = user?.Email,
            EmployeeId = string.IsNullOrWhiteSpace(employeeId) ? null : employeeId,
            Categories = categories,
            UnmappedRecords = unmapped,
        };
    }

    static string Normalize(string key) =>
        new string(key.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    static string? Find(LeaveRecord row, string[] names)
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
