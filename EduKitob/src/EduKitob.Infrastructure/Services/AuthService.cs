using EduKitob.Application.Common;
using EduKitob.Application.DTOs.Auth;
using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Infrastructure.Services;

public class AuthService(AppDbContext db, JwtService jwt, IAuditService audit) : IAuthService
{
    public async Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto, CancellationToken ct = default)
    {
        var user = await db.Users
            .Include(u => u.Region)
            .FirstOrDefaultAsync(u => u.Phone == dto.Phone && !u.IsDeleted, ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return Result<AuthResponseDto>.Failure("Telefon raqam yoki parol noto'g'ri", 401);

        if (!user.IsActive)
            return Result<AuthResponseDto>.Failure("Hisobingiz bloklangan", 403);

        await audit.LogAsync("UserLogin", "User", user.Id, $"Kirish: {user.FullName}", userId: user.Id, ct: ct);
        return await BuildAuthResponse(user, ct);
    }

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(u => u.Phone == dto.Phone, ct))
            return Result<AuthResponseDto>.Failure("Bu telefon raqam allaqachon ro'yxatdan o'tgan");

        // Faqat Mijoz va Repetitor o'z-o'zidan ro'yxatdan o'ta oladi.
        // Admin/Diller/Nashriyot — admin tomonidan tayinlanadi.
        var allowedSelfRegister = dto.Role is UserRole.Mijoz or UserRole.Repetitor;
        var role = allowedSelfRegister ? dto.Role : UserRole.Mijoz;

        var user = new User
        {
            FullName = dto.FullName,
            Phone = dto.Phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = role,
            TelegramId = dto.TelegramId,
            RegionId = dto.RegionId,
            TrustScore = 100,
        };

        db.Users.Add(user);

        // Faqat Repetitor uchun profil yaratamiz (Mijoz uchun kerak emas)
        if (role == UserRole.Repetitor)
        {
            db.Repetitorlar.Add(new Repetitor { UserId = user.Id });
        }

        await db.SaveChangesAsync(ct);
        await audit.LogAsync("UserRegistered", "User", user.Id,
            $"Yangi foydalanuvchi: {user.FullName} ({user.Phone}) — {role}", userId: user.Id, ct: ct);

        await db.Entry(user).Reference(u => u.Region).LoadAsync(ct);
        return await BuildAuthResponse(user, ct);
    }

    public async Task<Result<AuthResponseDto>> RefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        var user = await db.Users
            .Include(u => u.Region)
            .FirstOrDefaultAsync(u => u.RefreshToken == refreshToken && !u.IsDeleted, ct);

        if (user is null || user.RefreshTokenExpiry < DateTime.UtcNow)
            return Result<AuthResponseDto>.Failure("Refresh token yaroqsiz yoki muddati o'tgan", 401);

        return await BuildAuthResponse(user, ct);
    }

    public async Task<Result<bool>> ChangePasswordAsync(Guid userId, ChangePasswordDto dto, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return Result<bool>.NotFound();

        if (!BCrypt.Net.BCrypt.Verify(dto.OldPassword, user.PasswordHash))
            return Result<bool>.Failure("Eski parol noto'g'ri");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        user.RefreshToken = null;
        await db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> LogoutAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return Result<bool>.NotFound();

        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        await db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }

    private async Task<Result<AuthResponseDto>> BuildAuthResponse(User user, CancellationToken ct)
    {
        var (accessToken, expires) = jwt.GenerateAccessToken(user);
        var (refreshToken, refreshExpiry) = jwt.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = refreshExpiry;
        await db.SaveChangesAsync(ct);

        var userInfo = new UserInfoDto(
            user.Id, user.FullName, user.Phone, user.Email,
            user.Role, user.IsActive, user.IsVerified,
            user.TelegramId, user.Region?.Name
        );

        return Result<AuthResponseDto>.Success(new AuthResponseDto(accessToken, refreshToken, expires, userInfo));
    }
}
