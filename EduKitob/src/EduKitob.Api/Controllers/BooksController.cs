using EduKitob.Application.DTOs.Books;
using EduKitob.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduKitob.Api.Controllers;

[Tags("Books")]
public class BooksController(IBookService bookService) : BaseController
{
    /// <summary>Kitoblar ro'yxati (filter, sahifalash)</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] BookFilterDto filter, CancellationToken ct)
        => ToResponse(await bookService.GetBooksAsync(filter, ct));

    /// <summary>Tanlangan kitoblar</summary>
    [HttpGet("featured")]
    public async Task<IActionResult> GetFeatured([FromQuery] int count = 10, CancellationToken ct = default)
        => ToResponse(await bookService.GetFeaturedAsync(count, ct));

    /// <summary>Kitob qidirish</summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken ct)
        => ToResponse(await bookService.SearchAsync(q, ct));

    /// <summary>Kitobni ID bo'yicha olish</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => ToResponse(await bookService.GetByIdAsync(id, ct));

    /// <summary>Kitobni slug bo'yicha olish</summary>
    [HttpGet("slug/{slug}")]
    public async Task<IActionResult> GetBySlug(string slug, CancellationToken ct)
        => ToResponse(await bookService.GetBySlugAsync(slug, ct));

    /// <summary>Nashriyot kitoblari</summary>
    [HttpGet("by-nashriyot/{nashriyotId:guid}")]
    public async Task<IActionResult> GetByNashriyot(Guid nashriyotId, CancellationToken ct)
        => ToResponse(await bookService.GetByNashriyotAsync(nashriyotId, ct));

    /// <summary>Yangi kitob qo'shish (Nashriyot/Admin)</summary>
    [Authorize(Roles = "Admin,Nashriyot")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookDto dto, CancellationToken ct)
        => ToResponse(await bookService.CreateAsync(dto, ct));

    /// <summary>Kitobni tahrirlash (Nashriyot/Admin)</summary>
    [Authorize(Roles = "Admin,Nashriyot")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBookDto dto, CancellationToken ct)
        => ToResponse(await bookService.UpdateAsync(id, dto, ct));

    /// <summary>Kitobni o'chirish (Admin)</summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => ToResponse(await bookService.DeleteAsync(id, ct));
}
