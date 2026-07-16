using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class TaskDependencyConfiguration : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(EntityTypeBuilder<TaskDependency> builder)
    {
        builder.HasOne(d => d.PredecesorTask)
            .WithMany(t => t.DependenteCaPredecesor)
            .HasForeignKey(d => d.PredecesorTaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.SuccesorTask)
            .WithMany(t => t.DependenteCaSuccesor)
            .HasForeignKey(d => d.SuccesorTaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.PredecesorTaskId, d.SuccesorTaskId }).IsUnique();
    }
}
