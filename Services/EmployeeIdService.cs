using System.Net.Http.Headers;
using System.Text.Json;

namespace MyEmploylog.Services;

/// <summary>
/// Reads the signed-in user's employee number from their Microsoft (Entra) account
/// via Microsoft Graph, using the User.Read permission the app already has.
/// Which field is used is set by AppConfig.EmployeeIdField.
/// </summary>
public class EmployeeIdService(AuthService auth)
{
    const string MeUrl =
        "https://graph.microsoft.com/v1.0/me?$select=employeeId,onPremisesExtensionAttributes";

    readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(20) };

    /// <summary>The employee number, or null if it isn't set or can't be read.</summary>
    public async Task<string?> GetEmployeeIdAsync()
    {
        var field = AppConfig.EmployeeIdField;
        if (string.IsNullOrWhiteSpace(field))
            return null;

        try
        {
            var token = await auth.GetAccessTokenAsync("User.Read");

            using var request = new HttpRequestMessage(HttpMethod.Get, MeUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return null;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var me = doc.RootElement;

            // employeeId is a top-level field; extensionAttributeN sit inside onPremisesExtensionAttributes
            JsonElement value = default;
            var found = field.Equals("employeeId", StringComparison.OrdinalIgnoreCase)
                ? me.TryGetProperty("employeeId", out value)
                : me.TryGetProperty("onPremisesExtensionAttributes", out var ext)
                  && ext.ValueKind == JsonValueKind.Object
                  && ext.TryGetProperty(field, out value);

            var id = found && value.ValueKind == JsonValueKind.String ? value.GetString()?.Trim() : null;
            return string.IsNullOrEmpty(id) ? null : id;
        }
        catch (Exception ex)
        {
            // Not fatal: the page falls back to asking for the number
            System.Diagnostics.Debug.WriteLine($"Employee ID lookup failed: {ex.Message}");
            return null;
        }
    }
}
