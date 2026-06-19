using EduKitob.Domain.Common;
using EduKitob.Domain.Enums;

namespace EduKitob.Domain.Entities;

public class Order : BaseEntity
{
    public string OrderNumber { get; set; } = string.Empty;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid? DillerId { get; set; }
    public Diller? Diller { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Yangi;

    public decimal SubTotal { get; set; }
    public decimal DeliveryFee { get; set; } = 0;
    public decimal DiscountAmount { get; set; } = 0;
    public decimal TotalAmount { get; set; }

    public string DeliveryAddress { get; set; } = string.Empty;
    public Guid? AddressId { get; set; }
    public Address? Address { get; set; }

    // To'lov ma'lumotlari
    public PaymentMethod? PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Kutilmoqda;
    public string? PaymentReceiptUrl { get; set; }   // Karta o'tkazmasi cheki (skrinshot)
    public DateTime? PaidAt { get; set; }

    public string? Note { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }

    public bool IsTelegramOrder { get; set; } = false;
    public string? TelegramChatId { get; set; }

    public ICollection<OrderItem> Items { get; set; } = [];
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = [];
}
