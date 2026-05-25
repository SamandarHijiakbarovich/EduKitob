using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Tags("Categories")]
public class CategoriesController(AppDbContext db) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var categories = await db.Categories
            .Where(c => c.IsActive && c.ParentId == null)
            .Include(c => c.Children.Where(ch => ch.IsActive))
            .OrderBy(c => c.SortOrder)
            .Select(c => new
            {
                c.Id, c.Name, c.Slug, c.IconUrl, c.SortOrder,
                Children = c.Children.Select(ch => new { ch.Id, ch.Name, ch.Slug })
            })
            .ToListAsync(ct);

        return Ok(categories);
    }

    [HttpGet("{id:guid}/books-count")]
    public async Task<IActionResult> GetBooksCount(Guid id, CancellationToken ct)
    {
        var count = await db.Books.CountAsync(b => b.CategoryId == id && b.IsAvailable, ct);
        return Ok(new { categoryId = id, booksCount = count });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCategoryDto dto, CancellationToken ct)
    {
        var category = new Category
        {
            Name = dto.Name,
            Slug = dto.Slug,
            Description = dto.Description,
            IconUrl = dto.IconUrl,
            SortOrder = dto.SortOrder,
            ParentId = dto.ParentId
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        return StatusCode(201, category);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CreateCategoryDto dto, CancellationToken ct)
    {
        var cat = await db.Categories.FindAsync([id], ct);
        if (cat is null) return NotFound();
        cat.Name = dto.Name;
        cat.Slug = dto.Slug;
        cat.IconUrl = dto.IconUrl;
        cat.SortOrder = dto.SortOrder;
        await db.SaveChangesAsync(ct);
        return Ok(cat);
    }
}

public record CreateCategoryDto(
    string Name,
    string Slug,
    string? Description,
    string? IconUrl,
    int SortOrder = 0,
    Guid? ParentId = null
);
