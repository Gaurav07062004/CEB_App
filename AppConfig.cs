namespace MyEmploylog;

public static class AppConfig
{
    // From your Entra app registration (Overview page)
    public const string ClientId = "";
    public const string TenantId = "";

    // Must match ApplicationId in MyEmploylog.csproj (used for the iOS redirect URI)
    public const string BundleId = "mu.ceb.myemploylog";

    // CEB PMS utility web service (REST)
    // public const string ApiBaseUrl = "https://ceblfweb.ceb.mu/pmsutil/";

    // Leave quota web service (ASMX, JSON). Full address of the .asmx page,
    // without "/getEmpLvsQta" or "?op=...". Keep it out of git like the IDs above.
    // Example: "https://server.ceb.mu/path/Service.asmx"
    public const string LeaveServiceUrl = "https://ceblfweb.ceb.mu/lvutil/webservice1.asmx";
}
