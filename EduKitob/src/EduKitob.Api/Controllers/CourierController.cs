using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[Tags("Courier")]
public class CourierController(
    AppDbContext db,
    IMeaSoftService meaSoft) : BaseController
{
    /// <summary>
    /// Buyurtmani MeaSoft kuryerga yuborish.
    /// Faqat Admin / Diller huquqi.
    /// </summary>
    [Authorize(Roles = "Admin,Diller")]
    [HttpPost("dispatch/{orderId:guid}")]
    public async Task<IActionResult> Dispatch(Guid orderId, CancellationToken ct)
    {
        var order = await db.Orders
            .Include(o => o.User)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null) return NotFound(new { error = "Buyurtma topilmadi" });

        if (!string.IsNullOrEmpty(order.TrackingNumber))
            return BadRequest(new { error = "Bu buyurtma allaqachon kuryerga yuborilgan", trackingNumber = order.TrackingNumber });

        if (order.Status == OrderStatus.Bekor_qilindi)
            return BadRequest(new { error = "Bekor qilingan buyurtmani yuborib bo'lmaydi" });

        // Sender — bizning ombor (Toshkent)
        var senderName = "EduKitob Platform";
        var senderPhone = "+998937650083";
        var senderAddress = "Toshkent shahri, Yunusobod tumani";

        // Vazn taxminiy — har kitobga 0.4 kg
        var totalWeight = Math.Max(0.5m, order.Items.Sum(i => i.Quantity * 0.4m));

        var req = new MeaSoftCreateOrderRequest(
            OrderNumber: order.OrderNumber,
            SenderName: senderName,
            SenderPhone: senderPhone,
            SenderAddress: senderAddress,
            ReceiverName: order.User.FullName,
            ReceiverPhone: order.User.Phone,
            ReceiverAddress: order.DeliveryAddress,
            CityName: "Tashkent", // TODO: regionId'dan haqiqiy shahar nomi
            Weight: totalWeight,
            DeclaredValue: order.SubTotal,
            PaymentSum: 0, // 0 = oldindan to'langan, !=0 = naqd
            Comment: order.Note
        );

        var result = await meaSoft.CreateOrderAsync(req, ct);

        if (!result.Success || string.IsNullOrEmpty(result.TrackingNumber))
            return BadRequest(new { error = $"MeaSoft xato: {result.ErrorCode} — {result.ErrorMessage}" });

        order.TrackingNumber = result.TrackingNumber;
        if (order.Status == OrderStatus.Yangi || order.Status == OrderStatus.Tasdiqlangan)
            order.Status = OrderStatus.Yig_ilmoqda;

        db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = order.Status,
            NewStatus = OrderStatus.Yig_ilmoqda,
            Comment = $"MeaSoft kuryerga yuborildi: {result.TrackingNumber}",
            ChangedByUserId = CurrentUserId,
        });

        await db.SaveChangesAsync(ct);

        return Ok(new
        {
            trackingNumber = result.TrackingNumber,
            status = order.Status.ToString(),
            message = "Buyurtma kuryer xizmatiga yuborildi"
        });
    }

    /// <summary>Buyurtma trackingini ko'rish (jonli MeaSoft so'rovi)</summary>
    [Authorize]
    [HttpGet("track/{orderId:guid}")]
    public async Task<IActionResult> Track(Guid orderId, CancellationToken ct)
    {
        var order = await db.Orders
            .Include(o => o.StatusHistory.OrderBy(h => h.CreatedAt))
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null) return NotFound();

        // Faqat o'z buyurtmasi yoki admin/diller
        if (order.UserId != CurrentUserId && CurrentUserRole is not ("Admin" or "Diller"))
            return Forbid();

        MeaSoftStatusResult? liveStatus = null;
        if (!string.IsNullOrEmpty(order.TrackingNumber))
        {
            try { liveStatus = await meaSoft.GetStatusAsync(order.TrackingNumber, ct); }
            catch { /* ignore */ }
        }

        return Ok(new
        {
            order.Id,
            order.OrderNumber,
            order.Status,
            statusLabel = order.Status.ToString(),
            order.TrackingNumber,
            order.DeliveryAddress,
            order.CreatedAt,
            order.DeliveredAt,
            liveStatus = liveStatus is null ? null : new
            {
                raw = liveStatus.RawStatus,
                mapped = liveStatus.MappedStatus.ToString(),
                liveStatus.LastUpdate,
                liveStatus.StatusComment,
            },
            history = order.StatusHistory.Select(h => new
            {
                h.OldStatus,
                h.NewStatus,
                h.Comment,
                h.CreatedAt
            })
        });
    }
}
