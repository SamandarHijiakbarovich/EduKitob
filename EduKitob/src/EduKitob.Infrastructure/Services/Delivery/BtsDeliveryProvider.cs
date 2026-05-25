using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using DomainDeliveryProvider = EduKitob.Domain.Entities.DeliveryProvider;

namespace EduKitob.Infrastructure.Services.Delivery;

/// <summary>
/// BTS Express integratsiyasi. bts.uz orqali shartnoma kerak.
/// Hozir mock rejimda — kalit kelganda almashtiriladi.
/// </summary>
public class BtsDeliveryProvider(
    IConfiguration config,
    IHttpClientFactory http,
    ILogger<BtsDeliveryProvider> logger) : IDeliveryProvider
{
    private readonly string? _apiKey = config["Delivery:Bts:ApiKey"];
    private bool IsMockMode => string.IsNullOrEmpty(_apiKey) || _apiKey.StartsWith("YOUR_");

    public DomainDeliveryProvider Name => DomainDeliveryProvider.BTS;
    public string DisplayName => "BTS Express";

    public Task<DeliveryQuote> GetQuoteAsync(DeliveryQuoteRequest request, CancellationToken ct = default)
    {
        // BTS qimmatroq, lekin tez (1 kun Toshkent, 2 kun viloyat)
        var basePrice = 18000m;
        var weightPrice = request.Weight * 3000m;
        var price = Math.Round((basePrice + weightPrice) / 100m) * 100m;

        return Task.FromResult(new DeliveryQuote(
            Provider: DomainDeliveryProvider.BTS,
            DisplayName: "BTS Express",
            Price: price,
            EstimatedDays: 1,
            Description: "Tez yetkazish — eshikkacha"
        ));
    }

    public Task<ShipmentCreateResult> CreateShipmentAsync(ShipmentCreateRequest request, CancellationToken ct = default)
    {
        if (!IsMockMode) throw new NotImplementedException("BTS production API");
        var tracking = $"BTS{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(100000, 999999)}";
        return Task.FromResult(new ShipmentCreateResult(true, tracking, null, 20000));
    }

    public Task<ShipmentTrackingResult> TrackAsync(string trackingNumber, CancellationToken ct = default)
    {
        return Task.FromResult(new ShipmentTrackingResult(
            trackingNumber, ShipmentStatus.YoldаYuborildi, "Kuryer yo'lda",
            DateTime.UtcNow.AddHours(-2)
        ));
    }

    public Task<bool> CancelShipmentAsync(string t, CancellationToken ct = default) => Task.FromResult(true);
    public Task<byte[]?> GetLabelAsync(string t, CancellationToken ct = default) => Task.FromResult<byte[]?>(null);
}
