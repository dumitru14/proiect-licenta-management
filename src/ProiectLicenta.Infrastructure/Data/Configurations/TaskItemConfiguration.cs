using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.Property(t => t.Titlu).IsRequired().HasMaxLength(300);
        builder.Property(t => t.OreEstimate).HasPrecision(9, 2);

        builder.HasOne(t => t.Proiect)
            .WithMany(p => p.Taskuri)
            .HasForeignKey(t => t.ProiectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.ParentTask)
            .WithMany(t => t.Subtaskuri)
            .HasForeignKey(t => t.ParentTaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.AsignatUtilizator)
            .WithMany()
            .HasForeignKey(t => t.AsignatUtilizatorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
