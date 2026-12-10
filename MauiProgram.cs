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
        builder.Services.AddSingleton<EmployeeIdService>();
        builder.Services.AddTransient<WelcomePage>();
        builder.Services.AddTransient<LeaveQuotaPage>();
        builder.Services.AddTransient<LeaveDetailsPage>();
        builder.Services.AddTransient<LazerFichePage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}
