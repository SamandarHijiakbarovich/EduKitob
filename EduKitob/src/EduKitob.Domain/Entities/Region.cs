using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public class Region : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string NameUz { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<User> Users { get; set; } = [];
    public ICollection<Diller> Dillerlar { get; set; } = [];
    public ICollection<Address> Addresses { get; set; } = [];
}
