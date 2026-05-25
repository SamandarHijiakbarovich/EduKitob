using EduKitob.Application.DTOs.Auth;
using EduKitob.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EduKitob.Api.Controllers;

[Tags("Auth")]
[EnableRateLimiting("strict")]
public class AuthController(IAuthService authService) : BaseController
{
    /// <summary>Tizimga kirish</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto, CancellationToken ct)
        => ToResponse(await authService.LoginAsync(dto, ct));

    /// <summary>Ro'yxatdan o'tish (Repetitor sifatida)</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto, CancellationToken ct)
        => ToResponse(await authService.RegisterAsync(dto, ct));

    /// <summary>Access tokenni yangilash</summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenDto dto, CancellationToken ct)
        => ToResponse(await authService.RefreshTokenAsync(dto.RefreshToken, ct));

    /// <summary>Parolni o'zgartirish</summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto, CancellationToken ct)
        => ToResponse(await authService.ChangePasswordAsync(CurrentUserId, dto, ct));

    /// <summary>Chiqish</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
        => ToResponse(await authService.LogoutAsync(CurrentUserId, ct));
}
