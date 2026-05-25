using EduKitob.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduKitob.Infrastructure.Data.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Title).HasMaxLength(500).IsRequired();
        builder.Property(e => e.Author).HasMaxLength(300);
        builder.Property(e => e.Price).HasPrecision(18, 2);
        builder.Property(e => e.DiscountPrice).HasPrecision(18, 2);
        builder.Property(e => e.Slug).HasMaxLength(600).IsRequired();
        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.Title);
        builder.HasIndex(e => e.NashriyotId);
        builder.HasIndex(e => e.CategoryId);

        builder.HasOne(e => e.Nashriyot)
            .WithMany(n => n.Books)
            .HasForeignKey(e => e.NashriyotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Books)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
