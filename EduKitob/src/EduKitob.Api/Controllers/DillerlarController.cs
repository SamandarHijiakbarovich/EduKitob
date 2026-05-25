using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Tags("Dillerlar")]
public class DillerlarController(AppDbContext db) : BaseController
{
    /// <summary>Viloyat dillerlarini ko'rish</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid? regionId, CancellationToken ct)
    {
        var query = db.Dillerlar
            .Include(d => d.Region)
            .Include(d => d.User)
            .Where(d => d.IsActive);

        if (regionId.HasValue)
            query = query.Where(d => d.RegionId == regionId.Value);

        var dillerlar = await query
            .Select(d => new
            {
                d.Id, d.BusinessName, d.Address,
                RegionName = d.Region.Name,
                d.RegionId,
                ContactPhone = d.User.Phone,
                RepetitorCount = d.Repetitorlar.Count
            })
            .ToListAsync(ct);

        return Ok(dillerlar);
    }

    /// <summary>Diller profili (o'zi)</summary>
    [Authorize(Roles = "Diller")]
    [HttpGet("my-profile")]
    public async Task<IActionResult> GetMyProfile(CancellationToken ct)
    {
        var diller = await db.Dillerlar
            .Include(d => d.Region)
            .Include(d => d.Repetitorlar).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(d => d.UserId == CurrentUserId, ct);

        if (diller is null) return NotFound();

        return Ok(new
        {
            diller.Id, diller.BusinessName, diller.Address,
            RegionName = diller.Region.Name,
            diller.CommissionRate,
            RepetitorCount = diller.Repetitorlar.Count,
            Repetitorlar = diller.Repetitorlar.Select(r => new
            {
                r.User.FullName, r.User.Phone, r.IsVerified
            })
        });
    }

    /// <summary>Yangi diller qo'shish (Admin)</summary>
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDillerDto dto, CancellationToken ct)
    {
        var region = await db.Regions.FindAsync([dto.RegionId], ct);
        if (region is null) return BadRequest(new { error = "Viloyat topilmadi" });

        var user = new User
        {
            FullName = dto.BusinessName,
            Phone = dto.Phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.TempPassword),
            Role = Domain.Enums.UserRole.Diller,
            RegionId = dto.RegionId,
            IsActive = true,
            IsVerified = true
        };
        db.Users.Add(user);

        var diller = new Diller
        {
            UserId = user.Id,
            BusinessName = dto.BusinessName,
            Address = dto.Address,
            RegionId = dto.RegionId,
            CommissionRate = dto.CommissionRate
        };
        db.Dillerlar.Add(diller);
        await db.SaveChangesAsync(ct);

        return StatusCode(201, new { diller.Id, diller.BusinessName, userId = user.Id });
    }
}

public record CreateDillerDto(
    string BusinessName,
    string Phone,
    string TempPassword,
    Guid RegionId,
    string? Address,
    decimal CommissionRate = 3000
);
