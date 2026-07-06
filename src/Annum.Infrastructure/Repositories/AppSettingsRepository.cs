using Annum.Core.Entities;
using Annum.Core.Interfaces;
using Annum.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Annum.Infrastructure.Repositories;

public sealed class AppSettingsRepository : IAppSettingsRepository
{
    private readonly AnnumDbContext _db;

    public AppSettingsRepository(AnnumDbContext db) => _db = db;

    public Task<AppSettings?> GetByUserAsync(Guid? userId, CancellationToken cancellationToken = default)
        => _db.AppSettings.FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

    public async Task AddAsync(AppSettings settings, CancellationToken cancellationToken = default)
        => await _db.AppSettings.AddAsync(settings, cancellationToken);

    public void Update(AppSettings settings) => _db.AppSettings.Update(settings);
}
