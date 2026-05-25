using EduKitob.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduKitob.Infrastructure.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.Action).HasMaxLength(100).IsRequired();
        b.Property(e => e.EntityType).HasMaxLength(50).IsRequired();
        b.Property(e => e.Description).HasMaxLength(500);
        b.Property(e => e.OldValue).HasColumnType("nvarchar(max)");
        b.Property(e => e.NewValue).HasColumnType("nvarchar(max)");
        b.Property(e => e.IpAddress).HasMaxLength(45);
        b.Property(e => e.UserAgent).HasMaxLength(500);

        b.HasIndex(e => e.CreatedAt);
        b.HasIndex(e => e.UserId);
        b.HasIndex(e => e.EntityType);
        b.HasIndex(e => new { e.EntityType, e.EntityId });

        b.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
