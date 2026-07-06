using Annum.Core.Entities;
using Annum.Core.Interfaces;
using Annum.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Annum.Infrastructure.Repositories;

public sealed class DayCounterRepository : IDayCounterRepository
{
    private readonly AnnumDbContext _db;

    public DayCounterRepository(AnnumDbContext db) => _db = db;

    public Task<DayCounterItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.DayCounters.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<DayCounterItem>> GetByUserAsync(Guid? userId, CancellationToken cancellationToken = default)
        => await _db.DayCounters.Where(c => c.UserId == userId).ToListAsync(cancellationToken);

    public Task<DayCounterItem?> GetPrimaryAsync(Guid? userId, CancellationToken cancellationToken = default)
        => _db.DayCounters.FirstOrDefaultAsync(c => c.UserId == userId && c.IsPrimary, cancellationToken);

    public async Task AddAsync(DayCounterItem item, CancellationToken cancellationToken = default)
        => await _db.DayCounters.AddAsync(item, cancellationToken);

    public void Update(DayCounterItem item) => _db.DayCounters.Update(item);

    public void Remove(DayCounterItem item) => _db.DayCounters.Remove(item);
}
