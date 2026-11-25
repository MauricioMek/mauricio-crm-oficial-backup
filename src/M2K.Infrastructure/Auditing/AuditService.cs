using Foundation.Auditing.Abstractions;
using Foundation.Auditing.Models;
using Foundation.Core.Abstractions;
using M2K.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace M2K.Infrastructure.Auditing;

/// <summary>
/// Domain-friendly service for recording audit events through Foundation.Auditing.IAuditStore.
/// Automatically injects actor ID, tenant ID, correlation ID, timestamp, and client IP,
/// while sanitizing sensitive payload keys (passwords, tokens, keys).
/// </summary>
public sealed class AuditService(
    IAuditStore auditStore,
    ICurrentUser currentUser,
    ITenantContext tenantContext,
    ICorrelationIdContext correlationContext,
    IClock clock,
    IHttpContextAccessor httpContextAccessor) : IAuditService
{
    private static readonly HashSet<string> SensitiveKeyWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "secret", "token", "apikey", "api_key", "authorization", "credential", "creditcard"
    };

    public Task RecordAsync(
        string action,
        string resourceType,
        string? resourceId = null,
        IReadOnlyDictionary<string, object?>? data = null,
        CancellationToken cancellationToken = default)
    {
        var sanitizedData = SanitizeData(data);
        var httpContext = httpContextAccessor.HttpContext;
        var ipAddress = httpContext?.Connection.RemoteIpAddress?.ToString();

        var auditEvent = new AuditEvent(
            Id: Guid.NewGuid(),
            Action: action,
            ResourceType: resourceType,
            ResourceId: resourceId,
            ActorId: currentUser.UserId,
            TenantId: tenantContext.TenantId?.ToString(),
            OccurredAt: clock.UtcNow,
            Data: sanitizedData,
            CorrelationId: correlationContext.CorrelationId,
            IpAddress: ipAddress);

        return auditStore.AppendAsync(auditEvent, cancellationToken);
    }

    private static IReadOnlyDictionary<string, object?> SanitizeData(IReadOnlyDictionary<string, object?>? input)
    {
        if (input is null || input.Count == 0)
        {
            return new Dictionary<string, object?>();
        }

        var sanitized = new Dictionary<string, object?>(input.Count);
        foreach (var (key, value) in input)
        {
            if (IsSensitive(key))
            {
                sanitized[key] = "[REDACTED]";
            }
            else
            {
                sanitized[key] = value;
            }
        }

        return sanitized;
    }

    private static bool IsSensitive(string key)
    {
        foreach (var keyword in SensitiveKeyWords)
        {
            if (key.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
