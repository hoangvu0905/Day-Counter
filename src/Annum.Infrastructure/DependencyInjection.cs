using Annum.Core.Calendar;
using Annum.Core.Interfaces;
using Annum.Core.Services;
using Annum.Infrastructure.Persistence;
using Annum.Infrastructure.Repositories;
using Annum.Infrastructure.Sync;
using Annum.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Annum.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the pure Core domain services (lunar converter, holidays, counting, calendar)
    /// plus the real system clock. Clients without a database (e.g. Blazor WASM) can call this
    /// alone and supply their own storage.
    /// </summary>
    public static IServiceCollection AddAnnumCore(this IServiceCollection services)
    {
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton<ILunarCalendarConverter, LunarCalendarConverter>();
        services.AddSingleton<IHolidayProvider, VietnameseHolidayProvider>();
        services.AddSingleton<IDayCountingService, DayCountingService>();
        services.AddSingleton<ICalendarService, CalendarService>();
        return services;
    }

    /// <summary>
    /// Registers Core services plus EF Core persistence and repositories. The database provider
    /// is supplied by the caller (<paramref name="configureDatabase"/>), so swapping
    /// SQLite → SQL Server/PostgreSQL is a one-line change at the composition root.
    /// </summary>
    public static IServiceCollection AddAnnumInfrastructure(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureDatabase)
    {
        services.AddAnnumCore();

        services.AddDbContext<AnnumDbContext>(configureDatabase);
        services.AddScoped<IDayCounterRepository, DayCounterRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAppSettingsRepository, AppSettingsRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IServerSyncService, ServerSyncService>();

        return services;
    }
}
