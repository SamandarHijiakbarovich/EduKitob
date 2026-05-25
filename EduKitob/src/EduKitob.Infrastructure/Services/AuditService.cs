using System.Security.Claims;
using System.Text.Json;
using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EduKitob.Infrastructure.Services;

public class AuditService(
    AppDbContext db,
    IHttpContextAccessor httpContext,
    ILogger<AuditService> logger) : IAuditService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = false,
        ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles
    };

    public async Task LogAsync(string action, string entityType, Guid? entityId = null,
        string? description = null, object? oldValue = null, object? newValue = null,
        Guid? userId = null, CancellationToken ct = default)
    {
        try
        {
            var ctx = httpContext.HttpContext;
            var resolvedUserId = userId ?? GetUserIdFromContext(ctx);

            var log = new AuditLog
            {
                UserId = resolvedUserId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Description = description,
                OldValue = oldValue is not null ? JsonSerializer.Serialize(oldValue, JsonOpts) : null,
                NewValue = newValue is not null ? JsonSerializer.Serialize(newValue, JsonOpts) : null,
                IpAddress = ctx?.Connection.RemoteIpAddress?.ToString(),
                UserAgent = ctx?.Request.Headers.UserAgent.ToString(),
            };

            db.AuditLogs.Add(log);
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            // Audit log xato bo'lsa ham asosiy operatsiyani buzmasligi kerak
            logger.LogError(ex, "Audit log yozishda xato: {Action}/{EntityType}", action, entityType);
        }
    }

    private static Guid? GetUserIdFromContext(HttpContext? ctx)
    {
        var claim = ctx?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}
