using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class AlertaConfiguration : IEntityTypeConfiguration<Alerta>
{
    public void Configure(EntityTypeBuilder<Alerta> builder)
    {
        builder.Property(a => a.Mesaj).IsRequired().HasMaxLength(500);

        builder.HasOne(a => a.Utilizator)
            .WithMany()
            .HasForeignKey(a => a.UtilizatorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Proiect)
            .WithMany()
            .HasForeignKey(a => a.ProiectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.TaskItem)
            .WithMany()
            .HasForeignKey(a => a.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
