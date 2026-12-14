using System.Globalization;

namespace MyEmploylog.Views;

/// <summary>
/// Map frame at the bottom of the leave page.
///  - Normally: Google Maps embed of AppConfig.MapLocation (free, no key needed).
///  - "Show my location": an interactive map (Leaflet + OpenStreetMap, free, no key) with a
///    blue dot and accuracy circle that follows the user live without reloading.
/// </summary>
public partial class MapFrameView : ContentView
{
    // ---- Live location settings ----
    const int MyLocationZoom = 17;                     // zoom when showing the user's position
    const double MinMoveMeters = 3;                    // ignore smaller movements (GPS jitter)
    static readonly TimeSpan UpdateEvery = TimeSpan.FromSeconds(3);
    static readonly TimeSpan FirstFixTimeout = TimeSpan.FromSeconds(10);

    Location? _pinned;          // last position shown
    bool _live;                 // following the user
    bool _liveMapShown;         // the interactive map (not Google) is in the frame
    bool _liveMapReady;         // ...and has finished loading

    public MapFrameView()
    {
        InitializeComponent();
        ShowGooglePlace();

        // Fixed width (MapFrameWidth > 0): centre the frame; otherwise it fills the page width
        if (Map.WidthRequest > 0)
            Frame.HorizontalOptions = LayoutOptions.Center;

        Map.Navigated += OnMapLoaded;

        // Stop following the user when the page is closed
        Unloaded += (_, _) => StopLive();
    }

    // ---------- "Show my location" / "Stop live location" ----------

    async void OnLocateClicked(object? sender, EventArgs e)
    {
        if (_live)
        {
            StopLive();
            ShowGooglePlace();
            SetStatus(null);
            return;
        }

        LocateButton.IsEnabled = false;
        LocateBusy.IsVisible = LocateBusy.IsRunning = true;
        try
        {
            // 1. Permission (the device shows its own prompt the first time)
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                SetStatus("Location permission was not given. Allow it in the device's Settings for this app, then try again.");
                return;
            }

            // 2. First position: last known (instant), then a fresh fix if possible
            var location = await Geolocation.Default.GetLastKnownLocationAsync();
            try
            {
                location = await Geolocation.Default.GetLocationAsync(
                               new GeolocationRequest(GeolocationAccuracy.Best, FirstFixTimeout))
                           ?? location;
            }
            catch (Exception ex) when (location is not null && ex is not FeatureNotEnabledException)
            {
                // keep the last known position
            }

            if (location is null)
            {
                SetStatus("Your location could not be found. Make sure location is on, then try again " +
                          "(on an emulator, set a location in Extended controls → Location).");
                return;
            }

            ShowLiveMap(location);

            // 3. Follow the user while the page is open
            Geolocation.Default.LocationChanged += OnLocationChanged;
            _live = await Geolocation.Default.StartListeningForegroundAsync(
                new GeolocationListeningRequest(GeolocationAccuracy.Best, UpdateEvery));
            if (!_live)
            {
                Geolocation.Default.LocationChanged -= OnLocationChanged;
                SetStatus(StatusText(location) + " · live updates aren't available on this device");
            }

            LocateButton.Text = Text("StopLocationText", "Stop live location");
            OpenInMapsButton.IsVisible = true;
            _live = true;                                  // button now stops/returns
        }
        catch (FeatureNotEnabledException)
        {
            SetStatus("Location is turned off. Turn it on in the device settings and try again.");
        }
        catch (FeatureNotSupportedException)
        {
            SetStatus("This device can't provide a location.");
        }
        catch (PermissionException)
        {
            SetStatus("Location permission was not given.");
        }
        catch (Exception ex)
        {
            // Never crash the page because of location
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

        MainThread.BeginInvokeOnMainThread(() => MoveDot(e.Location));
    }

    // Opens the position in the device's maps app (Google Maps on Android)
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

    // ---------- Map contents ----------

    void ShowGooglePlace()
    {
        _liveMapShown = _liveMapReady = false;
        Map.Source = new HtmlWebViewSource { Html = GoogleHtml(AppConfig.MapLocation, AppConfig.MapZoom) };
    }

    // Loads the interactive map with the dot already at 'location'
    void ShowLiveMap(Location location)
    {
        _pinned = location;
        _liveMapShown = true;
        _liveMapReady = false;
        Map.Source = new HtmlWebViewSource { Html = LiveMapHtml(location) };
        SetStatus(StatusText(location));
    }

