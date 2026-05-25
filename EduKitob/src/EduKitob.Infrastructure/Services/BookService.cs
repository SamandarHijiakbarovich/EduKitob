using EduKitob.Application.Common;
using EduKitob.Application.DTOs.Books;
using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Infrastructure.Services;

public class BookService(AppDbContext db, IAuditService audit) : IBookService
{
    public async Task<Result<PagedResult<BookListDto>>> GetBooksAsync(BookFilterDto filter, CancellationToken ct = default)
    {
        var query = db.Books
            .Include(b => b.Nashriyot)
            .Include(b => b.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(b => b.Title.Contains(filter.Search) ||
                                     (b.Author != null && b.Author.Contains(filter.Search)));

        if (filter.CategoryId.HasValue)
            query = query.Where(b => b.CategoryId == filter.CategoryId);

        if (filter.NashriyotId.HasValue)
            query = query.Where(b => b.NashriyotId == filter.NashriyotId);

        if (filter.MinPrice.HasValue)
            query = query.Where(b => b.Price >= filter.MinPrice);

        if (filter.MaxPrice.HasValue)
            query = query.Where(b => b.Price <= filter.MaxPrice);

        if (filter.IsAvailable.HasValue)
            query = query.Where(b => b.IsAvailable == filter.IsAvailable);

        if (filter.IsFeatured.HasValue)
            query = query.Where(b => b.IsFeatured == filter.IsFeatured);

        query = filter.SortBy.ToLower() switch
        {
            "price" => filter.SortDesc ? query.OrderByDescending(b => b.Price) : query.OrderBy(b => b.Price),
            "title" => filter.SortDesc ? query.OrderByDescending(b => b.Title) : query.OrderBy(b => b.Title),
            "rating" => filter.SortDesc ? query.OrderByDescending(b => b.Rating) : query.OrderBy(b => b.Rating),
            "views" => filter.SortDesc ? query.OrderByDescending(b => b.ViewCount) : query.OrderBy(b => b.ViewCount),
            _ => filter.SortDesc ? query.OrderByDescending(b => b.CreatedAt) : query.OrderBy(b => b.CreatedAt)
        };

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(b => ToListDto(b))
            .ToListAsync(ct);

        return Result<PagedResult<BookListDto>>.Success(new PagedResult<BookListDto>
        {
            Items = items,
            TotalCount = total,
            Page = filter.Page,
            PageSize = filter.PageSize
        });
    }

    public async Task<Result<BookDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var book = await GetBookQuery().FirstOrDefaultAsync(b => b.Id == id, ct);
        if (book is null) return Result<BookDto>.NotFound("Kitob topilmadi");

        book.ViewCount++;
        await db.SaveChangesAsync(ct);
        return Result<BookDto>.Success(ToDto(book));
    }

    public async Task<Result<BookDto>> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var book = await GetBookQuery().FirstOrDefaultAsync(b => b.Slug == slug, ct);
        if (book is null) return Result<BookDto>.NotFound("Kitob topilmadi");

