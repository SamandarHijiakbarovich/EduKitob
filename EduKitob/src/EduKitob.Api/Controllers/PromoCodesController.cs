using System.ComponentModel.DataAnnotations;
using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Tags("Promo Codes")]
public class PromoCodesController(AppDbContext db) : BaseController
{
    /// <summary>Promo-kodni tekshirish va chegirma hisoblash</summary>
    [Authorize]
    [HttpPost("validate")]
    public async Task<IActionResult> Validate([FromBody] ValidatePromoDto dto, CancellationToken ct)
    {
        var code = await db.PromoCodes.FirstOrDefaultAsync(p =>
            p.Code.ToLower() == dto.Code.ToLower() && p.IsActive, ct);

        if (code is null)
            return BadRequest(new { error = "Promo-kod topilmadi" });

        var now = DateTime.UtcNow;
        if (code.ValidFrom.HasValue && code.ValidFrom > now)
            return BadRequest(new { error = "Promo-kod hali faol emas" });
        if (code.ValidUntil.HasValue && code.ValidUntil < now)
            return BadRequest(new { error = "Promo-kod muddati o'tgan" });

        if (code.UsageLimit.HasValue && code.UsageCount >= code.UsageLimit)
            return BadRequest(new { error = "Promo-kod limit tugagan" });

        if (code.MinOrderAmount.HasValue && dto.OrderAmount < code.MinOrderAmount)
            return BadRequest(new { error = $"Minimal buyurtma summasi: {code.MinOrderAmount:N0} so'm" });

        var userUsageCount = await db.PromoCodeUsages
            .CountAsync(u => u.PromoCodeId == code.Id && u.UserId == CurrentUserId, ct);
        var perUserLimit = code.PerUserLimit ?? 1;
        if (userUsageCount >= perUserLimit)
            return BadRequest(new { error = "Siz bu kodni allaqachon ishlatgansiz" });

        // Chegirma hisoblash
        var discount = code.Type switch
        {
            PromoType.Percent => dto.OrderAmount * (code.Value / 100m),
            PromoType.Fixed => code.Value,
            PromoType.FreeDelivery => dto.DeliveryFee ?? 0,
            _ => 0m
        };

        if (code.MaxDiscount.HasValue && discount > code.MaxDiscount)
            discount = code.MaxDiscount.Value;

        return Ok(new
        {
            valid = true,
            code = code.Code,
            description = code.Description,
            type = code.Type.ToString(),
            discount = Math.Round(discount, 0),
            message = code.Type == PromoType.FreeDelivery
                ? "Bepul yetkazib berish!"
                : $"Chegirma: {discount:N0} so'm"
        });
    }

    /// <summary>Admin: Promo-kodlar ro'yxati</summary>
    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var list = await db.PromoCodes
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id, p.Code, p.Description, p.Type, p.Value,
                p.MinOrderAmount, p.MaxDiscount,
                p.UsageLimit, p.UsageCount, p.PerUserLimit,
                p.ValidFrom, p.ValidUntil, p.IsActive,
                p.CreatedAt
            })
            .ToListAsync(ct);
        return Ok(list);
    }

    /// <summary>Admin: Yangi promo-kod yaratish</summary>
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePromoDto dto, CancellationToken ct)
    {
        if (await db.PromoCodes.AnyAsync(p => p.Code == dto.Code, ct))
            return BadRequest(new { error = "Bunday kod allaqachon mavjud" });

        var promo = new PromoCode
        {
            Code = dto.Code.ToUpper().Trim(),
            Description = dto.Description,
            Type = dto.Type,
            Value = dto.Value,
            MinOrderAmount = dto.MinOrderAmount,
            MaxDiscount = dto.MaxDiscount,
            UsageLimit = dto.UsageLimit,
            PerUserLimit = dto.PerUserLimit ?? 1,
            ValidFrom = dto.ValidFrom,
            ValidUntil = dto.ValidUntil,
            IsActive = true,
        };
        db.PromoCodes.Add(promo);
        await db.SaveChangesAsync(ct);
        return StatusCode(201, promo);
    }

    /// <summary>Admin: Promo-kodni o'chirish/faollashtirish</summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}/toggle")]
    public async Task<IActionResult> Toggle(Guid id, CancellationToken ct)
    {
        var promo = await db.PromoCodes.FindAsync([id], ct);
        if (promo is null) return NotFound();
        promo.IsActive = !promo.IsActive;
        await db.SaveChangesAsync(ct);
        return Ok(new { id, isActive = promo.IsActive });
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var promo = await db.PromoCodes.FindAsync([id], ct);
        if (promo is null) return NotFound();
        db.PromoCodes.Remove(promo);
        await db.SaveChangesAsync(ct);
        return Ok();
    }
}

public record ValidatePromoDto(
    [Required] string Code,
    [Required] decimal OrderAmount,
    decimal? DeliveryFee
);

public record CreatePromoDto(
    [Required, MaxLength(50)] string Code,
    string? Description,
    [Required] PromoType Type,
    [Required, Range(0, 1000000)] decimal Value,
    decimal? MinOrderAmount,
    decimal? MaxDiscount,
    int? UsageLimit,
    int? PerUserLimit,
    DateTime? ValidFrom,
    DateTime? ValidUntil
);
