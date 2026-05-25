using EduKitob.Application.Services.Interfaces;
using EduKitob.Infrastructure.Services.Delivery;
using Microsoft.AspNetCore.Mvc;

namespace EduKitob.Api.Controllers;

[Tags("Delivery")]
public class DeliveryController(DeliveryRouter router) : BaseController
{
    /// <summary>Yetkazish variantlarini olish (narx va kun bilan)</summary>
    [HttpPost("quote")]
    public async Task<IActionResult> GetQuote([FromBody] DeliveryQuoteRequest request, CancellationToken ct)
    {
        var options = await router.GetOptionsAsync(request, ct);
        return Ok(options);
    }

    /// <summary>Yuborma kuzatish</summary>
    [HttpGet("track/{trackingNumber}")]
    public async Task<IActionResult> Track(string trackingNumber, CancellationToken ct)
    {
        // Tracking number prefix'idan provider'ni aniqlash
        var providerName = trackingNumber.StartsWith("EMU") ? Domain.Entities.DeliveryProvider.EMU :
                           trackingNumber.StartsWith("BTS") ? Domain.Entities.DeliveryProvider.BTS :
                           trackingNumber.StartsWith("UP")  ? Domain.Entities.DeliveryProvider.UzPost :
                           Domain.Entities.DeliveryProvider.EMU;

        var provider = router.GetProvider(providerName);
        if (provider is null) return NotFound(new { error = "Provider topilmadi" });

        var result = await provider.TrackAsync(trackingNumber, ct);
        return Ok(result);
    }
}
