using System.ComponentModel.DataAnnotations;
using EduKitob.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EduKitob.Api.Controllers;

[Tags("OTP")]
[EnableRateLimiting("strict")]
public class OtpController(OtpService otpService) : BaseController
{
    /// <summary>OTP kod yuborish</summary>
    [HttpPost("send")]
    public async Task<IActionResult> Send([FromBody] SendOtpDto dto, CancellationToken ct)
    {
        var (ok, error) = await otpService.SendOtpAsync(dto.Phone, ct);
        if (!ok) return BadRequest(new { error });
        return Ok(new { message = "Kod yuborildi", debug = error });
    }

    /// <summary>OTP kodni tekshirish</summary>
    [HttpPost("verify")]
    public IActionResult Verify([FromBody] VerifyOtpDto dto)
    {
        var ok = otpService.VerifyOtp(dto.Phone, dto.Code);
        return ok ? Ok(new { verified = true }) : BadRequest(new { error = "Kod noto'g'ri yoki muddati o'tgan" });
    }
}

public record SendOtpDto([Required, Phone] string Phone);
public record VerifyOtpDto([Required, Phone] string Phone, [Required] string Code);
