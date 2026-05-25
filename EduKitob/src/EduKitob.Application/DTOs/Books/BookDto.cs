using System.ComponentModel.DataAnnotations;

namespace EduKitob.Application.DTOs.Books;

public record BookDto(
    Guid Id,
    string Title,
    string? Author,
    string? Description,
    string? CoverImageUrl,
    decimal Price,
    decimal? DiscountPrice,
    decimal EffectivePrice,
    int StockQuantity,
    bool IsAvailable,
    bool IsFeatured,
    string Slug,
    double Rating,
    int ReviewCount,
    int ViewCount,
    string NashriyotName,
    Guid NashriyotId,
    string CategoryName,
    Guid CategoryId,
    string? ISBN,
    int? PublishedYear,
    int? PageCount,
    List<string> ImageUrls,
    DateTime CreatedAt
);

public record BookListDto(
    Guid Id,
    string Title,
    string? Author,
    string? CoverImageUrl,
    decimal Price,
    decimal? DiscountPrice,
    decimal EffectivePrice,
    bool IsAvailable,
    int StockQuantity,
    string Slug,
    double Rating,
    int ReviewCount,
    string NashriyotName,
    string CategoryName,
    bool IsFeatured
);

public record CreateBookDto(
    [Required, MaxLength(500)] string Title,
    string? Author,
    string? Description,
    string? CoverImageUrl,
    string? ISBN,
    int? PublishedYear,
    int? PageCount,
    [Required, Range(0, double.MaxValue)] decimal Price,
    decimal? DiscountPrice,
    [Required, Range(0, int.MaxValue)] int StockQuantity,
    [Required] Guid NashriyotId,
    [Required] Guid CategoryId
);

public record UpdateBookDto(
    string? Title,
    string? Author,
    string? Description,
    string? CoverImageUrl,
    string? ISBN,
    int? PublishedYear,
    int? PageCount,
    decimal? Price,
    decimal? DiscountPrice,
    int? StockQuantity,
    bool? IsAvailable,
    bool? IsFeatured,
    Guid? CategoryId
);

public record BookFilterDto(
    string? Search = null,
    Guid? CategoryId = null,
    Guid? NashriyotId = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool? IsAvailable = null,
    bool? IsFeatured = null,
    string SortBy = "createdAt",
    bool SortDesc = true,
    int Page = 1,
    int PageSize = 20
);
