using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;

namespace EduKitob.Infrastructure.Services;

public class NotificationService(
    AppDbContext db,
    IConfiguration config,
    SmsService sms,
    ILogger<NotificationService> logger) : INotificationService
{
    private readonly TelegramBotClient? _bot = CreateBot(config);

    private static TelegramBotClient? CreateBot(IConfiguration cfg)
    {
        var token = cfg["Telegram:BotToken"];
        if (string.IsNullOrEmpty(token) || token.StartsWith("YOUR_")) return null;
        try { return new TelegramBotClient(token); }
        catch { return null; }
    }

    public async Task NotifyOrderStatusChangedAsync(
        Guid userId,
        string orderNumber,
        OrderStatus oldStatus,
        OrderStatus newStatus,
        string? trackingNumber = null,
        CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync(new object[] { userId }, ct);
        if (user is null) return;

        var emoji = GetStatusEmoji(newStatus);
        var label = GetStatusLabel(newStatus);

        // Yozma xabar
        var tgText = $"""
            📦 Buyurtma yangilanishi

            Raqam: `{orderNumber}`
            Holat: {emoji} *{label}*
            {(trackingNumber is null ? "" : $"\nKuryer kodi: `{trackingNumber}`")}

            👉 [Buyurtmani ko'rish](https://edukitob.uz/orders)
            """;

        var smsText = $"EduKitob: Buyurtma {orderNumber} - {label} {emoji}";

        // DB notification
        db.Notifications.Add(new Notification
        {
            UserId = user.Id,
            Title = $"Buyurtma {orderNumber}",
            Message = $"Holat: {label}",
            Type = "order_status",
            ActionUrl = $"/orders",
        });

        try { await db.SaveChangesAsync(ct); }
        catch (Exception ex) { logger.LogWarning(ex, "Notification DB yozish xatosi"); }

        // Telegram (agar TelegramId bo'lsa, eng tezroq va arzon)
        if (_bot is not null && !string.IsNullOrEmpty(user.TelegramId))
        {
            try
            {
                await _bot.SendMessage(user.TelegramId, tgText, parseMode: ParseMode.Markdown, cancellationToken: ct);
                logger.LogInformation("Telegram notify yuborildi: {Phone} → {Order}", user.Phone, orderNumber);
                return; // SMS yubormaymiz, ortiqcha
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Telegram xato, SMS ga o'tamiz: {Phone}", user.Phone);
            }
        }

        // SMS fallback
        if (!string.IsNullOrEmpty(user.Phone))
        {
            try { await sms.SendSmsAsync(user.Phone, smsText, ct); }
            catch (Exception ex) { logger.LogError(ex, "SMS xato: {Phone}", user.Phone); }
        }
    }

    public async Task NotifyOrderDispatchedAsync(
        Guid userId,
        string orderNumber,
        string trackingNumber,
        CancellationToken ct = default)
    {
        await NotifyOrderStatusChangedAsync(userId, orderNumber, OrderStatus.Tasdiqlangan, OrderStatus.Yig_ilmoqda, trackingNumber, ct);
    }

    private static string GetStatusEmoji(OrderStatus s) => s switch
    {
        OrderStatus.Yangi => "🆕",
        OrderStatus.Tasdiqlangan => "✅",
        OrderStatus.Yig_ilmoqda => "📦",
        OrderStatus.YetkazilmOqda => "🚚",
        OrderStatus.Yetkazildi => "🎉",
        OrderStatus.Bekor_qilindi => "❌",
        OrderStatus.Qaytarildi => "↩️",
        _ => "📋",
    };

    private static string GetStatusLabel(OrderStatus s) => s switch
    {
        OrderStatus.Yig_ilmoqda => "Yig'ilmoqda",
        OrderStatus.YetkazilmOqda => "Yetkazilmoqda",
        OrderStatus.Bekor_qilindi => "Bekor qilindi",
        _ => s.ToString(),
    };
}
