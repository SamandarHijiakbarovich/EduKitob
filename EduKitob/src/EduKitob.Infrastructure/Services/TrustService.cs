using EduKitob.Application.Common;
using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduKitob.Infrastructure.Services;

/// <summary>
/// Mijozning ishonchlilik balini (TrustScore) boshqaradi.
/// Naqd to'lov rad etish, vaqtida olish kabi voqealar asosida ball o'zgaradi.
/// </summary>
public class TrustService(AppDbContext db, ILogger<TrustService> logger)
{
    // Ball o'zgarishlari
    public const int REJECT_PENALTY = -30;        // Naqd buyurtma rad etish
    public const int CANCEL_PENALTY = -15;        // Buyurtmani o'zi bekor qilish
    public const int RETURN_PENALTY = -20;        // Yetkazilgandan keyin qaytarish
    public const int SUCCESSFUL_REWARD = 5;       // Vaqtida olish
    public const int FIVE_SUCCESS_BONUS = 25;     // 5 ta ketma-ket muvaffaqiyat

    // Chegaralar
    public const int MIN_TRUSTED_SCORE = 80;      // Naqd uchun
    public const int MIN_CARD_ONLY_SCORE = 50;    // Faqat karta
    public const int BLACKLIST_SCORE = 20;        // Avtomatik blok

    // Kategoriyalar
    public TrustLevel GetLevel(int score) => score switch
    {
        >= MIN_TRUSTED_SCORE => TrustLevel.Trusted,
        >= MIN_CARD_ONLY_SCORE => TrustLevel.Limited,
        _ => TrustLevel.Restricted
    };

    /// <summary>Buyurtma berishdan oldin tekshirish</summary>
    public async Task<Result<OrderValidation>> ValidateOrderAsync(
        Guid userId, decimal amount, bool isCashOnDelivery, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return Result<OrderValidation>.NotFound();

        if (user.IsBlacklisted)
            return Result<OrderValidation>.Failure(
                $"❌ Hisobingiz blokirovkalangan. Sabab: {user.BlacklistReason}");

        if (user.UnpaidDeliveryDebt > 0)
            return Result<OrderValidation>.Failure(
                $"⚠️ Avval {user.UnpaidDeliveryDebt:N0} so'm yetkazish qarzini to'lang");

        var level = GetLevel(user.TrustScore);

        // Naqd to'lov shartlari
        if (isCashOnDelivery)
        {
            if (level == TrustLevel.Restricted)
                return Result<OrderValidation>.Failure(
                    "❌ Sizning ishonchlilik balingiz past. Faqat oldindan to'lov bilan buyurtma bering.");

            if (level == TrustLevel.Limited)
                return Result<OrderValidation>.Failure(
                    "⚠️ Naqd to'lov uchun yetarli ishonchlilik balingiz yo'q. Click yoki Payme orqali to'lang.");

            // Yangi mijoz uchun chegaralar
            if (user.SuccessfulOrders == 0)
            {
                const decimal NEW_USER_CASH_LIMIT = 100_000m;
                if (amount > NEW_USER_CASH_LIMIT)
                    return Result<OrderValidation>.Failure(
                        $"💳 Birinchi buyurtmangiz {NEW_USER_CASH_LIMIT:N0} so'mdan oshmasligi kerak. " +
                        "Kattaroq summa uchun Click/Payme orqali to'lang yoki kichikroq buyurtma qiling.");
            }
        }

        return Result<OrderValidation>.Success(new OrderValidation(
            Allowed: true,
            TrustScore: user.TrustScore,
            Level: level,
            RequiresPrepayment: !isCashOnDelivery,
            Message: GetWelcomeMessage(level, user.SuccessfulOrders)
        ));
    }

    /// <summary>Buyurtma muvaffaqiyatli yetkazildi</summary>
    public async Task OnOrderDeliveredAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return;

        user.SuccessfulOrders++;
        user.TrustScore = Math.Min(150, user.TrustScore + SUCCESSFUL_REWARD);

        // 5 ta ketma-ket muvaffaqiyat — bonus
        if (user.SuccessfulOrders % 5 == 0)
            user.TrustScore = Math.Min(150, user.TrustScore + FIVE_SUCCESS_BONUS);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("User {UserId} +score ({Score})", userId, user.TrustScore);
    }

    /// <summary>Naqd to'lov rad etildi — penalty</summary>
    public async Task OnOrderRejectedAsync(Guid userId, decimal deliveryCost, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return;

        user.RejectedOrders++;
        user.TrustScore += REJECT_PENALTY;
        user.UnpaidDeliveryDebt += deliveryCost; // Mijoz keyingi buyurtmada to'laydi

        // 3 marta rad etgan bo'lsa — blacklist
        if (user.RejectedOrders >= 3 || user.TrustScore < BLACKLIST_SCORE)
        {
            user.IsBlacklisted = true;
            user.BlacklistReason = $"{user.RejectedOrders} marta buyurtma rad etildi";
        }

        await db.SaveChangesAsync(ct);
        logger.LogWarning("User {UserId} rejected order. Score: {Score}, Debt: {Debt}",
            userId, user.TrustScore, user.UnpaidDeliveryDebt);
    }

    public async Task OnOrderCancelledAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return;
        user.CancelledOrders++;
        user.TrustScore = Math.Max(0, user.TrustScore + CANCEL_PENALTY);
        await db.SaveChangesAsync(ct);
    }

    private static string GetWelcomeMessage(TrustLevel level, int successful) => level switch
    {
        TrustLevel.Trusted => successful > 10 ? "🏆 VIP mijoz" : "✅ Ishonchli mijoz",
        TrustLevel.Limited => "⚠️ Faqat oldindan to'lov mavjud",
        _ => "🔴 Cheklangan hisob"
    };
}

public enum TrustLevel
{
    Trusted = 1,    // Hammasi
    Limited = 2,    // Faqat karta
    Restricted = 3  // Cheklangan
}

public record OrderValidation(
    bool Allowed,
    int TrustScore,
    TrustLevel Level,
    bool RequiresPrepayment,
    string Message
);
