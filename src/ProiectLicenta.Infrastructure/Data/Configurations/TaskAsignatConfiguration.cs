using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class TaskAsignatConfiguration : IEntityTypeConfiguration<TaskAsignat>
{
    public void Configure(EntityTypeBuilder<TaskAsignat> builder)
    {
        builder.HasOne(a => a.TaskItem)
            .WithMany(t => t.Asignati)
            .HasForeignKey(a => a.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Utilizator)
            .WithMany()
            .HasForeignKey(a => a.UtilizatorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.TaskItemId, a.UtilizatorId }).IsUnique();
    }
}
