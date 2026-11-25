using Foundation.Access.Tenancy;
using M2K.Domain.Security;

namespace M2K.UnitTests.Security;

public class CrmPermissionsTests
{
    [Fact]
    public void GetAllPermissions_ContainsAllStandardCrmPermissions()
    {
        var permissions = CrmPermissions.GetAllPermissions();

        Assert.Contains(CrmPermissions.Leads.Read, permissions);
        Assert.Contains(CrmPermissions.Leads.Create, permissions);
        Assert.Contains(CrmPermissions.Leads.Update, permissions);
        Assert.Contains(CrmPermissions.Leads.Delete, permissions);
        Assert.Contains(CrmPermissions.Contacts.Read, permissions);
        Assert.Contains(CrmPermissions.Pipeline.Read, permissions);
        Assert.Contains(CrmPermissions.Pipeline.Manage, permissions);
        Assert.Contains(CrmPermissions.Opportunities.Read, permissions);
        Assert.Contains(CrmPermissions.Opportunities.Create, permissions);
    }

    [Fact]
    public void Owner_HasFullAccess_ToAllCrmPermissions()
    {
        var permSet = RolePermissionMapper.GetEffectivePermissions(TenantAccessRole.Owner);

        foreach (var perm in CrmPermissions.GetAllPermissions())
        {
            Assert.True(permSet.Allows(perm), $"Owner should have access to {perm}");
        }
    }

    [Fact]
    public void Admin_HasWildcardAccess_ToAllCrmPermissions()
    {
        var permSet = RolePermissionMapper.GetEffectivePermissions(TenantAccessRole.Admin);

        foreach (var perm in CrmPermissions.GetAllPermissions())
        {
            Assert.True(permSet.Allows(perm), $"Admin should have access to {perm}");
        }
    }

    [Fact]
    public void Member_HasOperationalAccess_ButNotDestructiveOrManage()
    {
        var permSet = RolePermissionMapper.GetEffectivePermissions(TenantAccessRole.Member);

        Assert.True(permSet.Allows(CrmPermissions.Leads.Read));
        Assert.True(permSet.Allows(CrmPermissions.Leads.Create));
        Assert.True(permSet.Allows(CrmPermissions.Contacts.Read));
        Assert.True(permSet.Allows(CrmPermissions.Pipeline.Read));

        Assert.False(permSet.Allows(CrmPermissions.Leads.Delete));
        Assert.False(permSet.Allows(CrmPermissions.Pipeline.Manage));
        Assert.False(permSet.Allows(CrmPermissions.Opportunities.Delete));
    }

    [Fact]
    public void CustomDenial_OverridesWildcardForAdmin()
    {
        var permSet = RolePermissionMapper.GetEffectivePermissions(
            TenantAccessRole.Admin,
            customDenials: [CrmPermissions.Leads.Delete]);

        Assert.True(permSet.Allows(CrmPermissions.Leads.Read));
        Assert.True(permSet.Allows(CrmPermissions.Leads.Create));
        Assert.False(permSet.Allows(CrmPermissions.Leads.Delete));
    }
}
