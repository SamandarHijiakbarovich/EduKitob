using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class Address : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string FullAddress { get; set; } = string.Empty;
    public string? Street { get; set; }
    public string? District { get; set; }
    public Guid RegionId { get; set; }
    public Region Region { get; set; } = null!;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsDefault { get; set; } = false;
}
