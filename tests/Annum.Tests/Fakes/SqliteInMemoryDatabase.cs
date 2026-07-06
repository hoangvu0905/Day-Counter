using Annum.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Annum.Tests.Fakes;

/// <summary>
/// An isolated SQLite in-memory database for repository/persistence tests. The connection is
/// kept open for the lifetime of the instance so the in-memory schema survives across multiple
/// <see cref="AnnumDbContext"/> instances (mimicking real cross-request persistence). Each test
/// constructs its own instance, so tests never share state or touch the dev/prod database.
/// </summary>
public sealed class SqliteInMemoryDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AnnumDbContext> _options;

    public SqliteInMemoryDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AnnumDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    /// <summary>A fresh context bound to the same in-memory connection.</summary>
    public AnnumDbContext CreateContext() => new(_options);

    public void Dispose() => _connection.Dispose();
}
