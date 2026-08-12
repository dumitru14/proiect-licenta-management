using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class EvenimentCalendarConfiguration : IEntityTypeConfiguration<EvenimentCalendar>
{
    public void Configure(EntityTypeBuilder<EvenimentCalendar> builder)
    {
        builder.Property(e => e.Titlu).IsRequired().HasMaxLength(300);

        builder.HasOne(e => e.Proiect)
            .WithMany(p => p.Evenimente)
            .HasForeignKey(e => e.ProiectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.GrupRecurentaId);
    }
}
