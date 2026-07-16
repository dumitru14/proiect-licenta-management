using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class TaskAttachmentConfiguration : IEntityTypeConfiguration<TaskAttachment>
{
    public void Configure(EntityTypeBuilder<TaskAttachment> builder)
    {
        builder.Property(a => a.NumeFisier).IsRequired().HasMaxLength(260);
        builder.Property(a => a.CaleStocare).IsRequired().HasMaxLength(500);
        builder.Property(a => a.TipContent).IsRequired().HasMaxLength(100);

        builder.HasOne(a => a.TaskItem)
            .WithMany(t => t.Atasamente)
            .HasForeignKey(a => a.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Utilizator)
            .WithMany()
            .HasForeignKey(a => a.IncarcatDe)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
