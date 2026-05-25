using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

/// <summary>
/// To'lov tizimlari: Click, Payme, Naqd
/// Eslatma: Bu placeholder. Haqiqiy integratsiya uchun
/// Click va Payme API kalitlarini olish va imzolarni tekshirish kerak.
/// </summary>
[Tags("Payments")]
public class PaymentsController(AppDbContext db) : BaseController
{
    /// <summary>Click webhook (Click.uz to'lov tasdig'i)</summary>
    [HttpPost("click/webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> ClickWebhook([FromForm] ClickRequest request, CancellationToken ct)
    {
        // TODO: imzo (sign_string) tekshiruvi
        // TODO: action: 0 = Prepare, 1 = Complete

        var order = await db.Orders
            .FirstOrDefaultAsync(o => o.OrderNumber == request.MerchantTransId, ct);
        if (order is null)
            return Ok(new { error = -5, error_note = "Buyurtma topilmadi" });

        if (request.Action == 1) // Complete
        {
            order.Status = Domain.Enums.OrderStatus.Tasdiqlangan;
            await db.SaveChangesAsync(ct);
        }

        return Ok(new { error = 0, error_note = "Success", merchant_trans_id = order.OrderNumber });
    }

    /// <summary>Payme webhook</summary>
    [HttpPost("payme/webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> PaymeWebhook([FromBody] PaymeRequest request, CancellationToken ct)
    {
        // TODO: Basic Auth tekshiruvi
        // TODO: methods: CheckPerformTransaction, CreateTransaction, PerformTransaction, CancelTransaction

        return Ok(new { result = new { state = 1 } });
    }

    /// <summary>To'lov URL yaratish (Click/Payme)</summary>
    [Authorize]
    [HttpPost("create-link")]
    public async Task<IActionResult> CreatePaymentLink([FromBody] CreatePaymentRequest request, CancellationToken ct)
    {
        var order = await db.Orders
            .FirstOrDefaultAsync(o => o.Id == request.OrderId && o.UserId == CurrentUserId, ct);
        if (order is null) return NotFound();

        // TODO: Click/Payme uchun haqiqiy URL yaratish
        var url = request.Provider.ToLower() switch
        {
            "click" => $"https://my.click.uz/services/pay?service_id=YOUR_SERVICE&merchant_id=YOUR_MERCHANT&amount={order.TotalAmount}&transaction_param={order.OrderNumber}",
            "payme" => $"https://checkout.paycom.uz/{Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"m=YOUR_MERCHANT;ac.order_id={order.OrderNumber};a={(long)(order.TotalAmount * 100)}"))}",
            _ => ""
        };

        if (string.IsNullOrEmpty(url))
            return BadRequest(new { error = "Noma'lum to'lov tizimi (click yoki payme)" });

        return Ok(new { url, orderNumber = order.OrderNumber, amount = order.TotalAmount });
    }
}

public record ClickRequest(
    long ClickTransId,
    string ServiceId,
    string ClickPaydocId,
    string MerchantTransId,
    decimal Amount,
    int Action,
    string SignString,
    long SignTime,
    int Error,
    string? ErrorNote
);

public record PaymeRequest(string Method, object Params, long Id);

public record CreatePaymentRequest(Guid OrderId, string Provider);
