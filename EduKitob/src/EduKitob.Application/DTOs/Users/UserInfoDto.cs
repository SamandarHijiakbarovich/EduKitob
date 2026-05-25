using EduKitob.Domain.Enums;

namespace EduKitob.Application.DTOs.Auth;

public record UserInfoDto(
    Guid Id,
    string FullName,
    string Phone,
    string? Email,
    UserRole Role,
    bool IsActive,
    bool IsVerified,
    string? TelegramId,
    string? RegionName
);
