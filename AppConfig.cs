namespace MyEmploylog;

public static class AppConfig
{
    // From your Entra app registration (Overview page)
    public const string ClientId = "e2f3d77e-054b-40b7-a849-67a9b635d484";
    public const string TenantId = "c2f5d25b-7e3e-451b-bd40-6d78d7aa9ffc";

    public const string BundleId = "mu.ceb.myemploylog";
    public const string LeaveServiceUrl = "https://ceblfweb.ceb.mu/lvutil/webservice1.asmx";
    public const string LeaveServiceScope = "";
    public const string EmployeeIdField = "employeeId";
    public const string MapsApiKey = "";
    public const string MapLocation = "Central Electricity Board, Curepipe, Mauritius";
    public const int MapZoom = 15;        
}
