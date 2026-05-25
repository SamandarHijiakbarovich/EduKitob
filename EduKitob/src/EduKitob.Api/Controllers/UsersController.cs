using EduKitob.Application.DTOs.Auth;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Authorize]
[Tags("Users")]
public class UsersController(AppDbContext db) : BaseController
{
    /// <summary>O'z profilini ko'rish</summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var user = await db.Users
            .Include(u => u.Region)
            .FirstOrDefaultAsync(u => u.Id == CurrentUserId, ct);

        if (user is null) return NotFound();

        return Ok(new UserInfoDto(
            user.Id, user.FullName, user.Phone, user.Email,
            user.Role, user.IsActive, user.IsVerified,
            user.TelegramId, user.Region?.Name
        ));
    }

    /// <summary>Profilni yangilash</summary>
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileDto dto, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([CurrentUserId], ct);
        if (user is null) return NotFound();

        if (dto.FullName is not null) user.FullName = dto.FullName;
        if (dto.Email is not null) user.Email = dto.Email;
        if (dto.TelegramId is not null) user.TelegramId = dto.TelegramId;
        if (dto.RegionId.HasValue) user.RegionId = dto.RegionId;

        await db.SaveChangesAsync(ct);
        return Ok(new { message = "Profil yangilandi" });
    }

    /// <summary>Barcha foydalanuvchilar (Admin)</summary>
    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search, [FromQuery] string? role,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.Users.Include(u => u.Region).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.FullName.Contains(search) || u.Phone.Contains(search));

        if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<Domain.Enums.UserRole>(role, out var roleEnum))
            query = query.Where(u => u.Role == roleEnum);

        var total = await query.CountAsync(ct);
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserInfoDto(
                u.Id, u.FullName, u.Phone, u.Email,
                u.Role, u.IsActive, u.IsVerified,
                u.TelegramId, u.Region!.Name
            ))
            .ToListAsync(ct);

        return Ok(new { items = users, totalCount = total, page, pageSize });
    }

    /// <summary>Foydalanuvchini bloklash/faollashtirish (Admin)</summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}/toggle-active")]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([id], ct);
        if (user is null) return NotFound();

        user.IsActive = !user.IsActive;
        await db.SaveChangesAsync(ct);
        return Ok(new { userId = id, isActive = user.IsActive });
    }
}

public record UpdateProfileDto(
    string? FullName,
    string? Email,
    string? TelegramId,
    Guid? RegionId
);
