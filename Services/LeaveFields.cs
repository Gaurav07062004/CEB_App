namespace MyEmploylog.Services;

/// <summary>
/// Which fields of the getEmpLvsQta reply mean what.
/// The service returns rows like:
///   PersNo, Name, Position, Quota, StartDate, EndDate, Entitlement, Used, TotRemaining
/// Edit these lists if the names change (not case-sensitive; "_" and spaces ignored).
/// The first name found in a row is used.
/// </summary>
public static class LeaveFields
{
    /// <summary>Employee's name (shown once at the top).</summary>
    public static readonly string[] EmployeeName = ["name", "ename", "empname", "employeename", "fullname"];

    /// <summary>Employee / personnel number (shown at the top).</summary>
    public static readonly string[] PersonnelNumber = ["persno", "pernr", "empid", "employeeid"];

    /// <summary>Job position (shown at the top).</summary>
    public static readonly string[] Position = ["position", "plans", "jobtitle", "designation"];

    /// <summary>Leave type (rows with the same type are added together).</summary>
    public static readonly string[] LeaveType = ["quota", "quotatext", "ktext", "leavetype", "type"];

    /// <summary>Validity period of the quota.</summary>
    public static readonly string[] StartDate = ["startdate", "begda", "validfrom"];
    public static readonly string[] EndDate = ["enddate", "endda", "validto"];

    /// <summary>Days entitled.</summary>
    public static readonly string[] Entitled = ["entitlement", "entitled", "anzhl"];

    /// <summary>Days used.</summary>
    public static readonly string[] Used = ["used", "taken", "kverb"];

    /// <summary>Days remaining. If missing, the app uses Entitlement minus Used.</summary>
    public static readonly string[] Balance = ["totremaining", "remaining", "balance"];

    /// <summary>Unit shown after the numbers.</summary>
    public static string Unit = "days";
}
