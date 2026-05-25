using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Authorize]
[Tags("Notifications")]
public class NotificationsController(AppDbContext db) : BaseController
{
    /// <summary>Mening bildirishnomalarim</summary>
    [HttpGet]
    public async Task<IActionResult> GetMy(
        [FromQuery] bool? unreadOnly = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.Notifications.Where(n => n.UserId == CurrentUserId);
        if (unreadOnly == true) query = query.Where(n => !n.IsRead);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new
            {
                n.Id, n.Title, n.Message, n.Type, n.IsRead,
                n.ActionUrl, n.CreatedAt
            })
            .ToListAsync(ct);

        var unreadCount = await db.Notifications
            .CountAsync(n => n.UserId == CurrentUserId && !n.IsRead, ct);

        return Ok(new { items, totalCount = total, unreadCount, page, pageSize });
    }

    /// <summary>O'qilgan deb belgilash</summary>
    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken ct)
    {
        var n = await db.Notifications
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == CurrentUserId, ct);
        if (n is null) return NotFound();

        n.IsRead = true;
        n.ReadAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok();
    }

    /// <summary>Barchasini o'qilgan deb belgilash</summary>
    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken ct)
    {
        await db.Notifications
            .Where(n => n.UserId == CurrentUserId && !n.IsRead)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, DateTime.UtcNow), ct);
        return Ok();
    }

    /// <summary>O'qilmagan soni</summary>
    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
    {
        var count = await db.Notifications
            .CountAsync(n => n.UserId == CurrentUserId && !n.IsRead, ct);
        return Ok(new { count });
    }
}
