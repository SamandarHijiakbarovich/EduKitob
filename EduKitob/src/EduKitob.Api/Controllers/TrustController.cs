using EduKitob.Infrastructure.Data;
using EduKitob.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Tags("Trust System")]
public class TrustController(AppDbContext db, TrustService trust) : BaseController
{
    /// <summary>Mening ishonchlilik holatim</summary>
    [Authorize]
    [HttpGet("my-status")]
    public async Task<IActionResult> MyStatus(CancellationToken ct)
    {
        var user = await db.Users.FindAsync([CurrentUserId], ct);
        if (user is null) return NotFound();
        var level = trust.GetLevel(user.TrustScore);
        return Ok(new
        {
            trustScore = user.TrustScore,
            level = level.ToString(),
            successfulOrders = user.SuccessfulOrders,
            rejectedOrders = user.RejectedOrders,
            cancelledOrders = user.CancelledOrders,
            unpaidDebt = user.UnpaidDeliveryDebt,
            isBlacklisted = user.IsBlacklisted,
            blacklistReason = user.BlacklistReason,
            canPayCash = level == TrustLevel.Trusted,
            badge = level switch
            {
                TrustLevel.Trusted when user.SuccessfulOrders > 10 => "🏆 VIP",
                TrustLevel.Trusted => "✅ Ishonchli",
                TrustLevel.Limited => "⚠️ Cheklangan",
                _ => "🔴 Bloklangan"
            }
        });
    }

    /// <summary>Admin: foydalanuvchi ball'ini qo'lda o'zgartirish</summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("user/{userId:guid}/adjust")]
    public async Task<IActionResult> AdjustScore(Guid userId, [FromBody] AdjustScoreDto dto, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return NotFound();
        user.TrustScore = Math.Max(0, Math.Min(200, dto.NewScore));
        await db.SaveChangesAsync(ct);
        return Ok(new { userId, newScore = user.TrustScore });
    }

    /// <summary>Admin: Foydalanuvchini bloklash/blokdan chiqarish</summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("user/{userId:guid}/toggle-blacklist")]
    public async Task<IActionResult> ToggleBlacklist(Guid userId, [FromBody] BlacklistDto dto, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return NotFound();
        user.IsBlacklisted = !user.IsBlacklisted;
        user.BlacklistReason = user.IsBlacklisted ? dto.Reason : null;
        await db.SaveChangesAsync(ct);
        return Ok(new { userId, isBlacklisted = user.IsBlacklisted });
    }

    /// <summary>Admin: Qarzni to'langan deb belgilash</summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("user/{userId:guid}/clear-debt")]
    public async Task<IActionResult> ClearDebt(Guid userId, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return NotFound();
        user.UnpaidDeliveryDebt = 0;
        await db.SaveChangesAsync(ct);
        return Ok(new { userId, debt = 0 });
    }

    /// <summary>Admin: Eng ko'p rad etganlar ro'yxati</summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("worst-customers")]
    public async Task<IActionResult> WorstCustomers(CancellationToken ct)
    {
        var list = await db.Users
            .Where(u => u.RejectedOrders > 0 || u.IsBlacklisted)
            .OrderByDescending(u => u.RejectedOrders)
            .Take(50)
            .Select(u => new
            {
                u.Id, u.FullName, u.Phone, u.TrustScore,
                u.SuccessfulOrders, u.RejectedOrders, u.CancelledOrders,
                u.IsBlacklisted, u.UnpaidDeliveryDebt
            })
            .ToListAsync(ct);
        return Ok(list);
    }
}

public record AdjustScoreDto(int NewScore);
public record BlacklistDto(string? Reason);
