using EduKitob.Domain.Enums;

namespace EduKitob.Application.Services.Interfaces;

/// <summary>
/// Mijozga xabar yuborish (Telegram + SMS).
/// Telegram ID bo'lsa Telegram, bo'lmasa SMS yuboradi.
/// </summary>
public interface INotificationService
{
    /// <summary>Buyurtma statusi o'zgarganda mijozga xabar</summary>
    Task NotifyOrderStatusChangedAsync(
        Guid userId,
        string orderNumber,
        OrderStatus oldStatus,
        OrderStatus newStatus,
        string? trackingNumber = null,
        CancellationToken ct = default);

    /// <summary>Buyurtma kuryerga yuborilganda</summary>
    Task NotifyOrderDispatchedAsync(
        Guid userId,
        string orderNumber,
        string trackingNumber,
        CancellationToken ct = default);
}
