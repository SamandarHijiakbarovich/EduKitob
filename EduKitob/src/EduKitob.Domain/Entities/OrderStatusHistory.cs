using EduKitob.Domain.Common;
using EduKitob.Domain.Enums;

namespace EduKitob.Domain.Entities;

public class OrderStatusHistory : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public OrderStatus OldStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    public string? Comment { get; set; }
    public Guid? ChangedByUserId { get; set; }
}
