using System.Text.Json;

namespace MyEmploylog.Services;

/// <summary>A place pinned on the map.</summary>
public record MapPin(string Id, string Name, double Latitude, double Longitude);

/// <summary>Keeps the user's pins on this device (app preferences), so they're there next time.</summary>
public static class MapPinStore
{
    const string Key = "MapPins";

    public static List<MapPin> Load()
    {
        try { return JsonSerializer.Deserialize<List<MapPin>>(Preferences.Get(Key, "[]")) ?? []; }
        catch (JsonException) { return []; }
    }

    public static void Save(IEnumerable<MapPin> pins) =>
        Preferences.Set(Key, JsonSerializer.Serialize(pins.ToList()));
}
