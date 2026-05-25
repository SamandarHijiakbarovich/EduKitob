using EduKitob.Domain.Common;
using EduKitob.Domain.Enums;

namespace EduKitob.Domain.Entities;

public class Book : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Author { get; set; }
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? ISBN { get; set; }
    public int? PublishedYear { get; set; }
    public int? PageCount { get; set; }
    public string? Language { get; set; } = "uz";

    public decimal Price { get; set; }
    public decimal? DiscountPrice { get; set; }
    public int StockQuantity { get; set; } = 0;
    public bool IsAvailable { get; set; } = true;
    public bool IsFeatured { get; set; } = false;

    public Guid NashriyotId { get; set; }
    public Nashriyot Nashriyot { get; set; } = null!;

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public string Slug { get; set; } = string.Empty;
    public int ViewCount { get; set; } = 0;
    public double Rating { get; set; } = 0;
    public int ReviewCount { get; set; } = 0;

    public ICollection<OrderItem> OrderItems { get; set; } = [];
    public ICollection<BookImage> Images { get; set; } = [];
    public ICollection<Review> Reviews { get; set; } = [];
}
