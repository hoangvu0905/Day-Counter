using Annum.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Annum.Infrastructure.Persistence.Configurations;

public sealed class DayCounterItemConfiguration : IEntityTypeConfiguration<DayCounterItem>
{
    public void Configure(EntityTypeBuilder<DayCounterItem> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Title).IsRequired().HasMaxLength(200);
        builder.Property(c => c.ColorHex).IsRequired().HasMaxLength(7);
        builder.Property(c => c.SyncStatus).HasConversion<int>();

        builder.HasIndex(c => c.UserId, "IX_DayCounters_UserId");

        // Enforce at most one primary counter per user via a filtered unique index.
        // NOTE: in SQLite, NULLs are distinct in unique indexes, so anonymous rows (UserId NULL)
        // are not constrained by this — the single-primary rule for anonymous data is enforced
        // by the app/service layer. Signed-in users (non-null UserId) are constrained here.
        // The filter SQL below is SQLite-compatible; other providers may need adjustment.
        builder.HasIndex(c => c.UserId, "UX_DayCounters_Primary")
            .IsUnique()
            .HasFilter("IsPrimary = 1");
    }
}
