using Microsoft.Identity.Client;
#if WINDOWS
using Microsoft.Identity.Client.Desktop;   // Windows-only package (see csproj)
#endif

namespace MyEmploylog.Services;

public record UserInfo(string Name, string Email);

/// <summary>
/// Microsoft sign-in (authorization code + PKCE) using MSAL.
/// The user types the password on Microsoft's own page.
/// </summary>
public class AuthService
{
    static readonly string[] Scopes = ["User.Read"];

    readonly IPublicClientApplication _pca;

    /// <summary>The signed-in user, or null.</summary>
    public UserInfo? CurrentUser { get; private set; }

    /// <summary>True after the user pressed Sign out (so the app doesn't sign in again by itself).</summary>
    public bool SignedOutByUser { get; private set; }

    public AuthService()
    {
        var builder = PublicClientApplicationBuilder.Create(AppConfig.ClientId)
            .WithAuthority($"https://login.microsoftonline.com/{AppConfig.TenantId}");

#if ANDROID
        builder = builder.WithRedirectUri($"msal{AppConfig.ClientId}://auth");
#elif IOS
        builder = builder
            .WithRedirectUri($"msauth.{AppConfig.BundleId}://auth")
            .WithIosKeychainSecurityGroup("com.microsoft.adalcache");
#elif WINDOWS
        builder = builder
            .WithRedirectUri("https://login.microsoftonline.com/common/oauth2/nativeclient")
            .WithWindowsEmbeddedBrowserSupport();
#elif MACCATALYST
        builder = builder
            .WithRedirectUri($"msauth.{AppConfig.BundleId}://auth")
            .WithIosKeychainSecurityGroup("com.microsoft.adalcache");
#endif
        _pca = builder.Build();
    }

    /// <summary>
    /// Uses the saved session if there is one; otherwise opens the Microsoft
    /// sign-in screen. Returns null if the user closed the screen.
    /// </summary>
    public async Task<UserInfo?> SignInAsync()
    {
        AuthenticationResult? result = null;

        var account = (await _pca.GetAccountsAsync()).FirstOrDefault();
        if (account is not null)
        {
            try
            {
                result = await _pca.AcquireTokenSilent(Scopes, account).ExecuteAsync();
            }
            catch (MsalUiRequiredException)
            {
                // saved session expired: fall through to the sign-in screen
            }
        }

        if (result is null)
        {
            try
            {
                var request = ForThisPlatform(_pca.AcquireTokenInteractive(Scopes)
                    .WithPrompt(Prompt.SelectAccount));
                result = await request.ExecuteAsync();
            }
            catch (MsalClientException ex)
                when (ex.ErrorCode == MsalError.AuthenticationCanceledError)
            {
                return null;
            }
        }

        var email = result.Account.Username;
        var name = result.ClaimsPrincipal?.FindFirst("name")?.Value ?? email;
        CurrentUser = new UserInfo(name, email);
        SignedOutByUser = false;
        return CurrentUser;
    }

    /// <summary>
    /// Access token for another API (e.g. the leave service), for the signed-in user.
    /// Silent normally; the first time Microsoft may ask the user to accept the permission.
    /// </summary>
    public async Task<string> GetAccessTokenAsync(string scope)
    {
        string[] scopes = [scope];
        var account = (await _pca.GetAccountsAsync()).FirstOrDefault()
            ?? throw new MsalUiRequiredException("not_signed_in", "Please sign in first.");

        try
        {
            return (await _pca.AcquireTokenSilent(scopes, account).ExecuteAsync()).AccessToken;
        }
        catch (MsalUiRequiredException)
        {
            var request = ForThisPlatform(_pca.AcquireTokenInteractive(scopes).WithAccount(account));
            return (await request.ExecuteAsync()).AccessToken;
        }
    }

    // Platform-specific settings for the Microsoft sign-in screen
    static AcquireTokenInteractiveParameterBuilder ForThisPlatform(AcquireTokenInteractiveParameterBuilder request)
    {
#if ANDROID
        request = request.WithParentActivityOrWindow(
            Microsoft.Maui.ApplicationModel.Platform.CurrentActivity);
#elif WINDOWS
        request = request.WithUseEmbeddedWebView(true);

        var window = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView
            as Microsoft.UI.Xaml.Window;
        if (window is not null)
            request = request.WithParentActivityOrWindow(
                WinRT.Interop.WindowNative.GetWindowHandle(window));
#endif
        return request;
    }

    public async Task SignOutAsync()
    {
        foreach (var account in await _pca.GetAccountsAsync())
            await _pca.RemoveAsync(account);
        CurrentUser = null;
        SignedOutByUser = true;
    }
}
