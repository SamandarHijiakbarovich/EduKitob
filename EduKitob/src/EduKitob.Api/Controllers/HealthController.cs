using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Api.Controllers;

[ApiController]
[Route("api/health")]
[Tags("Health")]
public class HealthController(AppDbContext db) : ControllerBase
{
    /// <summary>Servis va DB holatini tekshirish</summary>
    [HttpGet]
    public async Task<IActionResult> Check(CancellationToken ct)
    {
        var dbOk = false;
        string? dbError = null;
        try
        {
            dbOk = await db.Database.CanConnectAsync(ct);
        }
        catch (Exception ex) { dbError = ex.Message; }

        return Ok(new
        {
            status = dbOk ? "healthy" : "degraded",
            timestamp = DateTime.UtcNow,
            services = new
            {
                api = "up",
                database = dbOk ? "up" : "down",
                dbError
            },
            version = "1.0.0"
        });
    }
}
