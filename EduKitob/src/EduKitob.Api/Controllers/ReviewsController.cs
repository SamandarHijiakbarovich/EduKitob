using System.ComponentModel.DataAnnotations;
using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Tags("Reviews")]
public class ReviewsController(AppDbContext db) : BaseController
{
    /// <summary>Kitobning sharhlari</summary>
    [HttpGet("book/{bookId:guid}")]
    public async Task<IActionResult> GetByBook(Guid bookId, CancellationToken ct)
    {
        var reviews = await db.Reviews
            .Include(r => r.User)
            .Where(r => r.BookId == bookId && r.IsApproved)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id, r.Rating, r.Comment, r.CreatedAt,
                userName = r.User.FullName
            })
            .ToListAsync(ct);

        var avg = reviews.Any() ? reviews.Average(r => r.Rating) : 0;
        return Ok(new { items = reviews, averageRating = Math.Round(avg, 1), count = reviews.Count });
    }

    /// <summary>Sharh qo'shish</summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReviewDto dto, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([dto.BookId], ct);
        if (book is null) return NotFound(new { error = "Kitob topilmadi" });

        // Foydalanuvchi shu kitobni sotib olganmi tekshirish (ixtiyoriy)
        var hasOrdered = await db.OrderItems
            .Include(i => i.Order)
            .AnyAsync(i => i.BookId == dto.BookId
                       && i.Order.UserId == CurrentUserId
                       && i.Order.Status == Domain.Enums.OrderStatus.Yetkazildi, ct);

        var existing = await db.Reviews
            .FirstOrDefaultAsync(r => r.BookId == dto.BookId && r.UserId == CurrentUserId, ct);
        if (existing is not null)
            return BadRequest(new { error = "Siz allaqachon sharh qoldirgansiz" });

        var review = new Review
        {
            BookId = dto.BookId,
            UserId = CurrentUserId,
            Rating = Math.Clamp(dto.Rating, 1, 5),
            Comment = dto.Comment,
            IsApproved = hasOrdered // sotib olgan bo'lsa avtomatik tasdiqlash
        };
        db.Reviews.Add(review);

        // Kitob reytingini yangilash
        await db.SaveChangesAsync(ct);
        var allReviews = await db.Reviews
            .Where(r => r.BookId == dto.BookId && r.IsApproved)
            .ToListAsync(ct);
        book.Rating = allReviews.Any() ? allReviews.Average(r => r.Rating) : 0;
        book.ReviewCount = allReviews.Count;
        await db.SaveChangesAsync(ct);

        return StatusCode(201, new { review.Id, review.Rating, review.IsApproved });
    }

    /// <summary>O'z sharhini o'chirish</summary>
    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (review is null) return NotFound();
        if (review.UserId != CurrentUserId && CurrentUserRole != "Admin") return Forbid();

        db.Reviews.Remove(review);
        await db.SaveChangesAsync(ct);
        return Ok();
    }
}

public record CreateReviewDto(
    [Required] Guid BookId,
    [Required, Range(1, 5)] int Rating,
    [MaxLength(1000)] string? Comment
);
