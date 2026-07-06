using Annum.Core.Interfaces;
using Annum.Infrastructure.Persistence;

namespace Annum.Infrastructure.Repositories;

/// <summary>Commits repository changes via the shared <see cref="AnnumDbContext"/>.</summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AnnumDbContext _db;

    public EfUnitOfWork(AnnumDbContext db) => _db = db;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _db.SaveChangesAsync(cancellationToken);
}
