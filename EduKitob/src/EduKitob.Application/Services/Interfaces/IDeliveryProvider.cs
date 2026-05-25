using EduKitob.Domain.Entities;

namespace EduKitob.Application.Services.Interfaces;

/// <summary>
/// Logistika providerlari uchun umumiy interfeys
/// (EMU, BTS, UzPost va boshqalar)
/// </summary>
public interface IDeliveryProvider
{
    DeliveryProvider Name { get; }
    string DisplayName { get; }

    /// <summary>Yetkazish narxini hisoblash</summary>
    Task<DeliveryQuote> GetQuoteAsync(DeliveryQuoteRequest request, CancellationToken ct = default);

    /// <summary>Yuborma yaratish (tracking number qaytaradi)</summary>
    Task<ShipmentCreateResult> CreateShipmentAsync(ShipmentCreateRequest request, CancellationToken ct = default);

    /// <summary>Yuborma holatini olish</summary>
    Task<ShipmentTrackingResult> TrackAsync(string trackingNumber, CancellationToken ct = default);

    /// <summary>Yuborma bekor qilish</summary>
    Task<bool> CancelShipmentAsync(string trackingNumber, CancellationToken ct = default);

    /// <summary>Yorliq (label) PDF olish</summary>
    Task<byte[]?> GetLabelAsync(string trackingNumber, CancellationToken ct = default);
}

public record DeliveryQuoteRequest(
    Guid FromRegionId,
    Guid ToRegionId,
    decimal Weight,
    decimal? DeclaredValue = null
);

public record DeliveryQuote(
    DeliveryProvider Provider,
    string DisplayName,
    decimal Price,
    int EstimatedDays,
    string? Description = null
);

public record ShipmentCreateRequest(
    Guid OrderId,
    string OrderNumber,
    string FromName,
    string FromPhone,
    string FromAddress,
    string ToName,
    string ToPhone,
    string ToAddress,
    Guid ToRegionId,
    decimal Weight,
    decimal DeclaredValue
);

public record ShipmentCreateResult(
    bool Success,
    string? TrackingNumber,
    string? LabelUrl,
    decimal Cost,
    string? ErrorMessage = null
);

public record ShipmentTrackingResult(
    string TrackingNumber,
    ShipmentStatus Status,
    string StatusText,
    DateTime LastUpdate,
    List<TrackingEvent>? Events = null
);

public record TrackingEvent(
    DateTime Time,
    string Location,
    string Description
);
