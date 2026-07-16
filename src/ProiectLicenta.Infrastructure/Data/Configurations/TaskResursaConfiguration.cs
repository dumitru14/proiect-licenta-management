using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class TaskResursaConfiguration : IEntityTypeConfiguration<TaskResursa>
{
    public void Configure(EntityTypeBuilder<TaskResursa> builder)
    {
        builder.Property(tr => tr.CantitateAlocata).HasPrecision(18, 2);
        builder.Property(tr => tr.CostEstimat).HasPrecision(18, 2);

        builder.HasOne(tr => tr.TaskItem)
            .WithMany(t => t.ResurseAlocate)
            .HasForeignKey(tr => tr.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(tr => tr.Resursa)
            .WithMany(r => r.Alocari)
            .HasForeignKey(tr => tr.ResursaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(tr => new { tr.TaskItemId, tr.ResursaId }).IsUnique();
    }
}
