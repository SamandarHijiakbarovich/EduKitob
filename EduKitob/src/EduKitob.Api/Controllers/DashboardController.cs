using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Authorize(Roles = "Admin")]
[Tags("Dashboard")]
public class DashboardController(AppDbContext db) : BaseController
{
    /// <summary>Umumiy statistika</summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var stats = new
        {
            users = new
            {
                total = await db.Users.CountAsync(ct),
                repetitorlar = await db.Users.CountAsync(u => u.Role == UserRole.Repetitor, ct),
                dillerlar = await db.Users.CountAsync(u => u.Role == UserRole.Diller, ct),
                nashriyotlar = await db.Users.CountAsync(u => u.Role == UserRole.Nashriyot, ct),
                newToday = await db.Users.CountAsync(u => u.CreatedAt >= today, ct),
            },
            books = new
            {
                total = await db.Books.CountAsync(ct),
                available = await db.Books.CountAsync(b => b.IsAvailable, ct),
                outOfStock = await db.Books.CountAsync(b => b.StockQuantity == 0, ct),
            },
            orders = new
            {
                total = await db.Orders.CountAsync(ct),
                today = await db.Orders.CountAsync(o => o.CreatedAt >= today, ct),
                thisMonth = await db.Orders.CountAsync(o => o.CreatedAt >= monthStart, ct),
                pending = await db.Orders.CountAsync(o => o.Status == OrderStatus.Yangi, ct),
                delivered = await db.Orders.CountAsync(o => o.Status == OrderStatus.Yetkazildi, ct),
            },
            revenue = new
            {
                today = await db.Orders
                    .Where(o => o.CreatedAt >= today && o.Status != OrderStatus.Bekor_qilindi)
                    .SumAsync(o => o.TotalAmount, ct),
                thisMonth = await db.Orders
                    .Where(o => o.CreatedAt >= monthStart && o.Status != OrderStatus.Bekor_qilindi)
                    .SumAsync(o => o.TotalAmount, ct),
                total = await db.Orders
                    .Where(o => o.Status != OrderStatus.Bekor_qilindi)
                    .SumAsync(o => o.TotalAmount, ct),
            }
        };

        return Ok(stats);
    }

    /// <summary>Oylik daromad grafigi (so'nggi 12 oy)</summary>
    [HttpGet("revenue-chart")]
    public async Task<IActionResult> RevenueChart(CancellationToken ct)
    {
        var twelveMonthsAgo = DateTime.UtcNow.AddMonths(-12);

        var data = await db.Orders
            .Where(o => o.CreatedAt >= twelveMonthsAgo && o.Status != OrderStatus.Bekor_qilindi)
            .GroupBy(o => new { o.CreatedAt.Year, o.CreatedAt.Month })
            .Select(g => new
            {
                year = g.Key.Year,
                month = g.Key.Month,
                orderCount = g.Count(),
                revenue = g.Sum(o => o.TotalAmount)
            })
            .OrderBy(x => x.year).ThenBy(x => x.month)
            .ToListAsync(ct);

        return Ok(data);
    }

    /// <summary>Eng ko'p sotilgan kitoblar (top 10)</summary>
    [HttpGet("top-books")]
    public async Task<IActionResult> TopBooks([FromQuery] int count = 10, CancellationToken ct = default)
    {
        var top = await db.OrderItems
            .Include(i => i.Book).ThenInclude(b => b.Nashriyot)
            .GroupBy(i => i.BookId)
            .Select(g => new
            {
                bookId = g.Key,
                title = g.First().Book.Title,
                nashriyot = g.First().Book.Nashriyot!.Name,
                soldCount = g.Sum(i => i.Quantity),
                revenue = g.Sum(i => i.TotalPrice)
            })
            .OrderByDescending(x => x.soldCount)
            .Take(count)
            .ToListAsync(ct);

        return Ok(top);
    }

    /// <summary>Viloyat bo'yicha buyurtmalar</summary>
    [HttpGet("orders-by-region")]
    public async Task<IActionResult> OrdersByRegion(CancellationToken ct)
    {
        var data = await db.Orders
            .Include(o => o.User).ThenInclude(u => u.Region)
            .Where(o => o.User.RegionId != null)
            .GroupBy(o => o.User.Region!.Name)
            .Select(g => new
            {
                region = g.Key,
                orderCount = g.Count(),
                revenue = g.Where(o => o.Status != OrderStatus.Bekor_qilindi).Sum(o => o.TotalAmount)
            })
            .OrderByDescending(x => x.orderCount)
            .ToListAsync(ct);

        return Ok(data);
    }

    /// <summary>Eng faol repetitorlar</summary>
    [HttpGet("top-repetitorlar")]
    public async Task<IActionResult> TopRepetitorlar([FromQuery] int count = 10, CancellationToken ct = default)
    {
        var top = await db.Orders
            .Where(o => o.Status != OrderStatus.Bekor_qilindi)
            .GroupBy(o => o.UserId)
            .Select(g => new
            {
                userId = g.Key,
                fullName = g.First().User.FullName,
                phone = g.First().User.Phone,
                orderCount = g.Count(),
                totalSpent = g.Sum(o => o.TotalAmount)
            })
            .OrderByDescending(x => x.totalSpent)
            .Take(count)
            .ToListAsync(ct);

        return Ok(top);
    }
}
