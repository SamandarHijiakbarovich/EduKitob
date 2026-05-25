using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Tags("Recommendations")]
public class RecommendationsController(AppDbContext db) : BaseController
{
    /// <summary>Berilgan kitobga o'xshash kitoblar (bir xil kategoriyadan)</summary>
    [HttpGet("related/{bookId:guid}")]
    public async Task<IActionResult> Related(Guid bookId, [FromQuery] int count = 6, CancellationToken ct = default)
    {
        var book = await db.Books.FindAsync([bookId], ct);
        if (book is null) return NotFound();

        var related = await db.Books
            .Include(b => b.Nashriyot)
            .Include(b => b.Category)
            .Where(b => b.Id != bookId &&
                        b.IsAvailable &&
                        (b.CategoryId == book.CategoryId || b.NashriyotId == book.NashriyotId))
            .OrderByDescending(b => b.CategoryId == book.CategoryId ? 2 : 1)
            .ThenByDescending(b => b.Rating)
            .Take(count)
            .Select(b => new
            {
                b.Id, b.Title, b.Author, b.CoverImageUrl,
                b.Price, b.DiscountPrice,
                effectivePrice = b.DiscountPrice ?? b.Price,
                b.IsAvailable, b.StockQuantity, b.Slug,
                b.Rating, b.ReviewCount, b.IsFeatured,
                nashriyotName = b.Nashriyot.Name,
                categoryName = b.Category.Name,
            })
            .ToListAsync(ct);

        return Ok(related);
    }

    /// <summary>So'nggi ko'rilgan kitoblar (faqat avtorizatsiyalangan user)</summary>
    [Authorize]
    [HttpGet("recently-viewed")]
    public async Task<IActionResult> RecentlyViewed([FromQuery] int count = 8, CancellationToken ct = default)
    {
        var items = await db.RecentlyVieweds
            .Include(r => r.Book).ThenInclude(b => b.Nashriyot)
            .Include(r => r.Book).ThenInclude(b => b.Category)
            .Where(r => r.UserId == CurrentUserId && r.Book.IsAvailable)
            .OrderByDescending(r => r.ViewedAt)
            .Take(count)
            .Select(r => new
            {
                r.Book.Id, r.Book.Title, r.Book.Author, r.Book.CoverImageUrl,
                r.Book.Price, r.Book.DiscountPrice,
                effectivePrice = r.Book.DiscountPrice ?? r.Book.Price,
                r.Book.IsAvailable, r.Book.StockQuantity, r.Book.Slug,
                r.Book.Rating, r.Book.ReviewCount, r.Book.IsFeatured,
                nashriyotName = r.Book.Nashriyot.Name,
                categoryName = r.Book.Category.Name,
                r.ViewedAt
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    /// <summary>Kitobni ko'rilgan deb belgilash (faqat user kirgan bo'lsa saqlanadi)</summary>
    [Authorize]
    [HttpPost("track-view/{bookId:guid}")]
    public async Task<IActionResult> TrackView(Guid bookId, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([bookId], ct);
        if (book is null) return NotFound();

        var existing = await db.RecentlyVieweds
            .FirstOrDefaultAsync(r => r.UserId == CurrentUserId && r.BookId == bookId, ct);

        if (existing is not null)
        {
            existing.ViewedAt = DateTime.UtcNow;
        }
        else
        {
            db.RecentlyVieweds.Add(new RecentlyViewed
            {
                UserId = CurrentUserId,
                BookId = bookId,
                ViewedAt = DateTime.UtcNow
            });

            // Eski yozuvlarni o'chirib turamiz (faqat oxirgi 20 ta qoladi)
            var oldOnes = await db.RecentlyVieweds
                .Where(r => r.UserId == CurrentUserId)
                .OrderByDescending(r => r.ViewedAt)
                .Skip(20)
                .ToListAsync(ct);
            if (oldOnes.Any()) db.RecentlyVieweds.RemoveRange(oldOnes);
        }

        await db.SaveChangesAsync(ct);
        return Ok();
    }
}
