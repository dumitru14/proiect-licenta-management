using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.Property(t => t.Nume).IsRequired().HasMaxLength(100);
        builder.Property(t => t.Culoare).IsRequired().HasMaxLength(9);

        builder.HasIndex(t => new { t.TenantId, t.Nume }).IsUnique();
    }
}
