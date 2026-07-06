using Annum.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Annum.Infrastructure.Persistence;

/// <summary>EF Core database context for Annum. Provider is chosen at the composition root.</summary>
public class AnnumDbContext : DbContext
{
    public AnnumDbContext(DbContextOptions<AnnumDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<DayCounterItem> DayCounters => Set<DayCounterItem>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Apply every IEntityTypeConfiguration in this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AnnumDbContext).Assembly);
    }
}
