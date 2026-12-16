using System.Globalization;
using System.Text.Json;
using System.Web;
using MyEmploylog.Services;

namespace MyEmploylog.Views;

/// <summary>
/// Interactive map (Leaflet + OpenStreetMap, free, no key):
///  - starts on AppConfig.MapLocation (marked with a "home" pin)
///  - tap the map to drop a named pin; tap a pin to remove it
///  - search a place by name/address and pin it
///  - "Show my location": blue dot that follows the user live
/// Pins are saved on the device (MapPinStore).
///
/// The page talks to the app through links like "myemploylog://addpin?lat=..&lng=..",
/// which the app catches in OnMapNavigating; the app talks to the page with JavaScript.
/// </summary>
public partial class MapFrameView : ContentView
{
    // ---- Map tiles ----
    // OpenStreetMap's tile servers require apps to identify themselves (User-Agent naming the app),
    // otherwise tiles show "Access blocked ... tile usage policy". AppUserAgent does that.
    // To use another provider later, change TileUrl / TileAttribution only, e.g. CARTO (free key):
    //   "https://basemaps.cartocdn.com/rastertiles/voyager/{z}/{x}/{y}.png?key=YOUR_KEY"
    const string TileUrl = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
    const string TileAttribution = "&copy; <a href=\"https://www.openstreetmap.org/copyright\">OpenStreetMap</a> contributors";
    const string AppUserAgent = "MyEmploylog/1.0 (mu.ceb.myemploylog; CEB staff app)";

    // ---- Settings ----
    const string Scheme = "myemploylog://";
    const int PinZoom = 16;                            // zoom when showing a pin / search result
    const int MyLocationZoom = 17;                     // zoom when showing the user's position
    const double MinMoveMeters = 3;                    // ignore smaller movements (GPS jitter)
    static readonly TimeSpan UpdateEvery = TimeSpan.FromSeconds(3);
    static readonly TimeSpan FirstFixTimeout = TimeSpan.FromSeconds(10);
    // Map centre until AppConfig.MapLocation has been found (Mauritius)
    const double DefaultLat = -20.25, DefaultLng = 57.55;
    const int DefaultZoom = 10;

    readonly List<MapPin> _pins = MapPinStore.Load();
    bool _mapReady;
    Location? _pinned;          // last live position
    bool _live;

    public MapFrameView()
    {
        InitializeComponent();

        // Fixed width (MapFrameWidth > 0): centre the frame; otherwise it fills the page width
        if (Map.WidthRequest > 0)
            Frame.HorizontalOptions = LayoutOptions.Center;

        // Identify the app to the tile server (required by OpenStreetMap's tile usage policy)
        Map.UserAgent = AppUserAgent;

        Map.Navigating += OnMapNavigating;
        Map.Navigated += OnMapLoaded;
        Map.Source = new HtmlWebViewSource { Html = MapHtml() };

        RefreshPinsList();
        Unloaded += (_, _) => StopLive();
    }

    // ================= Map ↔ app =================

    async void OnMapLoaded(object? sender, WebNavigatedEventArgs e)
    {
        if (_mapReady || e.Result != WebNavigationResult.Success) return;
        _mapReady = true;

        foreach (var pin in _pins)
            await Js($"addPin({Str(pin.Id)},{Num(pin.Latitude)},{Num(pin.Longitude)},{Str(pin.Name)})");

        await ShowHomeAsync();
    }

