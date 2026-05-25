using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Tags("Nashriyotlar")]
public class NashriyotlarController(AppDbContext db) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var list = await db.Nashriyotlar
            .Where(n => n.IsActive)
            .Select(n => new
            {
                n.Id, n.Name, n.LogoUrl, n.Website, n.Description,
                BooksCount = n.Books.Count(b => b.IsAvailable)
            })
            .ToListAsync(ct);
        return Ok(list);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var n = await db.Nashriyotlar
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.Name, x.LogoUrl, x.Website, x.Description,
                x.ContactPhone, x.ContactEmail, x.Address,
                BooksCount = x.Books.Count(b => b.IsAvailable)
            })
            .FirstOrDefaultAsync(ct);

        if (n is null) return NotFound();
        return Ok(n);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateNashriyotDto dto, CancellationToken ct)
    {
        // Nashriyot uchun user yaratish
        var user = new Domain.Entities.User
        {
            FullName = dto.Name,
            Phone = dto.Phone,
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.TempPassword),
            Role = Domain.Enums.UserRole.Nashriyot,
            IsActive = true,
            IsVerified = true
        };
        db.Users.Add(user);

        var nashriyot = new Nashriyot
        {
            UserId = user.Id,
            Name = dto.Name,
            LogoUrl = dto.LogoUrl,
            Website = dto.Website,
            Description = dto.Description,
            ContactPhone = dto.Phone,
            ContactEmail = dto.Email,
            Address = dto.Address,
            IsVerified = true
        };
        db.Nashriyotlar.Add(nashriyot);
        await db.SaveChangesAsync(ct);
        return StatusCode(201, new { nashriyot.Id, nashriyot.Name, userId = user.Id });
    }
}

public record CreateNashriyotDto(
    string Name,
    string Phone,
    string? Email,
    string TempPassword,
    string? LogoUrl,
    string? Website,
    string? Description,
    string? Address
);
