namespace MyEmploylog.Services;

/// <summary>
/// Which fields of the getEmpLvsQta reply mean what.
/// Edit these lists to match the real field names (not case-sensitive; "_" and spaces ignored).
/// The first name found in a row is used.
/// </summary>
public static class LeaveFields
{
    /// <summary>Employee's name (shown once at the top).</summary>
    public static readonly string[] EmployeeName =
        ["ename", "empname", "employeename", "fullname", "name", "sname"];

    /// <summary>Leave type / category (rows with the same type are added together).</summary>
    public static readonly string[] LeaveType =
        ["ktext", "quotatext", "qtatext", "quotatypetext", "leavetype", "lvtype", "leavedesc",
         "leavedescription", "description", "type", "quotatype", "ktart"];

    /// <summary>Days entitled / quota.</summary>
    public static readonly string[] Entitled =
        ["anzhl", "entitlement", "entitled", "quota", "qtanum", "total", "number"];

    /// <summary>Days used / deducted.</summary>
    public static readonly string[] Used =
        ["kverb", "used", "taken", "deduction", "deducted", "consumed"];

    /// <summary>Days remaining. If missing, the app uses Entitled minus Used.</summary>
    public static readonly string[] Balance =
        ["balance", "remaining", "rest", "available", "remain", "bal"];

    /// <summary>Unit shown after the numbers.</summary>
    public static string Unit = "days";
}
