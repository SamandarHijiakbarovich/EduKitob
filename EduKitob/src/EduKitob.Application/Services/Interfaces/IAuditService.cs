namespace EduKitob.Application.Services.Interfaces;

public interface IAuditService
{
    Task LogAsync(string action, string entityType, Guid? entityId = null,
        string? description = null, object? oldValue = null, object? newValue = null,
        Guid? userId = null, CancellationToken ct = default);
}
