using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class TaskTagConfiguration : IEntityTypeConfiguration<TaskTag>
{
    public void Configure(EntityTypeBuilder<TaskTag> builder)
    {
        builder.HasOne(tt => tt.TaskItem)
            .WithMany(t => t.Etichete)
            .HasForeignKey(tt => tt.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(tt => tt.Tag)
            .WithMany(t => t.Taskuri)
            .HasForeignKey(tt => tt.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(tt => new { tt.TaskItemId, tt.TagId }).IsUnique();
    }
}