    // Links clicked inside the map page
    void OnMapNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!e.Url.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)) return;
        e.Cancel = true;

        var uri = new Uri(e.Url);
        var query = HttpUtility.ParseQueryString(uri.Query);
        switch (uri.Host.ToLowerInvariant())
        {
            case "addpin":
                if (double.TryParse(query["lat"], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) &&
                    double.TryParse(query["lng"], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
                    MainThread.BeginInvokeOnMainThread(async () => await AddPinAsync(lat, lng, null));
                break;

            case "removepin":
                if (query["id"] is { } id)
                    MainThread.BeginInvokeOnMainThread(async () => await RemovePinAsync(id));
                break;
        }
    }

    // ================= Pins =================

    async Task AddPinAsync(double lat, double lng, string? suggestedName)
    {
        var name = await Prompt("Drop a pin", "Name this place:",
                                suggestedName ?? $"Pin {_pins.Count + 1}");
        if (string.IsNullOrWhiteSpace(name)) return;

        var pin = new MapPin(Guid.NewGuid().ToString("N")[..8], name.Trim(), lat, lng);
        _pins.Add(pin);
        MapPinStore.Save(_pins);

        await Js($"addPin({Str(pin.Id)},{Num(lat)},{Num(lng)},{Str(pin.Name)})");
        RefreshPinsList();
    }

    async Task RemovePinAsync(string id)
    {
        var pin = _pins.FirstOrDefault(p => p.Id == id);
        if (pin is null) return;
        if (!await Confirm("Remove pin", $"Remove \"{pin.Name}\" from the map?", "Remove")) return;

        _pins.Remove(pin);
        MapPinStore.Save(_pins);
        await Js($"removePin({Str(id)})");
        RefreshPinsList();
    }

    // List of pins under the map: name, coordinates, Show, ✕
    void RefreshPinsList()
    {
        PinsList.Children.Clear();
        PinsTitle.IsVisible = _pins.Count > 0;

        foreach (var pin in _pins)
        {
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto),
                },
                ColumnSpacing = 8,
            };

            var text = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center };
            text.Add(new Label { Text = pin.Name, Style = Res<Style>("BodyText") });
            text.Add(new Label
            {
                Text = $"{Num(Math.Round(pin.Latitude, 5))}, {Num(Math.Round(pin.Longitude, 5))}",
                Style = Res<Style>("MutedText"),
            });
            row.Add(text, 0);

            var show = new Button { Text = Text("ShowPinText", "Show"), Style = Res<Style>("SecondaryButton") };
            show.Clicked += async (_, _) => await Js($"focusPin({Str(pin.Id)},{PinZoom})");
            row.Add(show, 1);

            var remove = new Button { Text = "✕", Style = Res<Style>("SecondaryButton") };
            remove.Clicked += async (_, _) => await RemovePinAsync(pin.Id);
            row.Add(remove, 2);

            PinsList.Add(new Border { Style = Res<Style>("Card"), Padding = new Thickness(12, 8), Content = row });
        }
    }

    // ================= Search =================

    async void OnSearchClicked(object? sender, EventArgs e)
    {
        var text = SearchEntry.Text?.Trim();
        if (string.IsNullOrEmpty(text)) return;

        LocateBusy.IsVisible = LocateBusy.IsRunning = true;
        try
        {
            var place = await PlaceSearch.FindAsync(text);
            if (place is null)
            {
                SetStatus($"No place found for \"{text}\".");
                return;
            }

            SetStatus(null);
            await Js($"showAt({Num(place.Latitude)},{Num(place.Longitude)},{PinZoom})");
            await AddPinAsync(place.Latitude, place.Longitude, place.Name.Split(',')[0]);
        }
        catch (Exception ex)
        {
            SetStatus($"Search isn't available right now ({ex.Message}).");
        }
        finally
        {
            LocateBusy.IsVisible = LocateBusy.IsRunning = false;
        }
    }

    // Starting place (AppConfig.MapLocation), found once and remembered on the device
    async Task ShowHomeAsync()
    {
        var key = "MapHome:" + AppConfig.MapLocation;
        var saved = Preferences.Get(key, "");
        double lat, lng;

        var parts = saved.Split(',');
        if (parts.Length == 2 &&
            double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out lat) &&
            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out lng))
        {
            await Js($"setHome({Num(lat)},{Num(lng)},{Str(AppConfig.MapLocation)},{AppConfig.MapZoom})");
            return;
        }

        try
        {
            var place = await PlaceSearch.FindAsync(AppConfig.MapLocation);
            if (place is null) return;
            Preferences.Set(key, $"{Num(place.Latitude)},{Num(place.Longitude)}");
            await Js($"setHome({Num(place.Latitude)},{Num(place.Longitude)},{Str(AppConfig.MapLocation)},{AppConfig.MapZoom})");
        }
        catch { /* stays on the default view */ }
    }

    // ================= Live location =================

    async void OnLocateClicked(object? sender, EventArgs e)
    {
        if (_live)
        {
            StopLive();
            SetStatus(null);
            return;
        }

        LocateButton.IsEnabled = false;
        LocateBusy.IsVisible = LocateBusy.IsRunning = true;
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                SetStatus("Location permission was not given. Allow it in the device's Settings for this app, then try again.");
                return;
            }

            var location = await Geolocation.Default.GetLastKnownLocationAsync();
            try
            {
                location = await Geolocation.Default.GetLocationAsync(
                               new GeolocationRequest(GeolocationAccuracy.Best, FirstFixTimeout))
                           ?? location;
            }
            catch (Exception) when (location is not null)
            {
                // keep the last known position
            }

            if (location is null)
            {
                SetStatus("Your location could not be found. Make sure location is on, then try again " +
                          "(on an emulator, set a location in Extended controls → Location).");
                return;
            }

            _live = true;
            await MoveDot(location, recentre: true);

            Geolocation.Default.LocationChanged += OnLocationChanged;
            if (!await Geolocation.Default.StartListeningForegroundAsync(
                    new GeolocationListeningRequest(GeolocationAccuracy.Best, UpdateEvery)))
            {
                Geolocation.Default.LocationChanged -= OnLocationChanged;
                SetStatus(StatusText(location) + " · live updates aren't available on this device");
            }

            LocateButton.Text = Text("StopLocationText", "Stop live location");
            OpenInMapsButton.IsVisible = true;
        }
        catch (FeatureNotEnabledException)
        {
            SetStatus("Location is turned off. Turn it on in the device settings and try again.");
        }
        catch (FeatureNotSupportedException)
        {
            SetStatus("This device can't provide a location.");
        }
        catch (Exception ex)
        {
            SetStatus($"Location isn't available right now ({ex.Message}).");
        }
        finally
        {
            LocateButton.IsEnabled = true;
            LocateBusy.IsVisible = LocateBusy.IsRunning = false;
        }
    }

    void OnLocationChanged(object? sender, GeolocationLocationChangedEventArgs e)
    {
        if (_pinned is not null &&
            Location.CalculateDistance(_pinned, e.Location, DistanceUnits.Kilometers) * 1000 < MinMoveMeters)
            return;
        MainThread.BeginInvokeOnMainThread(async () => await MoveDot(e.Location, recentre: false));
    }

    async Task MoveDot(Location l, bool recentre)
    {
        _pinned = l;
        SetStatus(StatusText(l));
        await Js($"setPos({Num(l.Latitude)},{Num(l.Longitude)},{Num(l.Accuracy ?? 0)},{(recentre ? MyLocationZoom : 0)})");
    }

    async void OnOpenInMapsClicked(object? sender, EventArgs e)
    {
        if (_pinned is null) return;
        try
        {
            await Microsoft.Maui.ApplicationModel.Map.Default.OpenAsync(
                _pinned, new MapLaunchOptions { Name = "My location" });
        }
        catch (Exception ex)
        {
            SetStatus($"Couldn't open the maps app ({ex.Message}).");
        }
    }

    void StopLive()
    {
        if (_live)
        {
            Geolocation.Default.LocationChanged -= OnLocationChanged;
            try { Geolocation.Default.StopListeningForeground(); } catch { }
            _ = Js("clearPos()");
        }
        _live = false;
        _pinned = null;
        LocateButton.Text = Text("ShowMyLocationText", "Show my location");
        OpenInMapsButton.IsVisible = false;
    }

    // ================= Helpers =================

    async Task Js(string script)
    {
        if (!_mapReady) return;
        try { await Map.EvaluateJavaScriptAsync(script); } catch { }
    }

    static string StatusText(Location l)
    {
        var accuracy = l.Accuracy is double a ? $" · accurate to ±{a:0} m" : "";
        return $"Your location{accuracy} · updated {DateTime.Now:HH:mm:ss}";
    }

    void SetStatus(string? text)
    {
        LocationStatus.Text = text;
        LocationStatus.IsVisible = text is not null;
    }

    static Page? CurrentPage => Application.Current?.Windows.FirstOrDefault()?.Page;

    static async Task<string?> Prompt(string title, string message, string initial) =>
        CurrentPage is { } page
            ? await page.DisplayPromptAsync(title, message, "Add", "Cancel", initialValue: initial, maxLength: 60)
            : null;

    static async Task<bool> Confirm(string title, string message, string accept) =>
        CurrentPage is { } page && await page.DisplayAlertAsync(title, message, accept, "Cancel");

    static string Num(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);
    static string Str(string s) => JsonSerializer.Serialize(s);   // safe JavaScript string

    static T? Res<T>(string key) where T : class =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true ? v as T : null;

    static string Text(string key, string fallback) => Res<string>(key) ?? fallback;

    static string Hex(string key, string fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true && v is Color c
            ? c.ToArgbHex()[..7] : fallback;

    // ================= The map page =================

    static string MapHtml()
    {
        var pinColor = Hex("LeaveAccent3", "#E08A1E");
        var homeColor = Hex("BrandPrimary", "#0B5CAD");
        var dotColor = Hex("LeaveAccent1", "#1B8FD6");

        return $$"""
            <!DOCTYPE html>
            <html>
            <head>
              <meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1">
              <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" />
              <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
              <style>
                html, body, #map { margin: 0; padding: 0; height: 100%; }
                .pin { width: 22px; height: 22px; border-radius: 50% 50% 50% 0; transform: rotate(-45deg);
                       border: 2px solid #fff; box-shadow: 0 1px 4px rgba(0,0,0,.4); }
                .leaflet-popup-content a { font-weight: 600; }
              </style>
            </head>
            <body>
              <div id="map"></div>
              <script>
                var map = L.map('map').setView([{{Num(DefaultLat)}}, {{Num(DefaultLng)}}], {{DefaultZoom}});
                L.tileLayer('{{TileUrl}}', {
                  maxZoom: 19,
                  attribution: '{{TileAttribution}}',
                  referrerPolicy: 'strict-origin-when-cross-origin'
                }).addTo(map);

                function send(url) { window.location.href = url; }
                function esc(t) { var d = document.createElement('div'); d.textContent = t; return d.innerHTML; }
                function icon(color) {
                  return L.divIcon({ className: '', html: '<div class="pin" style="background:' + color + '"></div>',
                                     iconSize: [22, 22], iconAnchor: [11, 22], popupAnchor: [0, -22] });
                }

                // Tap on the map: ask the app to drop a pin here
                map.on('click', function (e) {
                  send('{{Scheme}}addpin?lat=' + e.latlng.lat + '&lng=' + e.latlng.lng);
                });

                // ---- Pins ----
                var pins = {};
                function addPin(id, lat, lng, name) {
                  removePin(id);
                  pins[id] = L.marker([lat, lng], { icon: icon('{{pinColor}}') }).addTo(map)
                    .bindPopup('<b>' + esc(name) + '</b><br><a href="{{Scheme}}removepin?id=' + id + '">Remove pin</a>');
                }
                function removePin(id) { if (pins[id]) { map.removeLayer(pins[id]); delete pins[id]; } }
                function focusPin(id, zoom) {
                  var m = pins[id]; if (!m) return;
                  map.setView(m.getLatLng(), zoom); m.openPopup();
                }
                function showAt(lat, lng, zoom) { map.setView([lat, lng], zoom); }

                // ---- Starting place ----
                var home = null;
                function setHome(lat, lng, name, zoom) {
                  if (home) map.removeLayer(home);
                  home = L.marker([lat, lng], { icon: icon('{{homeColor}}') }).addTo(map).bindPopup('<b>' + esc(name) + '</b>');
                  map.setView([lat, lng], zoom);
                }

                // ---- Live location: blue dot + accuracy circle ----
                var dot = null, circle = null, follow = true;
                map.on('dragstart', function () { follow = false; });
                function setPos(lat, lng, acc, zoom) {
                  var p = [lat, lng];
                  if (!dot) {
                    circle = L.circle(p, { radius: acc, color: '{{dotColor}}', weight: 1, fillOpacity: 0.15 }).addTo(map);
                    dot = L.circleMarker(p, { radius: 8, color: '#ffffff', weight: 3,
                                              fillColor: '{{dotColor}}', fillOpacity: 1 }).addTo(map);
                    follow = true;
                  }
                  dot.setLatLng(p); circle.setLatLng(p); circle.setRadius(acc || 0);
                  if (zoom) map.setView(p, zoom); else if (follow) map.panTo(p);
                }
                function clearPos() {
                  if (dot) { map.removeLayer(dot); map.removeLayer(circle); dot = circle = null; }
                }
              </script>
            </body>
            </html>
            """;
    }
}
