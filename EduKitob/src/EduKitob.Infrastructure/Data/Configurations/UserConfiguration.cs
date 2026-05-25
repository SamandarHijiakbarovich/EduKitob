using EduKitob.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduKitob.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.FullName).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Phone).HasMaxLength(20).IsRequired();
        builder.HasIndex(e => e.Phone).IsUnique();
        builder.Property(e => e.Email).HasMaxLength(200);
        builder.HasIndex(e => e.Email);
        builder.Property(e => e.TelegramId).HasMaxLength(50);
        builder.HasIndex(e => e.TelegramId);

        builder.HasOne(e => e.Region)
            .WithMany(r => r.Users)
            .HasForeignKey(e => e.RegionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.RepetitorProfile)
            .WithOne(r => r.User)
            .HasForeignKey<Repetitor>(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.DillerProfile)
            .WithOne(d => d.User)
            .HasForeignKey<Diller>(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.NashriyotProfile)
            .WithOne(n => n.User)
            .HasForeignKey<Nashriyot>(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
