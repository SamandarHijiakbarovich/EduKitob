using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class Repetitor : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string? Specialty { get; set; }
    public string? SchoolName { get; set; }
    public int? StudentCount { get; set; }
    public bool IsVerified { get; set; } = false;

    public Guid? DillerId { get; set; }
    public Diller? Diller { get; set; }
}
