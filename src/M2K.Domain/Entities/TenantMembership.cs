using Foundation.Access.Tenancy;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

/// <summary>
/// Links an Account to a specific Tenant, establishing their role and permissions within that company.
/// Implements ITenantEntity to participate in tenant isolation.
/// </summary>
public class TenantMembership : AuditableEntity, ITenantEntity
{
    public TenantMembership(Guid id) : base(id) { }
    public TenantMembership() : base() { }

    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;

    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public TenantAccessRole Role { get; set; } = TenantAccessRole.Member;
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Explicit granular grants for this membership (e.g. ["crm.leads.read", "automation.*"]).
    /// Combined with the role defaults.
    /// </summary>
    public List<string> CustomGrants { get; set; } = [];

    /// <summary>
    /// Explicit denials that override any grants (e.g. ["tenant.billing.*"]).
    /// </summary>
    public List<string> CustomDenials { get; set; } = [];
}
