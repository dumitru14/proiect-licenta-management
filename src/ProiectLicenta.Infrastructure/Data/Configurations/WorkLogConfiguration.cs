using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class WorkLogConfiguration : IEntityTypeConfiguration<WorkLog>
{
    public void Configure(EntityTypeBuilder<WorkLog> builder)
    {
        builder.Property(w => w.OreLucrate).HasPrecision(9, 2);

        builder.HasOne(w => w.TaskItem)
            .WithMany(t => t.WorkLogs)
            .HasForeignKey(w => w.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(w => w.Utilizator)
            .WithMany()
            .HasForeignKey(w => w.UtilizatorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
