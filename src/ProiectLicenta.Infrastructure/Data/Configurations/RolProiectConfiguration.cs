using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

/// <summary>
/// RolProiect e tabela citită de Authorization Handler-ul custom (pasul 4) —
/// indexul unic (ProiectId, UtilizatorId) garantează un singur rol per utilizator per proiect.
/// </summary>
public class RolProiectConfiguration : IEntityTypeConfiguration<RolProiect>
{
    public void Configure(EntityTypeBuilder<RolProiect> builder)
    {
        builder.HasOne(r => r.Proiect)
            .WithMany(p => p.RoluriProiect)
            .HasForeignKey(r => r.ProiectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Utilizator)
            .WithMany()
            .HasForeignKey(r => r.UtilizatorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.ProiectId, r.UtilizatorId }).IsUnique();
    }
}
