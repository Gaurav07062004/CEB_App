using System.Globalization;
using System.Text.Json;

namespace MyEmploylog.Services;

public record PlaceResult(string Name, double Latitude, double Longitude);

/// <summary>
/// Finds a place by name or address using OpenStreetMap's free Nominatim service (no key).
/// Its usage policy asks for an app name in the User-Agent and no more than about one search a second.
/// </summary>
public static class PlaceSearch
{
    static readonly HttpClient Http = CreateClient();

    static HttpClient CreateClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("MyEmploylog/1.0");
        return http;
    }

    /// <summary>Best match for the text, or null if nothing was found.</summary>
    public static async Task<PlaceResult?> FindAsync(string query)
    {
        var url = "https://nominatim.openstreetmap.org/search?format=jsonv2&limit=1&q=" + Uri.EscapeDataString(query);
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
        if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
            return null;

        var hit = doc.RootElement[0];
        return new PlaceResult(
            hit.TryGetProperty("display_name", out var n) ? n.GetString() ?? query : query,
            double.Parse(hit.GetProperty("lat").GetString()!, CultureInfo.InvariantCulture),
            double.Parse(hit.GetProperty("lon").GetString()!, CultureInfo.InvariantCulture));
    }
}
