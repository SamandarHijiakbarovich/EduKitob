using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Authorize]
[Tags("Cart")]
public class CartController(AppDbContext db) : BaseController
{
    /// <summary>Savatni ko'rish</summary>
    [HttpGet]
    public async Task<IActionResult> GetCart(CancellationToken ct)
    {
        var cart = await db.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.Book)
            .ThenInclude(b => b.Nashriyot)
            .FirstOrDefaultAsync(c => c.UserId == CurrentUserId, ct);

        if (cart is null) return Ok(new { items = Array.Empty<object>(), totalAmount = 0 });

        var items = cart.Items.Select(i => new
        {
            i.Id,
            i.BookId,
            BookTitle = i.Book.Title,
            BookCover = i.Book.CoverImageUrl,
            NashriyotName = i.Book.Nashriyot?.Name,
            UnitPrice = i.Book.DiscountPrice ?? i.Book.Price,
            i.Quantity,
            TotalPrice = (i.Book.DiscountPrice ?? i.Book.Price) * i.Quantity,
            IsAvailable = i.Book.IsAvailable && i.Book.StockQuantity >= i.Quantity
        }).ToList();

        return Ok(new
        {
            items,
            totalAmount = items.Sum(i => i.TotalPrice),
            itemCount = items.Count
        });
    }

    /// <summary>Savatga kitob qo'shish</summary>
    [HttpPost("add")]
    public async Task<IActionResult> AddToCart([FromBody] AddToCartDto dto, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([dto.BookId], ct);
        if (book is null || !book.IsAvailable)
            return BadRequest(new { error = "Kitob topilmadi yoki mavjud emas" });

        var cart = await db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == CurrentUserId, ct);

        if (cart is null)
        {
            cart = new Cart { UserId = CurrentUserId };
            db.Carts.Add(cart);
        }

        var existingItem = cart.Items.FirstOrDefault(i => i.BookId == dto.BookId);
        if (existingItem is not null)
            existingItem.Quantity += dto.Quantity;
        else
            cart.Items.Add(new CartItem { CartId = cart.Id, BookId = dto.BookId, Quantity = dto.Quantity });

        await db.SaveChangesAsync(ct);
        return Ok(new { message = "Savatga qo'shildi" });
    }

    /// <summary>Savat elementini o'chirish</summary>
    [HttpDelete("item/{itemId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid itemId, CancellationToken ct)
    {
        var item = await db.CartItems
            .Include(i => i.Cart)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Cart.UserId == CurrentUserId, ct);

        if (item is null) return NotFound();

        db.CartItems.Remove(item);
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "O'chirildi" });
    }

    /// <summary>Savatni tozalash</summary>
    [HttpDelete("clear")]
    public async Task<IActionResult> ClearCart(CancellationToken ct)
    {
        var cart = await db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == CurrentUserId, ct);

        if (cart is not null)
        {
            db.CartItems.RemoveRange(cart.Items);
            await db.SaveChangesAsync(ct);
        }

        return Ok(new { message = "Savat tozalandi" });
    }
}

public record AddToCartDto(Guid BookId, int Quantity = 1);
