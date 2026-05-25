using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using DomainDeliveryProvider = EduKitob.Domain.Entities.DeliveryProvider;

namespace EduKitob.Infrastructure.Services.Delivery;

/// <summary>
/// O'zbekiston Pochtasi (oddiy) — eng arzon, lekin sekin.
/// pochta.uz API'sidan foydalanadi.
/// </summary>
public class UzPostDeliveryProvider(
    IConfiguration config,
    IHttpClientFactory http,
    ILogger<UzPostDeliveryProvider> logger) : IDeliveryProvider
{
    public DomainDeliveryProvider Name => DomainDeliveryProvider.UzPost;
    public string DisplayName => "O'zbekiston Pochtasi";

    public Task<DeliveryQuote> GetQuoteAsync(DeliveryQuoteRequest request, CancellationToken ct = default)
    {
        // Eng arzon, lekin sekin (3-7 kun)
        var basePrice = 5000m;
        var weightPrice = request.Weight * 1000m;
        var price = Math.Round((basePrice + weightPrice) / 100m) * 100m;

        return Task.FromResult(new DeliveryQuote(
            Provider: DomainDeliveryProvider.UzPost,
            DisplayName: "O'zbekiston Pochtasi",
            Price: price,
            EstimatedDays: 5,
            Description: "Eng arzon — pochta bo'limidan olib ketiladi"
        ));
    }

    public Task<ShipmentCreateResult> CreateShipmentAsync(ShipmentCreateRequest request, CancellationToken ct = default)
    {
        var tracking = $"UP{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(100000, 999999)}";
        return Task.FromResult(new ShipmentCreateResult(true, tracking, null, 6000));
    }

    public Task<ShipmentTrackingResult> TrackAsync(string trackingNumber, CancellationToken ct = default)
    {
        return Task.FromResult(new ShipmentTrackingResult(
            trackingNumber, ShipmentStatus.YoldаYuborildi, "Pochta yo'lda",
            DateTime.UtcNow.AddDays(-1)
        ));
    }

    public Task<bool> CancelShipmentAsync(string t, CancellationToken ct = default) => Task.FromResult(true);
    public Task<byte[]?> GetLabelAsync(string t, CancellationToken ct = default) => Task.FromResult<byte[]?>(null);
}
