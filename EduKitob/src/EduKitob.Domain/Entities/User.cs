using EduKitob.Domain.Common;
using EduKitob.Domain.Enums;

namespace EduKitob.Domain.Entities;

public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; } = false;
    public string? TelegramId { get; set; }
    public string? TelegramUsername { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }

    public Guid? RegionId { get; set; }
    public Region? Region { get; set; }

    // 🛡 Ishonchlilik tizimi
    public int TrustScore { get; set; } = 100;
    public int SuccessfulOrders { get; set; } = 0;
    public int RejectedOrders { get; set; } = 0;
    public int CancelledOrders { get; set; } = 0;
    public DateTime? LastOrderAt { get; set; }
    public bool IsBlacklisted { get; set; } = false;
    public string? BlacklistReason { get; set; }
    public decimal UnpaidDeliveryDebt { get; set; } = 0;

    public ICollection<Order> Orders { get; set; } = [];
    public ICollection<Address> Addresses { get; set; } = [];

    // Repetitor uchun
    public Repetitor? RepetitorProfile { get; set; }

    // Diller uchun
    public Diller? DillerProfile { get; set; }

    // Nashriyot uchun
    public Nashriyot? NashriyotProfile { get; set; }
}
