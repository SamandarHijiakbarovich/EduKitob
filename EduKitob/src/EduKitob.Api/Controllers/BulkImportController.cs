using ClosedXML.Excel;
using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Authorize(Roles = "Admin,Nashriyot")]
[Tags("Bulk Import")]
public class BulkImportController(AppDbContext db) : BaseController
{
    /// <summary>Excel dan kitoblarni yuklash. Format: Title, Author, ISBN, Price, DiscountPrice, Stock, NashriyotId, CategorySlug, PublishedYear, PageCount</summary>
    [HttpPost("books")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> ImportBooks(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Fayl tanlanmagan" });

        var ext = Path.GetExtension(file.FileName).ToLower();
        if (ext != ".xlsx" && ext != ".xls")
            return BadRequest(new { error = "Faqat .xlsx fayl qabul qilinadi" });

        var nashriyotlar = await db.Nashriyotlar.ToDictionaryAsync(n => n.Id, ct);
        var categories = await db.Categories.ToDictionaryAsync(c => c.Slug, ct);

        var added = new List<string>();
        var errors = new List<string>();

        using var stream = file.OpenReadStream();
        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheet(1);
        var rows = ws.RangeUsed()?.RowsUsed().Skip(1) ?? Enumerable.Empty<IXLRangeRow>();

        foreach (var row in rows)
        {
            try
            {
                var title = row.Cell(1).GetString().Trim();
                if (string.IsNullOrEmpty(title)) continue;

                var author = row.Cell(2).GetString().Trim();
                var isbn = row.Cell(3).GetString().Trim();
                var price = row.Cell(4).GetValue<decimal>();
                var discount = row.Cell(5).IsEmpty() ? (decimal?)null : row.Cell(5).GetValue<decimal>();
                var stock = row.Cell(6).GetValue<int>();
                var nashriyotIdStr = row.Cell(7).GetString().Trim();
                var categorySlug = row.Cell(8).GetString().Trim();
                var year = row.Cell(9).IsEmpty() ? (int?)null : row.Cell(9).GetValue<int>();
                var pages = row.Cell(10).IsEmpty() ? (int?)null : row.Cell(10).GetValue<int>();

                if (!Guid.TryParse(nashriyotIdStr, out var nashId) || !nashriyotlar.ContainsKey(nashId))
                {
                    errors.Add($"Row {row.RowNumber()}: Nashriyot ID noto'g'ri");
                    continue;
                }

                if (!categories.TryGetValue(categorySlug, out var category))
                {
                    errors.Add($"Row {row.RowNumber()}: Category slug '{categorySlug}' topilmadi");
                    continue;
                }

                var slug = title.ToLower().Replace(" ", "-").Replace("'", "");
                slug = new string(slug.Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray());
                if (await db.Books.AnyAsync(b => b.Slug == slug, ct))
                    slug += "-" + Guid.NewGuid().ToString()[..6];

                db.Books.Add(new Book
                {
                    Title = title,
                    Author = author,
                    ISBN = string.IsNullOrEmpty(isbn) ? null : isbn,
                    Price = price,
                    DiscountPrice = discount,
                    StockQuantity = stock,
                    NashriyotId = nashId,
                    CategoryId = category.Id,
                    PublishedYear = year,
                    PageCount = pages,
                    Slug = slug,
                    IsAvailable = stock > 0
                });
                added.Add(title);
            }
            catch (Exception ex)
            {
                errors.Add($"Row {row.RowNumber()}: {ex.Message}");
            }
        }

        await db.SaveChangesAsync(ct);
        return Ok(new
        {
            addedCount = added.Count,
            errorCount = errors.Count,
            added,
            errors
        });
    }

    /// <summary>Excel shablon yuklab olish (qo'lda to'ldirish uchun)</summary>
    [HttpGet("books/template")]
    public IActionResult DownloadTemplate()
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Books");

        var headers = new[]
        {
            "Title", "Author", "ISBN", "Price", "DiscountPrice",
            "Stock", "NashriyotId (GUID)", "CategorySlug", "PublishedYear", "PageCount"
        };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
        }

        // Namuna qator
        ws.Cell(2, 1).Value = "Matematika 10-sinf";
        ws.Cell(2, 2).Value = "Mirzakulov U.";
        ws.Cell(2, 3).Value = "978-9943-00-0000-0";
        ws.Cell(2, 4).Value = 30000;
        ws.Cell(2, 5).Value = 25000;
        ws.Cell(2, 6).Value = 100;
        ws.Cell(2, 7).Value = "<GUID-here>";
        ws.Cell(2, 8).Value = "matematika";
        ws.Cell(2, 9).Value = 2024;
        ws.Cell(2, 10).Value = 240;

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "books_template.xlsx");
    }
}
