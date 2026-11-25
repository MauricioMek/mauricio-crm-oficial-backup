namespace M2K.Infrastructure.Auditing;

/// <summary>
/// Persistence model for storing Foundation.Auditing.AuditEvent in the database.
/// </summary>
public sealed class AuditEventRecord
{
    public Guid Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string? ResourceId { get; set; }
    public string? ActorId { get; set; }
    public string? TenantId { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string DataJson { get; set; } = "{}";
    public string? CorrelationId { get; set; }
    public string? IpAddress { get; set; }
}
