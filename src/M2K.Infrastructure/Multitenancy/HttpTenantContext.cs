using Foundation.Access.Authorization;
using Foundation.Access.Tenancy;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;

namespace M2K.Infrastructure.Multitenancy;

/// <summary>
/// Scoped tenant context for the current HTTP request.
/// Mutated strictly by TenantResolutionMiddleware after verifying memberships against the database.
/// </summary>
public sealed class HttpTenantContext : ITenantContext
{
    private static readonly PermissionSet EmptyPermissions = new([], []);

    public Guid? TenantId { get; private set; }
    public bool HasTenant => TenantId.HasValue;
    public TenantAccessRole? Role { get; private set; }
    public PermissionSet Permissions { get; private set; } = EmptyPermissions;
    public bool IsPlatformAdmin { get; private set; }
    public PlanTier Plan { get; private set; } = PlanTier.Basic;
    public PlanModule EnabledModules { get; private set; } = PlanModule.None;

    public bool HasModuleAccess(PlanModule module) =>
        IsPlatformAdmin || EnabledModules.HasFlag(module);

    public void SetTenant(Guid tenantId, TenantAccessRole role, PermissionSet permissions, bool isPlatformAdmin = false, PlanTier plan = PlanTier.Basic, PlanModule enabledModules = PlanModule.None)
    {
        TenantId = tenantId;
        Role = role;
        Permissions = permissions;
        IsPlatformAdmin = isPlatformAdmin;
        Plan = plan;
        EnabledModules = isPlatformAdmin ? PlanModule.All : enabledModules;
    }

    public void Clear()
    {
        TenantId = null;
        Role = null;
        Permissions = EmptyPermissions;
        IsPlatformAdmin = false;
        Plan = PlanTier.Basic;
        EnabledModules = PlanModule.None;
    }
}
