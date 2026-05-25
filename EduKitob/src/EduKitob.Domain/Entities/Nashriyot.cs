using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class Nashriyot : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? Website { get; set; }
    public string? Description { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; } = false;

    public ICollection<Book> Books { get; set; } = [];
}
