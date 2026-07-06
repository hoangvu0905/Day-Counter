using Annum.Core.Entities;
using Annum.Core.Enums;

namespace Annum.Core.Interfaces;

/// <summary>Persistence abstraction for <see cref="DayCounterItem"/>.</summary>
public interface IDayCounterRepository
{
    Task<DayCounterItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>All counters for a user, or all anonymous counters when <paramref name="userId"/> is null.</summary>
    Task<IReadOnlyList<DayCounterItem>> GetByUserAsync(Guid? userId, CancellationToken cancellationToken = default);

    /// <summary>The user's primary counter, if any.</summary>
    Task<DayCounterItem?> GetPrimaryAsync(Guid? userId, CancellationToken cancellationToken = default);

    Task AddAsync(DayCounterItem item, CancellationToken cancellationToken = default);
    void Update(DayCounterItem item);
    void Remove(DayCounterItem item);
}

/// <summary>Persistence abstraction for <see cref="User"/>.</summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByExternalIdAsync(AuthProvider provider, string externalId, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    void Update(User user);
}

/// <summary>Persistence abstraction for <see cref="AppSettings"/>.</summary>
public interface IAppSettingsRepository
{
    Task<AppSettings?> GetByUserAsync(Guid? userId, CancellationToken cancellationToken = default);
    Task AddAsync(AppSettings settings, CancellationToken cancellationToken = default);
    void Update(AppSettings settings);
}

/// <summary>Commits changes tracked by the repositories as a single unit of work.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
