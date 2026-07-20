using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data.Configurations;

public class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> builder)
    {
        builder.Property(i => i.Email).IsRequired().HasMaxLength(256);
        builder.Property(i => i.Prenume).IsRequired().HasMaxLength(100);
        builder.Property(i => i.Nume).IsRequired().HasMaxLength(100);
        builder.Property(i => i.RolGlobal).IsRequired().HasMaxLength(50);
        builder.Property(i => i.Token).IsRequired().HasMaxLength(64);
        builder.HasIndex(i => i.Token).IsUnique();

        builder.HasOne(i => i.Tenant)
            .WithMany()
            .HasForeignKey(i => i.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Proiect)
            .WithMany()
            .HasForeignKey(i => i.ProiectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
