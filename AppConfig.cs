namespace MyEmploylog;

public static class AppConfig
{
    // From your Entra app registration (Overview page)
    public const string ClientId = "";
    public const string TenantId = "";

    // Must match ApplicationId in MyEmploylog.csproj (used for the iOS redirect URI)
    public const string BundleId = "mu.ceb.myemploylog";

    // Leave quota web service (ASMX, JSON). Full address of the .asmx page,
    // without "/getEmpLvsQta" or "?op=...". Keep it out of git like the IDs above.
    // Example: "https://server.ceb.mu/path/Service.asmx"
    public const string LeaveServiceUrl = "";

    // Scope of the leave service in Entra, e.g. "api://<leave-service-client-id>/access_as_user".
    //   Empty  -> the app calls getEmpLvsQta and asks for the employee number (today).
    //   Filled -> the app calls getMyLvsQta with the user's Microsoft token; the server
    //             works out the employee number itself and the number box disappears.
    public const string LeaveServiceScope = "";

    // Where the employee number (pernr) is kept in the user's Microsoft (Entra) account.
    // Check with Graph Explorer: GET https://graph.microsoft.com/v1.0/me?$select=employeeId,onPremisesExtensionAttributes
    //   "employeeId"                      -> the employeeId field
    //   "extensionAttribute1" ... "15"    -> one of onPremisesExtensionAttributes
    //   ""                                -> don't look it up
    public const string EmployeeIdField = "employeeId";

    // Google Maps frame at the bottom of the leave page (Views/MapFrameView)
    //   MapsApiKey: your Google Maps key (Maps Embed API). Keep it out of git like the IDs above.
    //               Empty -> a basic Google Maps embed that needs no key.
    public const string MapsApiKey = "";
    public const string MapLocation = "Central Electricity Board, Curepipe, Mauritius";
    public const int MapZoom = 15;                 // 1 (world) ... 21 (building)
}
