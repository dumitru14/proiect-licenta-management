using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class ProiectConfiguration : IEntityTypeConfiguration<Proiect>
{
    public void Configure(EntityTypeBuilder<Proiect> builder)
    {
        builder.Property(p => p.Nume).IsRequired().HasMaxLength(200);
        builder.Property(p => p.BugetPlanificat).HasPrecision(18, 2);

        builder.HasOne(p => p.Tenant)
            .WithMany(t => t.Proiecte)
            .HasForeignKey(p => p.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
