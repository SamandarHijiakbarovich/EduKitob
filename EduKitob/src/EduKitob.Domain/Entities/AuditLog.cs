using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class AuditLog : BaseEntity
{
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public string Action { get; set; } = string.Empty;       // "BookCreated", "OrderStatusChanged", "UserLogin" va h.k.
    public string EntityType { get; set; } = string.Empty;   // "Book", "Order", "User"
    public Guid? EntityId { get; set; }                      // qaysi yozuv
    public string? Description { get; set; }                 // qisqacha tavsif
    public string? OldValue { get; set; }                    // eski qiymat (JSON)
    public string? NewValue { get; set; }                    // yangi qiymat (JSON)
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
