using Foundation.Access.Authorization;
using Foundation.Access.Tenancy;
using M2K.Domain.Enums;

namespace M2K.Application.Common.Interfaces;

/// <summary>
/// Scoped context holding the active tenant and the resolved permissions of the authenticated user.
/// Populated securely by the backend through membership verification.
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
    bool HasTenant { get; }
    TenantAccessRole? Role { get; }
    PermissionSet Permissions { get; }
    bool IsPlatformAdmin { get; }
    PlanTier Plan { get; }
    PlanModule EnabledModules { get; }

    bool HasModuleAccess(PlanModule module);
    void SetTenant(Guid tenantId, TenantAccessRole role, PermissionSet permissions, bool isPlatformAdmin = false, PlanTier plan = PlanTier.Basic, PlanModule enabledModules = PlanModule.None);
    void Clear();
}
