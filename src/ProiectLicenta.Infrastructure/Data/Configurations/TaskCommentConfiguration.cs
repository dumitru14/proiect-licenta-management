using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.Property(c => c.Continut).IsRequired().HasMaxLength(2000);

        builder.HasOne(c => c.TaskItem)
            .WithMany(t => t.Comentarii)
            .HasForeignKey(c => c.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Utilizator)
            .WithMany()
            .HasForeignKey(c => c.UtilizatorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
