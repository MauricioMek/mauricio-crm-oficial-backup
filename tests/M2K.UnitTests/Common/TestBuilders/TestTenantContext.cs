using Foundation.Access.Authorization;
using Foundation.Access.Tenancy;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;

namespace M2K.UnitTests.Common.TestBuilders;

public class TestTenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public bool HasTenant => TenantId.HasValue;
    public TenantAccessRole? Role { get; private set; }
    public PermissionSet Permissions { get; private set; } = new PermissionSet([], []);
    public bool IsPlatformAdmin { get; private set; }
    public PlanTier Plan { get; private set; } = PlanTier.Basic;
    public PlanModule EnabledModules { get; private set; } = PlanModule.All;

    public bool HasModuleAccess(PlanModule module) =>
        IsPlatformAdmin || EnabledModules.HasFlag(module);

    public void SetTenant(Guid tenantId, TenantAccessRole role, PermissionSet permissions, bool isPlatformAdmin = false, PlanTier plan = PlanTier.Basic, PlanModule enabledModules = PlanModule.All)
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
        Permissions = new PermissionSet([], []);
        IsPlatformAdmin = false;
        Plan = PlanTier.Basic;
        EnabledModules = PlanModule.None;
    }

    public TestTenantContext AsOwner(Guid tenantId)
    {
        SetTenant(tenantId, TenantAccessRole.Owner, new PermissionSet(["*"], []));
        return this;
    }

    public TestTenantContext AsAdmin(Guid tenantId)
    {
        SetTenant(tenantId, TenantAccessRole.Admin, new PermissionSet(["crm.*", "automation.*"], []));
        return this;
    }

    public TestTenantContext AsMember(Guid tenantId)
    {
        SetTenant(tenantId, TenantAccessRole.Member, new PermissionSet(["crm.leads.read", "crm.contacts.read"], []));
        return this;
    }

    public TestTenantContext AsAnonymous()
    {
        Clear();
        return this;
    }
}
