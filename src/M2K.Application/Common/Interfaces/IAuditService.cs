namespace M2K.Application.Common.Interfaces;

/// <summary>
/// Domain-friendly facade over Foundation.Auditing.IAuditStore, automatically
/// stamping correlation ID, current actor, current tenant, timestamp and sanitizing payload data.
/// </summary>
public interface IAuditService
{
    Task RecordAsync(
        string action,
        string resourceType,
        string? resourceId = null,
        IReadOnlyDictionary<string, object?>? data = null,
        CancellationToken cancellationToken = default);
}
