namespace MyEmploylog.Views;

/// <summary>
/// Shows a Google Maps frame for AppConfig.MapLocation.
/// With AppConfig.MapsApiKey set it uses the Maps Embed API; otherwise a basic embed with no key.
/// </summary>
public partial class MapFrameView : ContentView
{
    public MapFrameView()
    {
        InitializeComponent();
        Map.Source = new HtmlWebViewSource { Html = BuildHtml() };

        // Fixed width (MapFrameWidth > 0): centre the frame; otherwise it fills the page width
        if (Map.WidthRequest > 0)
            Frame.HorizontalOptions = LayoutOptions.Center;
    }

    static string BuildHtml()
    {
        var place = Uri.EscapeDataString(AppConfig.MapLocation);
        var zoom = AppConfig.MapZoom;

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
