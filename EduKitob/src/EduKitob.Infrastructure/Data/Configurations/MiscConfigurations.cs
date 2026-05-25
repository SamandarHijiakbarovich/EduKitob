using EduKitob.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduKitob.Infrastructure.Data.Configurations;

public class DillerConfiguration : IEntityTypeConfiguration<Diller>
{
    public void Configure(EntityTypeBuilder<Diller> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.BusinessName).HasMaxLength(300).IsRequired();
        b.Property(e => e.CommissionRate).HasPrecision(18, 2);

        b.HasOne(e => e.Region)
            .WithMany(r => r.Dillerlar)
            .HasForeignKey(e => e.RegionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.UnitPrice).HasPrecision(18, 2);
        b.Property(e => e.TotalPrice).HasPrecision(18, 2);

        b.HasOne(e => e.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(e => e.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(e => e.Book)
            .WithMany(book => book.OrderItems)
            .HasForeignKey(e => e.BookId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.Name).HasMaxLength(200).IsRequired();
        b.Property(e => e.Slug).HasMaxLength(250).IsRequired();
        b.HasIndex(e => e.Slug).IsUnique();

        b.HasOne(e => e.Parent)
            .WithMany(p => p.Children)
            .HasForeignKey(e => e.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RegionConfiguration : IEntityTypeConfiguration<Region>
{
    public void Configure(EntityTypeBuilder<Region> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.Name).HasMaxLength(100).IsRequired();
        b.Property(e => e.NameUz).HasMaxLength(150).IsRequired();
        b.Property(e => e.Code).HasMaxLength(10);
    }
}

public class NashriyotConfiguration : IEntityTypeConfiguration<Nashriyot>
{
    public void Configure(EntityTypeBuilder<Nashriyot> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.Name).HasMaxLength(200).IsRequired();
        b.HasIndex(e => e.Name);
    }
}

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> b)
    {
        b.HasKey(e => e.Id);
        b.HasIndex(e => e.UserId).IsUnique();

        b.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> b)
    {
        b.HasKey(e => e.Id);

        b.HasOne(e => e.Cart)
            .WithMany(c => c.Items)
            .HasForeignKey(e => e.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(e => e.Book)
            .WithMany()
            .HasForeignKey(e => e.BookId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.Title).HasMaxLength(300).IsRequired();
        b.HasIndex(e => new { e.UserId, e.IsRead });

        b.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
