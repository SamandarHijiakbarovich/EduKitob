using System.ComponentModel.DataAnnotations;
using EduKitob.Domain.Enums;

namespace EduKitob.Application.DTOs.Auth;

public record LoginDto(
    [Required, Phone] string Phone,
    [Required, MinLength(6)] string Password
);

/// <summary>
/// Ro'yxatdan o'tish DTO.
/// Faqat Mijoz va Repetitor rolini tanlash mumkin.
/// Admin / Diller / Nashriyot — admin tomonidan tayinlanadi.
/// </summary>
public record RegisterDto(
    [Required, MaxLength(200)] string FullName,
    [Required, Phone] string Phone,
    [Required, MinLength(6)] string Password,
    UserRole Role = UserRole.Mijoz,   // Default: oddiy mijoz
    string? TelegramId = null,
    Guid? RegionId = null
);

public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserInfoDto User
);

public record RefreshTokenDto([Required] string RefreshToken);

public record ChangePasswordDto(
    [Required] string OldPassword,
    [Required, MinLength(6)] string NewPassword
);
