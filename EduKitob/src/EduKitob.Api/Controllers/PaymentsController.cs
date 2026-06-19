using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

/// <summary>
/// To'lov tizimlari.
/// • Karta orqali o'tkazma — hozir ishlaydi (admin sozlagan kartaga to'lov + chek yuklash + admin tasdig'i).
/// • Naqd — yetkazib berishda to'lov.
/// • Click / Payme — config'dan kalitlar olinadi; "Enabled": true qilingach faollashadi (placeholder).
/// </summary>
[Tags("Payments")]
public class PaymentsController(
    AppDbContext db,
    IConfiguration config,
    INotificationService notify,
    IAuditService audit) : BaseController
{
    /// <summary>Mavjud to'lov usullari va karta rekvizitlari (foydalanuvchiga ko'rsatish uchun)</summary>
    [Authorize]
    [HttpGet("methods")]
    public IActionResult GetMethods()
    {
        var card = config.GetSection("Payments:Card");
        return Ok(new
        {
            card = new
            {
                enabled = card.GetValue("Enabled", false),
                cardNumber = card["CardNumber"],
                cardHolder = card["CardHolder"],
                bank = card["Bank"]
            },
            cashEnabled = true,
            clickEnabled = config.GetValue("Payments:Click:Enabled", false),
            paymeEnabled = config.GetValue("Payments:Payme:Enabled", false)
        });
    }

    /// <summary>Naqd to'lovni tanlash (yetkazib berishda to'lanadi)</summary>
    [Authorize]
    [HttpPost("{orderId:guid}/cash")]
    public async Task<IActionResult> ChooseCash(Guid orderId, CancellationToken ct)
    {
        var order = await GetOwnOrderAsync(orderId, ct);
        if (order is null) return NotFound(new { error = "Buyurtma topilmadi" });

        order.PaymentMethod = PaymentMethod.Naqd;
        order.PaymentStatus = PaymentStatus.Kutilmoqda;
        await db.SaveChangesAsync(ct);

        return Ok(new { message = "Naqd to'lov tanlandi. Kuryer yetkazib berishda to'lovni qabul qiladi." });
    }

    /// <summary>Karta o'tkazmasi cheki (skrinshot URL)ni yuborish — admin tasdig'iga qoldiriladi</summary>
    [Authorize]
    [HttpPost("{orderId:guid}/submit-receipt")]
    public async Task<IActionResult> SubmitReceipt(Guid orderId, [FromBody] SubmitReceiptRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.ReceiptUrl))
            return BadRequest(new { error = "Chek (rasm) yuklanmagan" });

        var order = await GetOwnOrderAsync(orderId, ct);
        if (order is null) return NotFound(new { error = "Buyurtma topilmadi" });

        if (order.PaymentStatus == PaymentStatus.Tolangan)
            return BadRequest(new { error = "Bu buyurtma allaqachon to'langan" });

        order.PaymentMethod = PaymentMethod.Karta;
        order.PaymentStatus = PaymentStatus.TasdiqKutilmoqda;
        order.PaymentReceiptUrl = request.ReceiptUrl;
        await db.SaveChangesAsync(ct);

        await audit.LogAsync("PaymentReceiptSubmitted", "Order", order.Id,
            $"#{order.OrderNumber}: karta cheki yuklandi", userId: CurrentUserId, ct: ct);

        return Ok(new { message = "Chek qabul qilindi. To'lov admin tomonidan tasdiqlanadi.", paymentStatus = order.PaymentStatus.ToString() });
    }

    /// <summary>To'lovni tasdiqlash (Admin / Diller) — chekni ko'rgach</summary>
    [Authorize(Roles = "Admin,Diller")]
    [HttpPost("{orderId:guid}/confirm")]
    public async Task<IActionResult> ConfirmPayment(Guid orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return NotFound(new { error = "Buyurtma topilmadi" });

        if (order.PaymentStatus == PaymentStatus.Tolangan)
            return BadRequest(new { error = "Allaqachon tasdiqlangan" });

        order.PaymentStatus = PaymentStatus.Tolangan;
        order.PaidAt = DateTime.UtcNow;

        // To'lov tasdiqlangach buyurtmani "Tasdiqlangan" holatiga o'tkazamiz
        var oldStatus = order.Status;
        if (order.Status == OrderStatus.Yangi)
        {
            order.Status = OrderStatus.Tasdiqlangan;
            db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                OldStatus = oldStatus,
                NewStatus = OrderStatus.Tasdiqlangan,
                Comment = "To'lov tasdiqlandi",
                ChangedByUserId = CurrentUserId
            });
        }

        await db.SaveChangesAsync(ct);

        await audit.LogAsync("PaymentConfirmed", "Order", order.Id,
            $"#{order.OrderNumber}: to'lov tasdiqlandi ({order.TotalAmount:N0} so'm)",
            userId: CurrentUserId, ct: ct);

        try
        {
            if (oldStatus != order.Status)
                await notify.NotifyOrderStatusChangedAsync(
                    order.UserId, order.OrderNumber, oldStatus, order.Status, order.TrackingNumber, ct);
        }
        catch { /* notify xatosi to'lovga ta'sir qilmasligi kerak */ }

        return Ok(new { message = "To'lov tasdiqlandi", paymentStatus = order.PaymentStatus.ToString(), orderStatus = order.Status.ToString() });
    }

    /// <summary>To'lov URL yaratish (Click/Payme) — config'dan rekvizitlar olinadi</summary>
    [Authorize]
    [HttpPost("create-link")]
    public async Task<IActionResult> CreatePaymentLink([FromBody] CreatePaymentRequest request, CancellationToken ct)
    {
        var order = await GetOwnOrderAsync(request.OrderId, ct);
        if (order is null) return NotFound(new { error = "Buyurtma topilmadi" });

        var provider = request.Provider.ToLowerInvariant();
        string url;

        switch (provider)
        {
            case "click":
                if (!config.GetValue("Payments:Click:Enabled", false))
                    return BadRequest(new { error = "Click to'lovi hozircha faol emas" });
                var serviceId = config["Payments:Click:ServiceId"];
                var clickMerchant = config["Payments:Click:MerchantId"];
                url = $"https://my.click.uz/services/pay?service_id={serviceId}&merchant_id={clickMerchant}" +
                      $"&amount={order.TotalAmount}&transaction_param={order.OrderNumber}";
                break;

            case "payme":
                if (!config.GetValue("Payments:Payme:Enabled", false))
                    return BadRequest(new { error = "Payme to'lovi hozircha faol emas" });
                var paymeMerchant = config["Payments:Payme:MerchantId"];
                var raw = $"m={paymeMerchant};ac.order_id={order.OrderNumber};a={(long)(order.TotalAmount * 100)}";
                var encoded = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(raw));
                url = $"https://checkout.paycom.uz/{encoded}";
                break;

            default:
                return BadRequest(new { error = "Noma'lum to'lov tizimi (click yoki payme)" });
        }

        order.PaymentMethod = provider == "click" ? PaymentMethod.Click : PaymentMethod.Payme;
        await db.SaveChangesAsync(ct);

        return Ok(new { url, orderNumber = order.OrderNumber, amount = order.TotalAmount });
    }

    /// <summary>Click webhook (Click.uz to'lov tasdig'i) — placeholder</summary>
    [HttpPost("click/webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> ClickWebhook([FromForm] ClickRequest request, CancellationToken ct)
    {
        // TODO: imzo (sign_string) tekshiruvi — config["Payments:Click:SecretKey"]
        // TODO: action: 0 = Prepare, 1 = Complete

        var order = await db.Orders
            .FirstOrDefaultAsync(o => o.OrderNumber == request.MerchantTransId, ct);
        if (order is null)
            return Ok(new { error = -5, error_note = "Buyurtma topilmadi" });

        if (request.Action == 1) // Complete
        {
            order.PaymentStatus = PaymentStatus.Tolangan;
            order.PaidAt = DateTime.UtcNow;
            if (order.Status == OrderStatus.Yangi) order.Status = OrderStatus.Tasdiqlangan;
            await db.SaveChangesAsync(ct);
        }

        return Ok(new { error = 0, error_note = "Success", merchant_trans_id = order.OrderNumber });
    }

    /// <summary>Payme webhook — placeholder</summary>
    [HttpPost("payme/webhook")]
    [AllowAnonymous]
    public IActionResult PaymeWebhook([FromBody] PaymeRequest request)
    {
        // TODO: Basic Auth tekshiruvi — config["Payments:Payme:SecretKey"]
        // TODO: methods: CheckPerformTransaction, CreateTransaction, PerformTransaction, CancelTransaction
        return Ok(new { result = new { state = 1 } });
    }

    private Task<Order?> GetOwnOrderAsync(Guid orderId, CancellationToken ct) =>
        db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == CurrentUserId, ct);
}

public record SubmitReceiptRequest(string ReceiptUrl);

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
