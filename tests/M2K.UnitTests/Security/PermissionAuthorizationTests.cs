using System.Security.Claims;
using Foundation.Access.Tenancy;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using M2K.Infrastructure.Multitenancy;
using Microsoft.AspNetCore.Authorization;

namespace M2K.UnitTests.Security;

public class PermissionAuthorizationTests
{
    [Fact]
    public void OwnerRole_HasWildcardAccessToAllOperations()
    {
        var permissions = RolePermissionMapper.GetEffectivePermissions(TenantAccessRole.Owner);

        Assert.True(permissions.Allows("crm.leads.read"));
        Assert.True(permissions.Allows("crm.leads.delete"));
        Assert.True(permissions.Allows("tenant.settings.update"));
        Assert.True(permissions.Allows("any.arbitrary.permission"));
    }

    [Fact]
    public void AdminRole_HasWildcardsForCrmAndAutomation_ButNotBilling()
    {
        var permissions = RolePermissionMapper.GetEffectivePermissions(TenantAccessRole.Admin);

        // Allowed
        Assert.True(permissions.Allows("crm.leads.read"));
        Assert.True(permissions.Allows("crm.leads.create"));
        Assert.True(permissions.Allows("crm.pipeline.custom_stage"));
        Assert.True(permissions.Allows("automation.manage"));
        Assert.True(permissions.Allows("tenant.settings.read"));

        // Not allowed
        Assert.False(permissions.Allows("tenant.billing.invoices"));
        Assert.False(permissions.Allows("tenant.subscription.change"));
    }

    [Fact]
    public void MemberRole_HasStandardOperationalPermissions_AndDenialsOverrideGrants()
    {
        var customGrants = new List<string> { "automation.execute" };
        var customDenials = new List<string> { "crm.leads.update" };

        var permissions = RolePermissionMapper.GetEffectivePermissions(
            TenantAccessRole.Member,
            customGrants,
            customDenials);

        // Default Member allowed
        Assert.True(permissions.Allows("crm.leads.read"));
        Assert.True(permissions.Allows("crm.leads.create"));

        // Custom grant allowed
        Assert.True(permissions.Allows("automation.execute"));

        // Custom denial OVERRIDES role default
        Assert.False(permissions.Allows("crm.leads.update"));

        // Other module not allowed
        Assert.False(permissions.Allows("tenant.settings.update"));
    }

    [Fact]
    public async Task PermissionAuthorizationHandler_SucceedsWhenAllowed_AndFailsWhenDenied()
    {
        var tenantContext = new HttpTenantContext();
        var permissions = RolePermissionMapper.GetEffectivePermissions(TenantAccessRole.Member);
        tenantContext.SetTenant(Guid.NewGuid(), TenantAccessRole.Member, permissions);

        var handler = new PermissionAuthorizationHandler(tenantContext);

        // Test allowed requirement
        var allowedReq = new PermissionRequirement("crm.leads.read");
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", Guid.NewGuid().ToString())], "TestAuth"));
        var allowedContext = new AuthorizationHandlerContext([allowedReq], user, null);

        await handler.HandleAsync(allowedContext);
        Assert.True(allowedContext.HasSucceeded);

        // Test denied requirement
        var deniedReq = new PermissionRequirement("tenant.settings.delete");
        var deniedContext = new AuthorizationHandlerContext([deniedReq], user, null);

        await handler.HandleAsync(deniedContext);
        Assert.False(deniedContext.HasSucceeded);
    }
}
