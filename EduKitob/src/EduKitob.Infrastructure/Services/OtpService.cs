using Microsoft.Extensions.Caching.Memory;

namespace EduKitob.Infrastructure.Services;

public class OtpService(IMemoryCache cache, SmsService smsService)
{
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(5);
    private const int MaxAttemptsPerHour = 5;

    /// <summary>OTP yuborish</summary>
    public async Task<(bool ok, string? error)> SendOtpAsync(string phone, CancellationToken ct = default)
    {
        // Rate limiting
        var attemptsKey = $"otp_attempts:{phone}";
        var attempts = cache.GetOrCreate(attemptsKey, e =>
        {
            e.SetAbsoluteExpiration(TimeSpan.FromHours(1));
            return 0;
        });

        if (attempts >= MaxAttemptsPerHour)
            return (false, "SMS limiti tugadi. 1 soatdan keyin urinib ko'ring.");

        var code = Random.Shared.Next(100000, 999999).ToString();
        var key = $"otp:{phone}";
        cache.Set(key, code, OtpLifetime);
        cache.Set(attemptsKey, attempts + 1, TimeSpan.FromHours(1));

        var sent = await smsService.SendOtpAsync(phone, code, ct);
        if (!sent)
        {
            // Test rejimida bizga kerakli debug ma'lumot
            cache.Set($"otp_debug:{phone}", code, OtpLifetime);
            return (true, $"[TEST] Kod: {code}");
        }
        return (true, null);
    }

    /// <summary>OTP tekshirish</summary>
    public bool VerifyOtp(string phone, string code)
    {
        var key = $"otp:{phone}";
        if (cache.TryGetValue<string>(key, out var saved) && saved == code)
        {
            cache.Remove(key);
            return true;
        }
        return false;
    }
}
