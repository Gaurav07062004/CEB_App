using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Identity.Client;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MyEmploylog.Services;

/// <summary>One "Field: value" pair of a leave quota row.</summary>
/// <summary>One field of a leave row: display name, value, and the raw key from the service.</summary>
public record LeaveField(string Name, string Value, string Key);

/// <summary>One row returned by getEmpLvsQta.</summary>
public record LeaveRecord(IReadOnlyList<LeaveField> Fields);

/// <summary>A problem calling the leave service, with a message fit to show the user.</summary>
public class LeaveServiceException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Calls the ASMX leave web service (JSON), and reads the reply { "d": [ {...}, {...} ] }.
///
/// Two modes, chosen by AppConfig.LeaveServiceScope:
///  - empty:  POST {LeaveServiceUrl}/getEmpLvsQta  { "empid": "..." }   (employee number typed in)
///  - filled: POST {LeaveServiceUrl}/getMyLvsQta   { }  + Authorization: Bearer &lt;token&gt;
///            (the server finds the signed-in user's employee number itself)
/// </summary>
public class LeaveQuotaService
{
    const string ByEmployeeIdOperation = "getEmpLvsQta";
    const string ForSignedInUserOperation = "getMyLvsQta";
    const string LeavesBySubtyOperation = "getLeavesBySubty";

    readonly HttpClient _http;
    readonly AuthService _auth;

    /// <summary>True when the server identifies the user from their Microsoft sign-in.</summary>
    public static bool UsesSignedInUser => !string.IsNullOrWhiteSpace(AppConfig.LeaveServiceScope);

    public LeaveQuotaService(AuthService auth)
    {
        _auth = auth;
        var handler = new HttpClientHandler
        {
#if WINDOWS
            // If the server also uses Windows authentication, send the PC's logged-in account
            UseDefaultCredentials = true,
#endif
        };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
    }

    /// <summary>Leave quota of the signed-in user (server works out the employee number).</summary>
    public async Task<IReadOnlyList<LeaveRecord>> GetMyLeaveQuotaAsync()
    {
        string token;
        try
        {
            token = await _auth.GetAccessTokenAsync(AppConfig.LeaveServiceScope);
        }
        catch (MsalException ex)
        {
            throw new LeaveServiceException($"Could not get permission for the leave service: {ex.Message}", ex);
        }
        return await PostAsync(ForSignedInUserOperation, new { }, token);
    }

    /// <summary>Leave quota for a typed-in employee number.</summary>
    public Task<IReadOnlyList<LeaveRecord>> GetLeaveQuotaAsync(string employeeId) =>
        PostAsync(ByEmployeeIdOperation, new { empid = employeeId }, token: null);

    /// <summary>Leaves taken by an employee for one absence type (SUBTY).</summary>
    public Task<IReadOnlyList<LeaveRecord>> GetLeavesBySubtyAsync(string employeeId, string subty) =>
        PostAsync(LeavesBySubtyOperation, new Dictionary<string, string>
        {
            [LeaveFields.DetailsEmployeeIdParam] = employeeId,
            [LeaveFields.DetailsSubtyParam] = subty,
        }, token: null);

    async Task<IReadOnlyList<LeaveRecord>> PostAsync(string operation, object payload, string? token)
    {
        if (string.IsNullOrWhiteSpace(AppConfig.LeaveServiceUrl))
            throw new LeaveServiceException("The leave service address is not set (AppConfig.LeaveServiceUrl).");

        var url = $"{AppConfig.LeaveServiceUrl.TrimEnd('/')}/{operation}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(payload),
        };
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request);
        }
        catch (TaskCanceledException ex)
        {
            throw new LeaveServiceException("The leave service did not answer in time. Are you on the CEB network?", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new LeaveServiceException($"Could not reach the leave service: {ex.Message}", ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new LeaveServiceException(
                    "The leave service refused access (" + (int)response.StatusCode + "). " +
                    "It may only accept CEB Windows accounts.");

            // ASMX answers "Unknown web method" when the method doesn't exist yet
            if (response.StatusCode == HttpStatusCode.NotFound
                || body.Contains("Unknown web method", StringComparison.OrdinalIgnoreCase))
                throw new LeaveServiceException(
                    $"The leave service has no '{operation}' method yet. Ask the service owners to add it, " +
                    "or clear AppConfig.LeaveServiceScope to use the employee number instead.");

            // ASMX answers this when a parameter name doesn't match
            if (body.Contains("missing value for parameter", StringComparison.OrdinalIgnoreCase))
                throw new LeaveServiceException(
                    $"'{operation}' expects different parameter names. Check them on its ?op= page " +
                    "and set them in Services/LeaveFields.cs.");

            if (!response.IsSuccessStatusCode)
                throw new LeaveServiceException($"The leave service returned an error ({(int)response.StatusCode}).");

            try
            {
                return Parse(body);
            }
            catch (JsonException ex)
            {
                throw new LeaveServiceException("The leave service sent a reply the app could not read.", ex);
            }
        }
    }

    /// <summary>
    /// Reads { "d": [...] }. Works whatever fields each row has; every field is shown.
    /// Once you know the real field names, you can replace this with a typed record.
    /// </summary>
    static IReadOnlyList<LeaveRecord> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var d = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("d", out var inner) ? inner : root;

        // Some ASMX services return d as a JSON string: unwrap it
        if (d.ValueKind == JsonValueKind.String)
        {
            var text = d.GetString() ?? "";
            if (!text.TrimStart().StartsWith('[') && !text.TrimStart().StartsWith('{'))
                return [new LeaveRecord([new LeaveField("Result", text, "Result")])];
            using var innerDoc = JsonDocument.Parse(text);
            return ToRecords(innerDoc.RootElement);
        }
        return ToRecords(d);
    }

    static IReadOnlyList<LeaveRecord> ToRecords(JsonElement d)
    {
        List<JsonElement> rows = d.ValueKind == JsonValueKind.Array ? d.EnumerateArray().ToList() : [d];
        return rows
            .Where(row => row.ValueKind == JsonValueKind.Object)
            .Select(row => new LeaveRecord(row.EnumerateObject()
                .Where(p => p.Name != "__type")              // ASMX adds the .NET type name
                .Select(p => new LeaveField(Pretty(p.Name), ValueText(p.Value), p.Name))
                .ToList()))
            .ToList();
    }

    static string ValueText(JsonElement v) => v.ValueKind switch
    {
        JsonValueKind.Null => "",
        JsonValueKind.String => v.GetString() ?? "",
        _ => v.ToString(),
    };

    // "LeaveType" / "leave_type" -> "Leave Type"
    static string Pretty(string name)
    {
        var spaced = Regex.Replace(name.Replace('_', ' '), "(?<=[a-z0-9])(?=[A-Z])", " ");
        return spaced.Length > 0 ? char.ToUpper(spaced[0]) + spaced[1..] : spaced;
    }
}
