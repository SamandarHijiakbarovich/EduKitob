using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Authorize(Roles = "Admin")]
[Tags("Audit")]
public class AuditController(AppDbContext db) : BaseController
{
    /// <summary>Activity log — filterlangan ro'yxat</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? action,
        [FromQuery] string? entityType,
        [FromQuery] Guid? userId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var query = db.AuditLogs
            .Include(a => a.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action.Contains(action));
        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(a => a.EntityType == entityType);
        if (userId.HasValue)
            query = query.Where(a => a.UserId == userId);
        if (fromDate.HasValue)
            query = query.Where(a => a.CreatedAt >= fromDate);
        if (toDate.HasValue)
            query = query.Where(a => a.CreatedAt <= toDate);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new
            {
                a.Id,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.Description,
                a.IpAddress,
                a.CreatedAt,
                UserName = a.User != null ? a.User.FullName : null,
                UserPhone = a.User != null ? a.User.Phone : null,
                UserRole = a.User != null ? a.User.Role.ToString() : null
            })
            .ToListAsync(ct);

        return Ok(new
        {
            items,
            totalCount = total,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling((double)total / pageSize)
        });
    }

    /// <summary>Bitta yozuv tafsiloti (OldValue/NewValue bilan)</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var log = await db.AuditLogs
            .Include(a => a.User)
            .Where(a => a.Id == id)
            .Select(a => new
            {
                a.Id,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.Description,
                a.OldValue,
                a.NewValue,
                a.IpAddress,
                a.UserAgent,
                a.CreatedAt,
                UserName = a.User != null ? a.User.FullName : null,
                UserPhone = a.User != null ? a.User.Phone : null,
                UserRole = a.User != null ? a.User.Role.ToString() : null
            })
            .FirstOrDefaultAsync(ct);

        if (log is null) return NotFound();
        return Ok(log);
    }

    /// <summary>Unique entity type'lar (filter dropdown uchun)</summary>
    [HttpGet("entity-types")]
    public async Task<IActionResult> GetEntityTypes(CancellationToken ct)
    {
        var types = await db.AuditLogs
            .Select(a => a.EntityType)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync(ct);
        return Ok(types);
    }

    /// <summary>Unique action'lar</summary>
    [HttpGet("actions")]
    public async Task<IActionResult> GetActions(CancellationToken ct)
    {
        var actions = await db.AuditLogs
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync(ct);
        return Ok(actions);
    }

    /// <summary>Statistika (oxirgi 24 soat / 7 kun)</summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var day = now.AddDays(-1);
        var week = now.AddDays(-7);

        return Ok(new
        {
            total = await db.AuditLogs.CountAsync(ct),
            last24h = await db.AuditLogs.CountAsync(a => a.CreatedAt >= day, ct),
            last7days = await db.AuditLogs.CountAsync(a => a.CreatedAt >= week, ct),
            byAction = await db.AuditLogs
                .Where(a => a.CreatedAt >= week)
                .GroupBy(a => a.Action)
                .Select(g => new { action = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .Take(10)
                .ToListAsync(ct),
        });
    }
}
