using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public enum ShipmentStatus
{
    Yaratildi = 1,
    Olindi = 2,
    YoldаYuborildi = 3,
    OmboryyiVayetlandi = 4,
    Yetkazildi = 5,
    Qaytarildi = 6,
    Bekor_qilindi = 7
}

public enum DeliveryProvider
{
    EMU = 1,        // Pochta.uz EMU
    BTS = 2,        // BTS Express
    UzPost = 3,     // O'zbekiston Pochtasi (oddiy)
    Yandex = 4,     // Yandex Delivery
    Own = 5         // O'z kuryer
}

public class Shipment : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public DeliveryProvider Provider { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Yaratildi;

    public decimal Cost { get; set; }
    public decimal Weight { get; set; }
    public string? FromAddress { get; set; }
    public string ToAddress { get; set; } = string.Empty;

    public DateTime? PickedUpAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string? LabelUrl { get; set; }
    public string? ProviderResponseJson { get; set; }
}
