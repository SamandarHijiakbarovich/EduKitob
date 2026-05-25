using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using DomainDeliveryProvider = EduKitob.Domain.Entities.DeliveryProvider;

namespace EduKitob.Infrastructure.Services.Delivery;

/// <summary>
/// EMU (Pochta.uz Ekspress) integratsiyasi.
///
/// PRODUCTION REJIMIDA:
///   1. partner.pochta.uz orqali API key oling
///   2. appsettings.json ga qo'ying: Delivery:Emu:ApiKey, BaseUrl
///   3. Bu klass haqiqiy HTTP chaqiriqlarini amalga oshiradi
///
/// HOZIR (MOCK REJIMI):
///   Real API yo'q — narxlar va tracking statuslar simulyatsiya qilinadi.
/// </summary>
public class EmuDeliveryProvider(
    IConfiguration config,
    IHttpClientFactory http,
    ILogger<EmuDeliveryProvider> logger) : IDeliveryProvider
{
    private readonly string? _apiKey = config["Delivery:Emu:ApiKey"];
    private readonly string _baseUrl = config["Delivery:Emu:BaseUrl"] ?? "https://api.pochta.uz/v1";
    private readonly string _senderRegionId = config["Delivery:Emu:SenderRegionId"] ?? "tsh"; // Toshkent
    private bool IsMockMode => string.IsNullOrEmpty(_apiKey) || _apiKey.StartsWith("YOUR_");

    public DomainDeliveryProvider Name => DomainDeliveryProvider.EMU;
    public string DisplayName => "EMU Pochta.uz";

    public async Task<DeliveryQuote> GetQuoteAsync(DeliveryQuoteRequest request, CancellationToken ct = default)
    {
        if (IsMockMode)
            return MockQuote(request);

        try
        {
            using var client = http.CreateClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");

            // Real API chaqirish (kalit kelganda)
            // var response = await client.PostAsJsonAsync($"{_baseUrl}/calculator", new {...}, ct);
            // var data = await response.Content.ReadFromJsonAsync<EmuQuoteResponse>(ct);

            logger.LogInformation("EMU quote: {From} → {To}, {Weight}kg",
                request.FromRegionId, request.ToRegionId, request.Weight);

            // Hozir ham mock — kalit kelganda almashtiriladi
            return MockQuote(request);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "EMU quote xatosi");
            return MockQuote(request);
        }
    }

    public async Task<ShipmentCreateResult> CreateShipmentAsync(ShipmentCreateRequest request, CancellationToken ct = default)
    {
        if (IsMockMode)
        {
            await Task.Delay(100, ct);
            var tracking = $"EMU{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(100000, 999999)}";
            return new ShipmentCreateResult(
                Success: true,
                TrackingNumber: tracking,
                LabelUrl: null,
                Cost: 15000,
                ErrorMessage: null
            );
        }

        // Real API (kalit kelganda):
        // POST /shipments/create
        // { sender, recipient, weight, declared_value, service: "EMU" }
        throw new NotImplementedException("EMU production API integratsiyasi kerak");
    }

    public async Task<ShipmentTrackingResult> TrackAsync(string trackingNumber, CancellationToken ct = default)
    {
        if (IsMockMode)
        {
            await Task.Delay(50, ct);
            // Mock tracking — vaqtga qarab status ko'rsatadi
            var hash = Math.Abs(trackingNumber.GetHashCode() % 5);
            var status = (ShipmentStatus)(hash + 1);
            return new ShipmentTrackingResult(
                TrackingNumber: trackingNumber,
                Status: status,
                StatusText: GetStatusText(status),
                LastUpdate: DateTime.UtcNow.AddHours(-Random.Shared.Next(1, 24)),
                Events: new List<TrackingEvent>
                {
                    new(DateTime.UtcNow.AddDays(-2), "Toshkent omborxonasi", "Yuk qabul qilindi"),
                    new(DateTime.UtcNow.AddDays(-1), "Yo'lda", "Yetkazib berish jarayonida"),
                }
            );
        }

        // Real: GET /shipments/{trackingNumber}
        throw new NotImplementedException();
    }

    public Task<bool> CancelShipmentAsync(string trackingNumber, CancellationToken ct = default)
    {
        if (IsMockMode) return Task.FromResult(true);
        throw new NotImplementedException();
    }

    public Task<byte[]?> GetLabelAsync(string trackingNumber, CancellationToken ct = default)
    {
        if (IsMockMode) return Task.FromResult<byte[]?>(null);
        throw new NotImplementedException();
    }

    private DeliveryQuote MockQuote(DeliveryQuoteRequest request)
    {
        // Soddalashtirilgan: Toshkent uchun arzon, viloyatlar uchun qimmatroq
        var basePrice = 8000m;
        var weightPrice = request.Weight * 2000m;
        var price = basePrice + weightPrice;
        var days = 2;

        // Real loyihada region ID ga qarab masofa va narx hisoblash
        return new DeliveryQuote(
            Provider: DomainDeliveryProvider.EMU,
            DisplayName: "EMU Pochta.uz",
            Price: Math.Round(price / 100m) * 100m,
            EstimatedDays: days,
            Description: "Tezkor yetkazib berish — pochta bo'limidan olib ketiladi"
        );
    }

    private static string GetStatusText(ShipmentStatus status) => status switch
    {
        ShipmentStatus.Yaratildi => "Yaratildi",
        ShipmentStatus.Olindi => "Qabul qilindi",
        ShipmentStatus.YoldаYuborildi => "Yo'lda",
        ShipmentStatus.OmboryyiVayetlandi => "Omborga yetib keldi",
        ShipmentStatus.Yetkazildi => "Yetkazildi",
        ShipmentStatus.Qaytarildi => "Qaytarildi",
        _ => "Noma'lum"
    };
}
