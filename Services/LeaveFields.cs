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

    // ================= Leave details (getLeavesBySubty) =================

    /// <summary>
    /// Which SUBTY (absence type) belongs to each quota card.
    /// Rules are checked in order; the first whose text appears in the quota name wins
    /// (not case-sensitive). An empty SUBTY means "no details for this quota".
    /// Known SUBTYs: CASU, VACA, SICK, CASV, PATR.
    /// </summary>
    public static readonly (string QuotaContains, string Subty)[] QuotaToSubty =
    [
        ("banked", ""),          // Banked Sick / Banked Vacation: no absence type linked yet
        ("casual", "CASU"),      // Casual leave quota
        ("vacation", "VACA"),    // Vacation leave quota
        ("sick", "SICK"),        // Sick leave quota
        ("paternity", "PATR"),   // guess: PATR = paternity leave; change if wrong
        // ("...", "CASV"),      // CASV: add the quota name it belongs to once known
    ];

    /// <summary>Parameter names getLeavesBySubty expects (see the "?op=getLeavesBySubty" page).</summary>
    public static string DetailsEmployeeIdParam = "empid";
    public static string DetailsSubtyParam = "subty";

    /// <summary>Fields of each item returned by getLeavesBySubty.</summary>
    public static readonly string[] LeaveStart = ["begda"];
    public static readonly string[] LeaveEnd = ["endda"];
    public static readonly string[] LeaveStartTime = ["beguz1", "beguz"];
    public static readonly string[] LeaveEndTime = ["enduz1", "enduz"];
    public static readonly string[] LeaveRecordedOn = ["aedtm"];
}
