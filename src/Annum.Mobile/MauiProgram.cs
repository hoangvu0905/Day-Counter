using Annum.Core.Interfaces;
using Annum.Infrastructure;
using Annum.Infrastructure.Persistence;
using Annum.Mobile.Services;
using Annum.Mobile.ViewModels;
using Annum.Mobile.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;

namespace Annum.Mobile;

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

        // Local device database — reuses the Infrastructure EF Core + SQLite stack.
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "annum.db3");
        builder.Services.AddAnnumInfrastructure(options => options.UseSqlite($"Data Source={dbPath}"));

        // API client. The Android emulator reaches the host machine via 10.0.2.2.
        builder.Services.AddSingleton(_ => CreateApiClient("https://10.0.2.2:7233/"));

        // App services and sync/auth.
        builder.Services.AddSingleton<MobileAuthService>();
        builder.Services.AddSingleton<ISyncService, MobileSyncService>();
        builder.Services.AddSingleton<ICounterDataService, CounterDataService>();

        // ViewModels.
        builder.Services.AddTransient<TotalDaysViewModel>();
        builder.Services.AddTransient<BreakdownViewModel>();
        builder.Services.AddTransient<CountersViewModel>();
        builder.Services.AddTransient<CalendarViewModel>();
        builder.Services.AddTransient<LoginViewModel>();

        // Pages.
        builder.Services.AddTransient<TotalDaysPage>();
        builder.Services.AddTransient<BreakdownPage>();
        builder.Services.AddTransient<CountersPage>();
        builder.Services.AddTransient<CalendarPage>();
        builder.Services.AddTransient<LoginPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();

        // Ensure the local schema exists.
        using (var scope = app.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<AnnumDbContext>().Database.Migrate();
        }

        return app;
    }

    private static HttpClient CreateApiClient(string baseUrl)
    {
#if DEBUG
        // Accept the ASP.NET Core dev certificate when talking to the local API from the emulator.
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
        };
        return new HttpClient(handler) { BaseAddress = new Uri(baseUrl) };
#else
        return new HttpClient { BaseAddress = new Uri(baseUrl) };
#endif
    }
}
