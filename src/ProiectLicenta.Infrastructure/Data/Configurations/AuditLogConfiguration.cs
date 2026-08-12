using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(a => a.EntitateTip).IsRequired().HasMaxLength(200);

        builder.HasOne(a => a.Utilizator)
            .WithMany()
            .HasForeignKey(a => a.UtilizatorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Fără FK către Proiecte: un audit log trebuie să rămână lizibil chiar dacă
        // proiectul e ulterior șters — doar un index simplu, pentru filtrarea rapidă
        // a istoricului unui proiect (vezi AuditLogDto.ProiectId).
        builder.HasIndex(a => a.ProiectId);
    }
}
