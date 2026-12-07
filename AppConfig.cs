namespace MyEmploylog;

public static class AppConfig
{
    // From your Entra app registration (Overview page)
    public const string ClientId = "e2f3d77e-054b-40b7-a849-67a9b635d484";
    public const string TenantId = "c2f5d25b-7e3e-451b-bd40-6d78d7aa9ffc";

    // Must match ApplicationId in MyEmploylog.csproj (used for the iOS redirect URI)
    public const string BundleId = "mu.ceb.myemploylog";


    public const string LeaveServiceUrl = "https://ceblfweb.ceb.mu/lvutil/webservice1.asmx";

    public const string LeaveServiceScope = "";

    // Where the employee number (pernr) is kept in the user's Microsoft (Entra) account.
    // Check with Graph Explorer: GET https://graph.microsoft.com/v1.0/me?$select=employeeId,onPremisesExtensionAttributes
    //   "employeeId"                      -> the employeeId field
    //   "extensionAttribute1" ... "15"    -> one of onPremisesExtensionAttributes
    //   ""                                -> don't look it up; the user types it in
    public const string EmployeeIdField = "employeeId";
}
