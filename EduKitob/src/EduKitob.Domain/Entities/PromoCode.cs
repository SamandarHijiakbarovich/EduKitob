using EduKitob.Domain.Common;

namespace EduKitob.Domain.Entities;

public enum PromoType
{
    Percent = 1,   // X% chegirma
    Fixed = 2,     // X so'm chegirma
    FreeDelivery = 3
}

public class PromoCode : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }

    public PromoType Type { get; set; }
    public decimal Value { get; set; }   // % yoki so'm

    public decimal? MinOrderAmount { get; set; }
    public decimal? MaxDiscount { get; set; }

    public int? UsageLimit { get; set; }    // jami necha marta ishlatish mumkin (null = cheksiz)
    public int UsageCount { get; set; } = 0;
    public int? PerUserLimit { get; set; }  // bir userga necha marta (null = bir marta)

    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }

    public bool IsActive { get; set; } = true;
}

public class PromoCodeUsage : BaseEntity
{
    public Guid PromoCodeId { get; set; }
    public PromoCode PromoCode { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public decimal DiscountAmount { get; set; }
}
