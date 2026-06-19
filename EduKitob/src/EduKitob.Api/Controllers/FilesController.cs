using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduKitob.Api.Controllers;

[Authorize]
[Tags("Files")]
public class FilesController(IWebHostEnvironment env) : BaseController
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private const long MaxFileSize = 5 * 1024 * 1024; // 5 MB

    /// <summary>Kitob rasmlarini yuklash (Admin/Nashriyot)</summary>
    [Authorize(Roles = "Admin,Nashriyot")]
    [HttpPost("upload/book-cover")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadBookCover(IFormFile file, CancellationToken ct)
    {
        var result = await SaveFileAsync(file, "books", ct);
        return result;
    }

    /// <summary>Nashriyot logosini yuklash</summary>
    [Authorize(Roles = "Admin,Nashriyot")]
    [HttpPost("upload/nashriyot-logo")]
    public async Task<IActionResult> UploadNashriyotLogo(IFormFile file, CancellationToken ct)
    {
        var result = await SaveFileAsync(file, "nashriyotlar", ct);
        return result;
    }

    /// <summary>Avatar yuklash</summary>
    [HttpPost("upload/avatar")]
    public async Task<IActionResult> UploadAvatar(IFormFile file, CancellationToken ct)
    {
        var result = await SaveFileAsync(file, "avatars", ct);
        return result;
    }

    /// <summary>To'lov cheki (karta o'tkazmasi skrinshoti) yuklash</summary>
    [HttpPost("upload/receipt")]
    public async Task<IActionResult> UploadReceipt(IFormFile file, CancellationToken ct)
    {
        var result = await SaveFileAsync(file, "receipts", ct);
        return result;
    }

    private async Task<IActionResult> SaveFileAsync(IFormFile file, string subFolder, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Fayl tanlanmagan" });

        if (file.Length > MaxFileSize)
            return BadRequest(new { error = $"Fayl hajmi {MaxFileSize / 1024 / 1024} MB dan oshmasligi kerak" });

        var ext = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(ext))
            return BadRequest(new { error = $"Faqat {string.Join(", ", AllowedExtensions)} formatdagi rasmlar" });

        var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        var uploadsDir = Path.Combine(webRoot, "uploads", subFolder);
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLower()}";
        var filePath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream, ct);

        var url = $"/uploads/{subFolder}/{fileName}";
        return Ok(new { url, fileName, size = file.Length });
    }
}
