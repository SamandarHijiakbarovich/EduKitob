using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class CartItem : BaseEntity
{
    public Guid CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public Guid BookId { get; set; }
    public Book Book { get; set; } = null!;

    public int Quantity { get; set; } = 1;
}
