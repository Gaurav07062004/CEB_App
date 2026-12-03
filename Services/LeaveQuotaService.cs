using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MyEmploylog.Services;

/// <summary>One "Field: value" pair of a leave quota row.</summary>
public record LeaveField(string Name, string Value);

/// <summary>One row returned by getEmpLvsQta.</summary>
public record LeaveRecord(IReadOnlyList<LeaveField> Fields);

/// <summary>A problem calling the leave service, with a message fit to show the user.</summary>
public class LeaveServiceException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Calls the ASMX web service method getEmpLvsQta the same way the web page does:
///   POST {LeaveServiceUrl}/getEmpLvsQta
///   Content-Type: application/json
///   { "empid": "&lt;employee number&gt;" }
/// and reads the reply { "d": [ {...}, {...} ] }.
/// </summary>
public class LeaveQuotaService
{
    const string Operation = "getEmpLvsQta";

    readonly HttpClient _http;

    public LeaveQuotaService()
    {
        var handler = new HttpClientHandler
        {
#if WINDOWS
            // If the server also uses Windows authentication, send the PC's logged-in account
            UseDefaultCredentials = true,
#endif
        };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
    }

    public async Task<IReadOnlyList<LeaveRecord>> GetLeaveQuotaAsync(string employeeId)
    {
        if (string.IsNullOrWhiteSpace(AppConfig.LeaveServiceUrl))
            throw new LeaveServiceException("The leave service address is not set (AppConfig.LeaveServiceUrl).");

        var url = $"{AppConfig.LeaveServiceUrl.TrimEnd('/')}/{Operation}";

        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsJsonAsync(url, new { empid = employeeId });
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
                return [new LeaveRecord([new LeaveField("Result", text)])];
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
                .Select(p => new LeaveField(Pretty(p.Name), ValueText(p.Value)))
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