    // Moves the dot without reloading the map
    async void MoveDot(Location location)
    {
        _pinned = location;
        SetStatus(StatusText(location));
        if (!_liveMapReady) return;                        // OnMapLoaded will place it

        try { await Map.EvaluateJavaScriptAsync(SetPosScript(location)); }
        catch { /* map still loading; next update will retry */ }
    }

    async void OnMapLoaded(object? sender, WebNavigatedEventArgs e)
    {
        if (!_liveMapShown || _pinned is null) return;
        _liveMapReady = true;
        try { await Map.EvaluateJavaScriptAsync(SetPosScript(_pinned)); } catch { }
    }

    void StopLive()
    {
        if (_live)
        {
            Geolocation.Default.LocationChanged -= OnLocationChanged;
            try { Geolocation.Default.StopListeningForeground(); } catch { }
        }
        _live = false;
        _liveMapReady = false;
        _pinned = null;
        LocateButton.Text = Text("ShowMyLocationText", "Show my location");
        OpenInMapsButton.IsVisible = false;
    }

    // ---------- Helpers ----------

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

    static string Num(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);

    static string SetPosScript(Location l) =>
        $"setPos({Num(l.Latitude)},{Num(l.Longitude)},{Num(l.Accuracy ?? 0)})";

    // Texts and colours from AppTheme.xaml
    static string Text(string key, string fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true && v is string s ? s : fallback;

    static string Hex(string key, string fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true && v is Color c
            ? c.ToArgbHex()[..7] : fallback;

    // Google Maps embed of a place (no key needed; uses the Embed API if AppConfig.MapsApiKey is set)
    static string GoogleHtml(string query, int zoom)
    {
        var place = Uri.EscapeDataString(query);
        var src = string.IsNullOrWhiteSpace(AppConfig.MapsApiKey)
            ? $"https://maps.google.com/maps?q={place}&z={zoom}&output=embed"
            : $"https://www.google.com/maps/embed/v1/place?key={Uri.EscapeDataString(AppConfig.MapsApiKey)}&q={place}&zoom={zoom}";

        return $$"""
            <!DOCTYPE html>
            <html>
            <head>
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <style>
                html, body { margin: 0; padding: 0; height: 100%; overflow: hidden; }
                iframe { border: 0; width: 100%; height: 100%; }
              </style>
            </head>
            <body>
              <iframe src="{{src.Replace("&", "&amp;")}}" allowfullscreen loading="lazy"
                      referrerpolicy="no-referrer-when-downgrade"></iframe>
            </body>
            </html>
            """;
    }

    // Interactive map (Leaflet + OpenStreetMap): blue dot + accuracy circle, moved by setPos()
    static string LiveMapHtml(Location l)
    {
        var lat = Num(l.Latitude);
        var lng = Num(l.Longitude);
        var acc = Num(l.Accuracy ?? 0);
        var color = Hex("BrandPrimary", "#0B5CAD");

        return $$"""
            <!DOCTYPE html>
            <html>
            <head>
              <meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1">
              <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" />
              <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
              <style>html, body, #map { margin: 0; padding: 0; height: 100%; }</style>
            </head>
            <body>
              <div id="map"></div>
              <script>
                var start = [{{lat}}, {{lng}}];
                var map = L.map('map').setView(start, {{MyLocationZoom}});
                L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
                  maxZoom: 19, attribution: '&copy; OpenStreetMap contributors'
                }).addTo(map);

                var circle = L.circle(start, { radius: {{acc}}, color: '{{color}}', weight: 1, fillOpacity: 0.15 }).addTo(map);
                var dot = L.circleMarker(start, { radius: 8, color: '#ffffff', weight: 3,
                                                  fillColor: '{{color}}', fillOpacity: 1 }).addTo(map);

                // Keep the dot centred until the user moves the map themselves
                var follow = true;
                map.on('dragstart', function () { follow = false; });

                function setPos(lat, lng, acc) {
                  var p = [lat, lng];
                  dot.setLatLng(p);
                  circle.setLatLng(p);
                  circle.setRadius(acc || 0);
                  if (follow) map.panTo(p);
                }
              </script>
            </body>
            </html>
            """;
    }
}
