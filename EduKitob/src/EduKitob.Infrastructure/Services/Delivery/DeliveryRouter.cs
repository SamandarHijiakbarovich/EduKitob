using EduKitob.Application.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace EduKitob.Infrastructure.Services.Delivery;

/// <summary>
/// Bir nechta provider'lardan quote olib, mijozga variantlarni qaytaradi.
/// </summary>
public class DeliveryRouter(
    IEnumerable<IDeliveryProvider> providers,
    ILogger<DeliveryRouter> logger)
{
    public async Task<List<DeliveryQuote>> GetOptionsAsync(
        DeliveryQuoteRequest request,
        CancellationToken ct = default)
    {
        var providersList = providers.ToList();
        logger.LogInformation("DeliveryRouter: {Count} providers found: {Names}",
            providersList.Count,
            string.Join(", ", providersList.Select(p => p.Name)));

        if (providersList.Count == 0)
        {
            logger.LogWarning("Hech qanday delivery provider topilmadi!");
            return new List<DeliveryQuote>();
        }

        var results = new List<DeliveryQuote>();
        foreach (var p in providersList)
        {
            try
            {
                var quote = await p.GetQuoteAsync(request, ct);
                if (quote is not null) results.Add(quote);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Provider {Provider} quote xato", p.Name);
            }
        }

        return results.OrderBy(q => q.Price).ToList();
    }

    public IDeliveryProvider? GetProvider(Domain.Entities.DeliveryProvider name)
        => providers.FirstOrDefault(p => p.Name == name);
}
