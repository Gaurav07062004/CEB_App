using Microsoft.Extensions.Logging;
using MyEmploylog.Pages;
using MyEmploylog.Services;

namespace MyEmploylog;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<LeaveQuotaService>();
<<<<<<< HEAD
        // builder.Services.AddSingleton<CebApiService>();
=======
>>>>>>> 0cc6e3748b48c9d74c043d313ed05dadd031a62c
        builder.Services.AddTransient<WelcomePage>();
        builder.Services.AddTransient<LeaveQuotaPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}
