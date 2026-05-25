using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EduKitob.Infrastructure.Services;

/// <summary>
/// Eskiz.uz SMS service integratsiyasi.
/// Sozlash: appsettings.json -> Sms:Eskiz:{Email, Password}
/// </summary>
public class SmsService(IConfiguration config, ILogger<SmsService> logger, IHttpClientFactory http)
{
    private readonly string _email = config["Sms:Eskiz:Email"] ?? "";
    private readonly string _password = config["Sms:Eskiz:Password"] ?? "";
    private readonly string _from = config["Sms:Eskiz:From"] ?? "4546";
    private string? _token;
    private DateTime _tokenExpires = DateTime.MinValue;

    private const string BaseUrl = "https://notify.eskiz.uz/api";

    private async Task<string?> GetTokenAsync(CancellationToken ct)
    {
        if (_token is not null && _tokenExpires > DateTime.UtcNow.AddMinutes(5))
            return _token;

        try
        {
            using var client = http.CreateClient();
            var formData = new MultipartFormDataContent
            {
                { new StringContent(_email), "email" },
                { new StringContent(_password), "password" }
            };
            var resp = await client.PostAsync($"{BaseUrl}/auth/login", formData, ct);
            var json = await resp.Content.ReadAsStringAsync(ct);

            if (!resp.IsSuccessStatusCode)
            {
                logger.LogWarning("Eskiz auth failed: {Json}", json);
                return null;
            }

            var result = JsonSerializer.Deserialize<EskizAuthResponse>(json);
            _token = result?.Data?.Token;
            _tokenExpires = DateTime.UtcNow.AddDays(25);
            return _token;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Eskiz authentication error");
            return null;
        }
    }

    /// <summary>SMS yuborish</summary>
    public async Task<bool> SendSmsAsync(string phone, string message, CancellationToken ct = default)
    {
        var token = await GetTokenAsync(ct);
        if (token is null)
        {
            logger.LogWarning("SMS yuborib bo'lmadi: token yo'q. Test rejimi: {Phone}: {Message}", phone, message);
            return false;
        }

        try
        {
            using var client = http.CreateClient();
            client.DefaultRequestHeaders.Authorization = new("Bearer", token);

            var phoneFormatted = phone.Replace("+", "").Replace(" ", "");
            var formData = new MultipartFormDataContent
            {
                { new StringContent(phoneFormatted), "mobile_phone" },
                { new StringContent(message), "message" },
                { new StringContent(_from), "from" }
            };

            var resp = await client.PostAsync($"{BaseUrl}/message/sms/send", formData, ct);
            var responseText = await resp.Content.ReadAsStringAsync(ct);
            logger.LogInformation("SMS sent to {Phone}: {Status}, Response: {Resp}",
                phone, resp.StatusCode, responseText);
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SMS yuborish xatosi: {Phone}", phone);
            return false;
        }
    }

    /// <summary>OTP kod yuborish</summary>
    public Task<bool> SendOtpAsync(string phone, string code, CancellationToken ct = default)
        => SendSmsAsync(phone, $"EduKitob tasdiqlash kodi: {code}. Hech kimga aytmang!", ct);

    /// <summary>Buyurtma haqida xabar berish</summary>
    public Task<bool> SendOrderNotificationAsync(string phone, string orderNumber, string status, CancellationToken ct = default)
        => SendSmsAsync(phone, $"EduKitob: Buyurtmangiz #{orderNumber} holati o'zgardi: {status}", ct);
}

internal class EskizAuthResponse
{
    [JsonPropertyName("message")] public string? Message { get; set; }
    [JsonPropertyName("data")] public EskizAuthData? Data { get; set; }
}

internal class EskizAuthData
{
    [JsonPropertyName("token")] public string? Token { get; set; }
}