        book.ViewCount++;
        await db.SaveChangesAsync(ct);
        return Result<BookDto>.Success(ToDto(book));
    }

    public async Task<Result<BookDto>> CreateAsync(CreateBookDto dto, CancellationToken ct = default)
    {
        var slug = GenerateSlug(dto.Title);
        var existingSlug = await db.Books.AnyAsync(b => b.Slug == slug, ct);
        if (existingSlug) slug = $"{slug}-{Guid.NewGuid().ToString()[..8]}";

        var nashriyot = await db.Nashriyotlar.FindAsync([dto.NashriyotId], ct);
        if (nashriyot is null) return Result<BookDto>.NotFound("Nashriyot topilmadi");

        var category = await db.Categories.FindAsync([dto.CategoryId], ct);
        if (category is null) return Result<BookDto>.NotFound("Kategoriya topilmadi");

        var book = new Book
        {
            Title = dto.Title,
            Author = dto.Author,
            Description = dto.Description,
            CoverImageUrl = dto.CoverImageUrl,
            ISBN = dto.ISBN,
            PublishedYear = dto.PublishedYear,
            PageCount = dto.PageCount,
            Price = dto.Price,
            DiscountPrice = dto.DiscountPrice,
            StockQuantity = dto.StockQuantity,
            NashriyotId = dto.NashriyotId,
            CategoryId = dto.CategoryId,
            Slug = slug,
        };

        db.Books.Add(book);
        await db.SaveChangesAsync(ct);

        await audit.LogAsync("BookCreated", "Book", book.Id,
            $"Yangi kitob qo'shildi: {book.Title}",
            newValue: new { book.Title, book.Price, book.StockQuantity }, ct: ct);

        var created = await GetBookQuery().FirstAsync(b => b.Id == book.Id, ct);
        return Result<BookDto>.Created(ToDto(created));
    }

    public async Task<Result<BookDto>> UpdateAsync(Guid id, UpdateBookDto dto, CancellationToken ct = default)
    {
        var book = await GetBookQuery().FirstOrDefaultAsync(b => b.Id == id, ct);
        if (book is null) return Result<BookDto>.NotFound("Kitob topilmadi");

        if (dto.Title is not null) book.Title = dto.Title;
        if (dto.Author is not null) book.Author = dto.Author;
        if (dto.Description is not null) book.Description = dto.Description;
        if (dto.CoverImageUrl is not null) book.CoverImageUrl = dto.CoverImageUrl;
        if (dto.ISBN is not null) book.ISBN = dto.ISBN;
        if (dto.PublishedYear.HasValue) book.PublishedYear = dto.PublishedYear;
        if (dto.PageCount.HasValue) book.PageCount = dto.PageCount;
        if (dto.Price.HasValue) book.Price = dto.Price.Value;
        if (dto.DiscountPrice.HasValue) book.DiscountPrice = dto.DiscountPrice;
        if (dto.StockQuantity.HasValue) book.StockQuantity = dto.StockQuantity.Value;
        if (dto.IsAvailable.HasValue) book.IsAvailable = dto.IsAvailable.Value;
        if (dto.IsFeatured.HasValue) book.IsFeatured = dto.IsFeatured.Value;
        if (dto.CategoryId.HasValue) book.CategoryId = dto.CategoryId.Value;

        await db.SaveChangesAsync(ct);
        await audit.LogAsync("BookUpdated", "Book", book.Id,
            $"Kitob tahrirlandi: {book.Title}", newValue: dto, ct: ct);
        return Result<BookDto>.Success(ToDto(book));
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return Result<bool>.NotFound("Kitob topilmadi");

        book.IsDeleted = true;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync("BookDeleted", "Book", book.Id, $"Kitob o'chirildi: {book.Title}", ct: ct);
        return Result<bool>.Success(true);
    }

    public async Task<Result<List<BookListDto>>> GetFeaturedAsync(int count = 10, CancellationToken ct = default)
    {
        var books = await db.Books
            .Include(b => b.Nashriyot)
            .Include(b => b.Category)
            .Where(b => b.IsFeatured && b.IsAvailable)
            .OrderByDescending(b => b.Rating)
            .Take(count)
            .Select(b => ToListDto(b))
            .ToListAsync(ct);

        return Result<List<BookListDto>>.Success(books);
    }

    public async Task<Result<List<BookListDto>>> GetByNashriyotAsync(Guid nashriyotId, CancellationToken ct = default)
    {
        var books = await db.Books
            .Include(b => b.Nashriyot)
            .Include(b => b.Category)
            .Where(b => b.NashriyotId == nashriyotId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => ToListDto(b))
            .ToListAsync(ct);

        return Result<List<BookListDto>>.Success(books);
    }

    public async Task<Result<List<BookListDto>>> SearchAsync(string query, CancellationToken ct = default)
    {
        var books = await db.Books
            .Include(b => b.Nashriyot)
            .Include(b => b.Category)
            .Where(b => b.Title.Contains(query) ||
                        (b.Author != null && b.Author.Contains(query)) ||
                        (b.ISBN != null && b.ISBN == query))
            .OrderByDescending(b => b.Rating)
            .Take(50)
            .Select(b => ToListDto(b))
            .ToListAsync(ct);

        return Result<List<BookListDto>>.Success(books);
    }

    private IQueryable<Book> GetBookQuery()
        => db.Books
            .Include(b => b.Nashriyot)
            .Include(b => b.Category)
            .Include(b => b.Images);

    private static string GenerateSlug(string title)
    {
        var slug = title.ToLower()
            .Replace("'", "").Replace("ʼ", "")
            .Replace(" ", "-")
            .Replace("ğ", "g").Replace("ü", "u")
            .Replace("ş", "s").Replace("ı", "i")
            .Replace("ö", "o").Replace("ç", "c");
        return new string(slug.Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray())
            .Trim('-');
    }

    private static BookListDto ToListDto(Book b) => new(
        b.Id, b.Title, b.Author, b.CoverImageUrl,
        b.Price, b.DiscountPrice, b.DiscountPrice ?? b.Price,
        b.IsAvailable, b.StockQuantity, b.Slug,
        b.Rating, b.ReviewCount,
        b.Nashriyot?.Name ?? "", b.Category?.Name ?? "", b.IsFeatured
    );

    private static BookDto ToDto(Book b) => new(
        b.Id, b.Title, b.Author, b.Description, b.CoverImageUrl,
        b.Price, b.DiscountPrice, b.DiscountPrice ?? b.Price,
        b.StockQuantity, b.IsAvailable, b.IsFeatured,
        b.Slug, b.Rating, b.ReviewCount, b.ViewCount,
        b.Nashriyot?.Name ?? "", b.NashriyotId,
        b.Category?.Name ?? "", b.CategoryId,
        b.ISBN, b.PublishedYear, b.PageCount,
        b.Images?.Select(i => i.ImageUrl).ToList() ?? [],
        b.CreatedAt
    );
}
