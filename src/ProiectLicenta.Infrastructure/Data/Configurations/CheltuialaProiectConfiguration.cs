using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class CheltuialaProiectConfiguration : IEntityTypeConfiguration<CheltuialaProiect>
{
    public void Configure(EntityTypeBuilder<CheltuialaProiect> builder)
    {
        builder.Property(c => c.Descriere).IsRequired().HasMaxLength(300);
        builder.Property(c => c.Suma).HasPrecision(18, 2);

        builder.HasOne(c => c.Proiect)
            .WithMany(p => p.Cheltuieli)
            .HasForeignKey(c => c.ProiectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.TaskItem)
            .WithMany()
            .HasForeignKey(c => c.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
