using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduKitob.Infrastructure.Services.Delivery;

/// <summary>
/// MeaSoft buyurtmalarining statusini har 15 daqiqada yangilab turadi.
/// Faqat 'in-progress' (Yangi, Tasdiqlangan, Yig'ilmoqda, Yetkazilmoqda) buyurtmalar so'raladi.
/// </summary>
public class MeaSoftPollingService(
    IServiceProvider services,
    ILogger<MeaSoftPollingService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    // Faqat shu statuslar uchun yangilash kerak
    private static readonly OrderStatus[] InProgress =
    {
        OrderStatus.Tasdiqlangan,
        OrderStatus.Yig_ilmoqda,
        OrderStatus.YetkazilmOqda,
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("📦 MeaSoftPollingService ishga tushdi (interval: {Interval} min)", Interval.TotalMinutes);

        // Birinchi tick — startdan 30 soniya keyin (boshqa servislar yuklanishi uchun)
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollOnceAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "MeaSoft polling iteratsiyasida xato");
            }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task PollOnceAsync(CancellationToken ct)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var meaSoft = scope.ServiceProvider.GetRequiredService<IMeaSoftService>();
        var notify = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var orders = await db.Orders
            .Where(o => InProgress.Contains(o.Status)
                     && !string.IsNullOrEmpty(o.TrackingNumber))
            .Select(o => new { o.Id, o.OrderNumber, o.TrackingNumber, o.Status })
            .ToListAsync(ct);

        if (orders.Count == 0)
        {
            logger.LogDebug("MeaSoft polling: yangilanishni kutadigan buyurtma yo'q");
            return;
        }

        logger.LogInformation("MeaSoft polling: {Count} ta buyurtma tekshirilmoqda", orders.Count);

        var updated = 0;
        foreach (var o in orders)
        {
            if (string.IsNullOrEmpty(o.TrackingNumber)) continue;

            var result = await meaSoft.GetStatusAsync(o.TrackingNumber, ct);

            // Status o'zgarmadimi?
            if (result.MappedStatus == o.Status || result.RawStatus == "ERROR")
                continue;

            // Status yangilash + history yozish
            var order = await db.Orders.FindAsync(new object[] { o.Id }, ct);
            if (order is null) continue;

            var oldStatus = order.Status;
            order.Status = result.MappedStatus;
            if (result.MappedStatus == OrderStatus.Yetkazildi)
                order.DeliveredAt = result.LastUpdate;

            db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                OldStatus = oldStatus,
                NewStatus = result.MappedStatus,
                Comment = $"[MeaSoft] {result.RawStatus}: {result.StatusComment ?? ""}",
                ChangedByUserId = null,
            });

            updated++;
            logger.LogInformation("Order {OrderNumber}: {Old} → {New} (MeaSoft: {Raw})",
                o.OrderNumber, oldStatus, result.MappedStatus, result.RawStatus);

            // Mijozga xabar
            try
            {
                await notify.NotifyOrderStatusChangedAsync(
                    order.UserId, order.OrderNumber, oldStatus, result.MappedStatus,
                    order.TrackingNumber, ct);
            }
            catch (Exception ex) { logger.LogWarning(ex, "Notify xato"); }
        }

        if (updated > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("✅ MeaSoft polling: {Updated} ta buyurtma yangilandi", updated);
        }
    }
}
