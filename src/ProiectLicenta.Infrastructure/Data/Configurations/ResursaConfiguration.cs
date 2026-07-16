using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class ResursaConfiguration : IEntityTypeConfiguration<Resursa>
{
    public void Configure(EntityTypeBuilder<Resursa> builder)
    {
        builder.Property(r => r.Nume).IsRequired().HasMaxLength(200);
        builder.Property(r => r.UnitateMasura).IsRequired().HasMaxLength(30);
        builder.Property(r => r.CostPerUnitate).HasPrecision(18, 2);

        builder.HasOne(r => r.Utilizator)
            .WithMany()
            .HasForeignKey(r => r.UtilizatorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
