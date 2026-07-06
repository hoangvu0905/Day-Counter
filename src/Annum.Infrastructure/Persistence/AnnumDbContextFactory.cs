using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Annum.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used only by the EF Core tools (`dotnet ef migrations`). It lets the
/// migration commands construct the context without a running host. Uses SQLite for design time;
/// the runtime provider is still chosen at the composition root.
/// </summary>
public sealed class AnnumDbContextFactory : IDesignTimeDbContextFactory<AnnumDbContext>
{
    public AnnumDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AnnumDbContext>()
            .UseSqlite("Data Source=annum.design.db")
            .Options;

        return new AnnumDbContext(options);
    }
}
