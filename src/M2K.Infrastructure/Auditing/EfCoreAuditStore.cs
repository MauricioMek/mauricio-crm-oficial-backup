using System.Text.Json;
using Foundation.Auditing.Abstractions;
using Foundation.Auditing.Models;
using M2K.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace M2K.Infrastructure.Auditing;

/// <summary>
/// EF Core persistence adapter for Foundation.Auditing.IAuditStore.
/// </summary>
public sealed class EfCoreAuditStore(
    ApplicationDbContext dbContext,
    ILogger<EfCoreAuditStore> logger) : IAuditStore
{
    public async Task AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            var record = new AuditEventRecord
            {
                Id = auditEvent.Id == Guid.Empty ? Guid.NewGuid() : auditEvent.Id,
                Action = auditEvent.Action,
                ResourceType = auditEvent.ResourceType,
                ResourceId = auditEvent.ResourceId,
                ActorId = auditEvent.ActorId,
                TenantId = auditEvent.TenantId,
                OccurredAt = auditEvent.OccurredAt,
                DataJson = JsonSerializer.Serialize(auditEvent.Data ?? new Dictionary<string, object?>()),
                CorrelationId = auditEvent.CorrelationId,
                IpAddress = auditEvent.IpAddress
            };

            dbContext.AuditEvents.Add(record);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to persist AuditEvent {Action} on {ResourceType}:{ResourceId}",
                auditEvent.Action, auditEvent.ResourceType, auditEvent.ResourceId);
            // In case of non-fatal audit store errors or to prevent rolling back primary logic,
            // depending on compliance policy we rethrow. Re-throw ensures caller knows audit persistence failed.
            throw;
        }
    }

    public async Task<IReadOnlyList<AuditEvent>> QueryAsync(AuditQuery query, CancellationToken cancellationToken = default)
    {
        var q = dbContext.AuditEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.TenantId))
        {
            q = q.Where(e => e.TenantId == query.TenantId);
        }

        if (!string.IsNullOrWhiteSpace(query.ActorId))
        {
            q = q.Where(e => e.ActorId == query.ActorId);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            q = q.Where(e => e.Action == query.Action);
        }

        if (query.From.HasValue)
        {
            q = q.Where(e => e.OccurredAt >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            q = q.Where(e => e.OccurredAt <= query.To.Value);
        }

        var limit = query.Limit > 0 ? query.Limit : 100;
        var records = await q
            .OrderByDescending(e => e.OccurredAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return records.Select(r =>
        {
            IReadOnlyDictionary<string, object?> data;
            try
            {
                data = JsonSerializer.Deserialize<Dictionary<string, object?>>(r.DataJson)
                       ?? new Dictionary<string, object?>();
            }
            catch
            {
                data = new Dictionary<string, object?>();
            }

            return new AuditEvent(
                r.Id,
                r.Action,
                r.ResourceType,
                r.ResourceId,
                r.ActorId,
                r.TenantId,
                r.OccurredAt,
                data,
                r.CorrelationId,
                r.IpAddress);
        }).ToList();
    }
}
