using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class RecentlyViewed : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid BookId { get; set; }
    public Book Book { get; set; } = null!;

    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;
}
