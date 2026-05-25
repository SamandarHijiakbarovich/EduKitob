using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Authorize]
[Tags("Wishlist")]
public class WishlistController(AppDbContext db) : BaseController
{
    /// <summary>Mening sevimli kitoblarim</summary>
    [HttpGet]
    public async Task<IActionResult> GetMyWishlist(CancellationToken ct)
    {
        var items = await db.WishlistItems
            .Include(w => w.Book).ThenInclude(b => b.Nashriyot)
            .Include(w => w.Book).ThenInclude(b => b.Category)
            .Where(w => w.UserId == CurrentUserId)
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => new
            {
                w.Id,
                w.BookId,
                book = new
                {
                    w.Book.Id, w.Book.Title, w.Book.Author, w.Book.CoverImageUrl,
                    w.Book.Price, w.Book.DiscountPrice,
                    effectivePrice = w.Book.DiscountPrice ?? w.Book.Price,
                    w.Book.IsAvailable, w.Book.StockQuantity, w.Book.Slug,
                    w.Book.Rating, w.Book.ReviewCount, w.Book.IsFeatured,
                    nashriyotName = w.Book.Nashriyot.Name,
                    categoryName = w.Book.Category.Name,
                },
                w.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(new { items, totalCount = items.Count });
    }

    /// <summary>Sevimliga qo'shish/o'chirish (toggle)</summary>
    [HttpPost("toggle/{bookId:guid}")]
    public async Task<IActionResult> Toggle(Guid bookId, CancellationToken ct)
    {
        var existing = await db.WishlistItems
            .FirstOrDefaultAsync(w => w.UserId == CurrentUserId && w.BookId == bookId, ct);

        if (existing is not null)
        {
            db.WishlistItems.Remove(existing);
            await db.SaveChangesAsync(ct);
            return Ok(new { isFavorite = false, message = "Sevimlilardan olib tashlandi" });
        }

        var book = await db.Books.FindAsync([bookId], ct);
        if (book is null) return NotFound(new { error = "Kitob topilmadi" });

        db.WishlistItems.Add(new WishlistItem { UserId = CurrentUserId, BookId = bookId });
        await db.SaveChangesAsync(ct);
        return Ok(new { isFavorite = true, message = "Sevimlilarga qo'shildi" });
    }

    /// <summary>Tekshirish: ushbu kitob sevimlilardami?</summary>
    [HttpGet("check/{bookId:guid}")]
    public async Task<IActionResult> Check(Guid bookId, CancellationToken ct)
    {
        var exists = await db.WishlistItems
            .AnyAsync(w => w.UserId == CurrentUserId && w.BookId == bookId, ct);
        return Ok(new { isFavorite = exists });
    }

    /// <summary>Sevimlilar sonini olish</summary>
    [HttpGet("count")]
    public async Task<IActionResult> Count(CancellationToken ct)
    {
        var count = await db.WishlistItems.CountAsync(w => w.UserId == CurrentUserId, ct);
        return Ok(new { count });
    }
}
