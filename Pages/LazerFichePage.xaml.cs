namespace MyEmploylog.Pages;

/// <summary>Shows a Laserfiche page (e.g. the forms site) inside the app.</summary>
public partial class LazerFichePage : ContentPage
{
    public LazerFichePage(string uri)
    {
        InitializeComponent();
        LazerFicheWebView.Source = uri;
    }

    void OnNavigating(object? sender, WebNavigatingEventArgs e) => Busy.IsVisible = Busy.IsRunning = true;

    void OnNavigated(object? sender, WebNavigatedEventArgs e) => Busy.IsVisible = Busy.IsRunning = false;

    async void OnBackClicked(object? sender, EventArgs e)
    {
        // Inside the forms site: go back a page there first
        if (LazerFicheWebView.CanGoBack)
            LazerFicheWebView.GoBack();
        else
            await Navigation.PopAsync();
    }
}
