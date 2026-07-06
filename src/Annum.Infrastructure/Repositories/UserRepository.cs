using Annum.Core.Entities;
using Annum.Core.Enums;
using Annum.Core.Interfaces;
using Annum.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Annum.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly AnnumDbContext _db;

    public UserRepository(AnnumDbContext db) => _db = db;

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<User?> GetByExternalIdAsync(AuthProvider provider, string externalId, CancellationToken cancellationToken = default)
        => _db.Users.FirstOrDefaultAsync(u => u.AuthProvider == provider && u.ExternalId == externalId, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
        => await _db.Users.AddAsync(user, cancellationToken);

    public void Update(User user) => _db.Users.Update(user);
}
