namespace MyEmploylog;

public static class AppConfig
{
    // From your Entra app registration (Overview page)
    public const string ClientId = "";
    public const string TenantId = "";

    // Must match ApplicationId in MyEmploylog.csproj (used for the iOS redirect URI)
    public const string BundleId = "mu.ceb.myemploylog";

<<<<<<< HEAD
    // CEB PMS utility web service (REST)
    // public const string ApiBaseUrl = "https://ceblfweb.ceb.mu/pmsutil/";

    // Leave quota web service (ASMX, JSON). Full address of the .asmx page,
    // without "/getEmpLvsQta" or "?op=...". Keep it out of git like the IDs above.
    // Example: "https://server.ceb.mu/path/Service.asmx"
    public const string LeaveServiceUrl = "https://ceblfweb.ceb.mu/lvutil/webservice1.asmx";
=======
    // Leave quota web service (ASMX, JSON). Full address of the .asmx page,
    // without "/getEmpLvsQta" or "?op=...". Keep it out of git like the IDs above.
    // Example: "https://server.ceb.mu/path/Service.asmx"
    public const string LeaveServiceUrl = "";

    // Scope of the leave service in Entra, e.g. "api://<leave-service-client-id>/access_as_user".
    //   Empty  -> the app calls getEmpLvsQta and asks for the employee number (today).
    //   Filled -> the app calls getMyLvsQta with the user's Microsoft token; the server
    //             works out the employee number itself and the number box disappears.
    public const string LeaveServiceScope = "";
>>>>>>> 0cc6e3748b48c9d74c043d313ed05dadd031a62c
}
