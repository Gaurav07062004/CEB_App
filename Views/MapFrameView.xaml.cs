namespace MyEmploylog.Views;

/// <summary>
/// Shows a Google Maps frame for AppConfig.MapLocation.
/// With AppConfig.MapsApiKey set it uses the Maps Embed API; otherwise a basic embed with no key.
/// </summary>
public partial class MapFrameView : ContentView
{
    // Live location settings
    const int MyLocationZoom = 17;                 // zoom when showing the user's position
    const double MinMoveMeters = 25;               // re-pin only after moving this far
    static readonly TimeSpan UpdateEvery = TimeSpan.FromSeconds(5);

    Location? _pinned;
    bool _live;

    public MapFrameView()
    {
        InitializeComponent();
        ShowPlace(AppConfig.MapLocation, AppConfig.MapZoom);

        // Fixed width (MapFrameWidth > 0): centre the frame; otherwise it fills the page width
        if (Map.WidthRequest > 0)
            Frame.HorizontalOptions = LayoutOptions.Center;

        // Stop following the user when the page is closed
        Unloaded += (_, _) => StopLive();
    }

    void ShowPlace(string query, int zoom) =>
        Map.Source = new HtmlWebViewSource { Html = BuildHtml(query, zoom) };

    // ---------- "Show my location" ----------

    async void OnLocateClicked(object? sender, EventArgs e)
    {
        if (_live)
        {
            StopLive();
            ShowPlace(AppConfig.MapLocation, AppConfig.MapZoom);   // back to the default place
            SetStatus(null);
            return;
        }

        LocateBusy.IsVisible = LocateBusy.IsRunning = true;
        try
        {
            // 1. Ask permission (the phone shows its own prompt the first time)
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                SetStatus("Location permission was not given. You can allow it in the phone's Settings for this app.");
                return;
            }

            // 2. Current position (falls back to the last known one)
            var location = await Geolocation.Default.GetLocationAsync(
                               new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(15)))
                           ?? await Geolocation.Default.GetLastKnownLocationAsync();
            if (location is null)
            {
                SetStatus("Your location could not be found. Try again outside or near a window.");
                return;
            }
            Pin(location);

            // 3. Follow the user while the page is open
            Geolocation.Default.LocationChanged += OnLocationChanged;
            _live = await Geolocation.Default.StartListeningForegroundAsync(
                new GeolocationListeningRequest(GeolocationAccuracy.High, UpdateEvery));
            if (!_live)
                Geolocation.Default.LocationChanged -= OnLocationChanged;

            LocateButton.Text = Text("StopLocationText", "Stop live location");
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
        finally
        {
            LocateBusy.IsVisible = LocateBusy.IsRunning = false;
        }
    }

    void OnLocationChanged(object? sender, GeolocationLocationChangedEventArgs e)
    {
        // Ignore small movements so the map doesn't reload all the time
        if (_pinned is not null &&
            Location.CalculateDistance(_pinned, e.Location, DistanceUnits.Kilometers) * 1000 < MinMoveMeters)
            return;

        MainThread.BeginInvokeOnMainThread(() => Pin(e.Location));
    }

    void Pin(Location location)
    {
        _pinned = location;
        var query = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                                  $"{location.Latitude:F6},{location.Longitude:F6}");
        ShowPlace(query, MyLocationZoom);

        var accuracy = location.Accuracy is double a ? $" · ±{a:0} m" : "";
        SetStatus($"Your location{accuracy} · updated {DateTime.Now:HH:mm:ss}");
    }

    void StopLive()
    {
        if (!_live) return;
        Geolocation.Default.LocationChanged -= OnLocationChanged;
        Geolocation.Default.StopListeningForeground();
        _live = false;
        _pinned = null;
        LocateButton.Text = Text("ShowMyLocationText", "Show my location");
    }

    void SetStatus(string? text)
    {
        LocationStatus.Text = text;
        LocationStatus.IsVisible = text is not null;
    }

    // Texts from AppTheme.xaml
    static string Text(string key, string fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true && v is string s ? s : fallback;

    static string BuildHtml(string query, int zoom)
    {
        var place = Uri.EscapeDataString(query);

        var src = string.IsNullOrWhiteSpace(AppConfig.MapsApiKey)
            ? $"https://maps.google.com/maps?q={place}&z={zoom}&output=embed"
            : $"https://www.google.com/maps/embed/v1/place?key={Uri.EscapeDataString(AppConfig.MapsApiKey)}&q={place}&zoom={zoom}";

        // The map fills the whole WebView; the WebView's size is set in AppTheme.xaml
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
}
