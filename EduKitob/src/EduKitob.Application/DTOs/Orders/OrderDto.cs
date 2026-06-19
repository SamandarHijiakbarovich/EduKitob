using System.ComponentModel.DataAnnotations;
using EduKitob.Domain.Enums;

namespace EduKitob.Application.DTOs.Orders;

public record OrderDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    string StatusLabel,
    decimal SubTotal,
    decimal DeliveryFee,
    decimal DiscountAmount,
    decimal TotalAmount,
    string DeliveryAddress,
    string? Note,
    string? TrackingNumber,
    bool IsTelegramOrder,
    PaymentMethod? PaymentMethod,
    PaymentStatus PaymentStatus,
    string PaymentStatusLabel,
    string? PaymentReceiptUrl,
    DateTime? PaidAt,
    string UserFullName,
    string UserPhone,
    string? DillerName,
    List<OrderItemDto> Items,
    DateTime CreatedAt,
    DateTime? DeliveredAt
);

public record OrderItemDto(
    Guid BookId,
    string BookTitle,
    string? BookCoverUrl,
    string NashriyotName,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice
);

public record CreateOrderDto(
    [Required] List<OrderItemCreateDto> Items,
    [Required, MaxLength(1000)] string DeliveryAddress,
    Guid? AddressId = null,
    Guid? DillerId = null,
    string? Note = null
);

public record OrderItemCreateDto(
    [Required] Guid BookId,
    [Required, Range(1, 1000)] int Quantity
);

public record OrderListDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    string StatusLabel,
    decimal TotalAmount,
    int ItemCount,
    string UserFullName,
    string UserPhone,
    bool IsTelegramOrder,
    PaymentMethod? PaymentMethod,
    PaymentStatus PaymentStatus,
    string PaymentStatusLabel,
    string? PaymentReceiptUrl,
    DateTime CreatedAt,
    string? TrackingNumber
);

public record UpdateOrderStatusDto(
    [Required] OrderStatus Status,
    string? Comment = null,
    string? TrackingNumber = null
);

public record OrderFilterDto(
    OrderStatus? Status = null,
    Guid? UserId = null,
    Guid? DillerId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    bool? IsTelegramOrder = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20
);
