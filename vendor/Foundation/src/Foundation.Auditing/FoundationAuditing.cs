namespace Foundation.Auditing.Models
{
    public sealed record AuditEvent(
        Guid Id,
        string Action,
        string ResourceType,
        string? ResourceId = null,
        string? ActorId = null,
        string? TenantId = null,
        DateTimeOffset OccurredAt = default,
        IReadOnlyDictionary<string, object?>? Data = null,
        string? CorrelationId = null,
        string? IpAddress = null);

    public sealed record AuditQuery(
        string? TenantId = null,
        string? ActorId = null,
        string? Action = null,
        DateTimeOffset? From = null,
        DateTimeOffset? To = null,
        int Limit = 100);
}

namespace Foundation.Auditing.Abstractions
{
    using Foundation.Auditing.Models;

    public interface IAuditStore
    {
        Task AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AuditEvent>> QueryAsync(AuditQuery query, CancellationToken cancellationToken = default);
    }
}
