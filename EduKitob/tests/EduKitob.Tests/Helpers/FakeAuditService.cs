using EduKitob.Application.Services.Interfaces;

namespace EduKitob.Tests.Helpers;

/// <summary>No-op audit service for unit tests.</summary>
public class FakeAuditService : IAuditService
{
    public Task LogAsync(string action, string entityType, Guid? entityId = null,
        string? description = null, object? oldValue = null, object? newValue = null,
        Guid? userId = null, CancellationToken ct = default) => Task.CompletedTask;
}
