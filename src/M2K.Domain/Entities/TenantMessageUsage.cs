using M2K.Domain.Common;

namespace M2K.Domain.Entities;

/// <summary>Counter of the Meta WhatsApp messages a tenant sent in one calendar month (yyyy-MM, Brasília time).</summary>
public class TenantMessageUsage : TenantAuditableEntity
{
    public string Period { get; private set; } = string.Empty;
    public int MessageCount { get; private set; }

    private TenantMessageUsage() { }

    public TenantMessageUsage(Guid tenantId, string period) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        Period = period;
    }

    public void Add(int count = 1) => MessageCount += Math.Max(0, count);
}
