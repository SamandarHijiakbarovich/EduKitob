using ClosedXML.Excel;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Authorize(Roles = "Admin,Diller")]
[Tags("Reports")]
public class ReportsController(AppDbContext db) : BaseController
{
    /// <summary>Buyurtmalar Excel hisoboti</summary>
    [HttpGet("orders/excel")]
    public async Task<IActionResult> OrdersExcel(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] OrderStatus? status,
        CancellationToken ct = default)
    {
        var query = db.Orders
            .Include(o => o.User)
            .Include(o => o.Diller)
            .Include(o => o.Items).ThenInclude(i => i.Book)
            .AsQueryable();

        if (fromDate.HasValue) query = query.Where(o => o.CreatedAt >= fromDate);
        if (toDate.HasValue) query = query.Where(o => o.CreatedAt <= toDate);
        if (status.HasValue) query = query.Where(o => o.Status == status);

        var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync(ct);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Buyurtmalar");

        // Header
        var headers = new[] {
            "№", "Buyurtma raqami", "Sana", "Mijoz", "Telefon",
            "Holat", "Kitoblar soni", "Sum", "Yetkazish", "Jami summa", "Diller"
        };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
        }

        for (int i = 0; i < orders.Count; i++)
        {
            var o = orders[i];
            var row = i + 2;
            ws.Cell(row, 1).Value = i + 1;
            ws.Cell(row, 2).Value = o.OrderNumber;
            ws.Cell(row, 3).Value = o.CreatedAt.ToString("dd.MM.yyyy HH:mm");
            ws.Cell(row, 4).Value = o.User.FullName;
            ws.Cell(row, 5).Value = o.User.Phone;
            ws.Cell(row, 6).Value = o.Status.ToString();
            ws.Cell(row, 7).Value = o.Items.Sum(i => i.Quantity);
            ws.Cell(row, 8).Value = (double)o.SubTotal;
            ws.Cell(row, 9).Value = (double)o.DeliveryFee;
            ws.Cell(row, 10).Value = (double)o.TotalAmount;
            ws.Cell(row, 11).Value = o.Diller?.BusinessName ?? "";
        }

        ws.Columns().AdjustToContents();
        ws.RangeUsed()!.SetAutoFilter();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"buyurtmalar_{DateTime.UtcNow:yyyyMMdd_HHmm}.xlsx");
    }

    /// <summary>Kitoblar zaxirasi Excel</summary>
    [HttpGet("books/stock-excel")]
    public async Task<IActionResult> BooksStockExcel(CancellationToken ct)
    {
        var books = await db.Books
            .Include(b => b.Nashriyot)
            .Include(b => b.Category)
            .OrderBy(b => b.StockQuantity)
            .ToListAsync(ct);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Kitoblar zaxirasi");

        var headers = new[] { "№", "Kitob nomi", "Muallif", "Nashriyot", "Kategoriya", "Narx", "Chegirma", "Zaxira", "Sotuvda" };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightGreen;
        }

        for (int i = 0; i < books.Count; i++)
        {
            var b = books[i];
            var row = i + 2;
            ws.Cell(row, 1).Value = i + 1;
            ws.Cell(row, 2).Value = b.Title;
            ws.Cell(row, 3).Value = b.Author ?? "";
            ws.Cell(row, 4).Value = b.Nashriyot?.Name ?? "";
            ws.Cell(row, 5).Value = b.Category?.Name ?? "";
            ws.Cell(row, 6).Value = (double)b.Price;
            ws.Cell(row, 7).Value = b.DiscountPrice.HasValue ? (double)b.DiscountPrice.Value : 0;
            ws.Cell(row, 8).Value = b.StockQuantity;
            ws.Cell(row, 9).Value = b.IsAvailable ? "Ha" : "Yo'q";

            if (b.StockQuantity < 10)
                ws.Row(row).Style.Fill.BackgroundColor = XLColor.LightPink;
        }

        ws.Columns().AdjustToContents();
        ws.RangeUsed()!.SetAutoFilter();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"kitoblar_zaxirasi_{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    /// <summary>Foydalanuvchilar ro'yxati Excel</summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("users/excel")]
    public async Task<IActionResult> UsersExcel(CancellationToken ct)
    {
        var users = await db.Users
            .Include(u => u.Region)
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(ct);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Foydalanuvchilar");

        var headers = new[] { "№", "F.I.SH", "Telefon", "Email", "Rol", "Viloyat", "Faol", "Tasdiq", "Ro'yxatdan o'tgan" };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightYellow;
        }

        for (int i = 0; i < users.Count; i++)
        {
            var u = users[i];
            var row = i + 2;
            ws.Cell(row, 1).Value = i + 1;
            ws.Cell(row, 2).Value = u.FullName;
            ws.Cell(row, 3).Value = u.Phone;
            ws.Cell(row, 4).Value = u.Email ?? "";
            ws.Cell(row, 5).Value = u.Role.ToString();
            ws.Cell(row, 6).Value = u.Region?.Name ?? "";
            ws.Cell(row, 7).Value = u.IsActive ? "Ha" : "Yo'q";
            ws.Cell(row, 8).Value = u.IsVerified ? "Ha" : "Yo'q";
            ws.Cell(row, 9).Value = u.CreatedAt.ToString("dd.MM.yyyy");
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"foydalanuvchilar_{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }
}
