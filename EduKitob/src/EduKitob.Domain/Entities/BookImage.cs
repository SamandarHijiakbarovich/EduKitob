using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class BookImage : BaseEntity
{
    public Guid BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string ImageUrl { get; set; } = string.Empty;
    public bool IsMain { get; set; } = false;
    public int SortOrder { get; set; } = 0;
}
