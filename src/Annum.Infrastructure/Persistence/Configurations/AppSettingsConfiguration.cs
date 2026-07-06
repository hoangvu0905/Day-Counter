using Annum.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Annum.Infrastructure.Persistence.Configurations;

public sealed class AppSettingsConfiguration : IEntityTypeConfiguration<AppSettings>
{
    public void Configure(EntityTypeBuilder<AppSettings> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Language).IsRequired().HasMaxLength(10);
        builder.Property(s => s.StartOfWeek).HasConversion<int>();

        // One settings row per user.
        builder.HasIndex(s => s.UserId).IsUnique();
    }
}
