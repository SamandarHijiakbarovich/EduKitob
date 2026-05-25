using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class Diller : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string BusinessName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public Guid RegionId { get; set; }
    public Region Region { get; set; } = null!;

    public bool IsActive { get; set; } = true;
    public decimal CommissionRate { get; set; } = 0m;

    public ICollection<Repetitor> Repetitorlar { get; set; } = [];
    public ICollection<Order> Orders { get; set; } = [];
}
