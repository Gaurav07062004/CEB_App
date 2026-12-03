using Microsoft.Identity.Client;
using MyEmploylog.Services;

namespace MyEmploylog.Pages;

public partial class WelcomePage : ContentPage
{
    readonly AuthService _auth;
    bool _busy;

    public WelcomePage(AuthService auth)
    {
        InitializeComponent();
        _auth = auth;
    }

    // App opens: connect to Microsoft straight away (but not right after Sign out)
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_auth.SignedOutByUser)
        {
            Show(signIn: true);
            return;
        }
        await SignInAsync();
    }

    async void OnSignInClicked(object? sender, EventArgs e) => await SignInAsync();

    async Task SignInAsync()
    {
        if (_busy) return;
        _busy = true;
        ErrorLabel.IsVisible = false;
        Show(busy: true);

        try
        {
            var user = await _auth.SignInAsync();
            if (user is null)
            {
                Show(signIn: true);              // user closed the Microsoft screen
                return;
            }

            // Signed in: go to the leave quota page
            await Shell.Current.GoToAsync("//leaves");
        }
        catch (MsalException ex)
        {
            ErrorLabel.Text = $"Sign-in failed: {ex.Message}";
            ErrorLabel.IsVisible = true;
            Show(signIn: true);
        }
        finally
        {
            _busy = false;
        }
    }

    void Show(bool busy = false, bool signIn = false)
    {
        Busy.IsVisible = busy;
        Busy.IsRunning = busy;
        SignInPanel.IsVisible = signIn;
    }
}
