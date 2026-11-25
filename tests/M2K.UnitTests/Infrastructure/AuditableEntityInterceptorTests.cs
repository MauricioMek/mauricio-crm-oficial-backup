using Foundation.Core.Abstractions;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using M2K.Infrastructure.Persistence;
using M2K.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;

namespace M2K.UnitTests.Infrastructure;

public class TestClock(DateTime fixedTime) : IClock
{
    public DateTime UtcNow { get; set; } = fixedTime;
}

public class TestCurrentUser(string userId) : ICurrentUser
{
    public string? UserId => userId;
    public string? UserName => "testuser";
    public bool IsAuthenticated => true;
}

public class TestTenantContext(Guid tenantId) : ITenantContext
{
    public Guid? TenantId { get; private set; } = tenantId;
    public bool HasTenant => TenantId.HasValue;
    public Foundation.Access.Tenancy.TenantAccessRole? Role => Foundation.Access.Tenancy.TenantAccessRole.Admin;
    public Foundation.Access.Authorization.PermissionSet Permissions => new(["*"], []);
    public bool IsPlatformAdmin => false;
    public M2K.Domain.Enums.PlanTier Plan => M2K.Domain.Enums.PlanTier.Basic;
    public M2K.Domain.Enums.PlanModule EnabledModules => M2K.Domain.Enums.PlanModule.All;

    public bool HasModuleAccess(M2K.Domain.Enums.PlanModule module) => true;

    public void SetTenant(Guid id, Foundation.Access.Tenancy.TenantAccessRole role, Foundation.Access.Authorization.PermissionSet permissions, bool isPlatformAdmin = false, M2K.Domain.Enums.PlanTier plan = M2K.Domain.Enums.PlanTier.Basic, M2K.Domain.Enums.PlanModule enabledModules = M2K.Domain.Enums.PlanModule.All)
    {
        TenantId = id;
    }

    public void Clear()
    {
        TenantId = null;
    }
}

public class AuditableEntityInterceptorTests
{
    [Fact]
    public async Task Interceptor_StampsCreatedAtAndCreatedBy_OnAddedEntity()
    {
        var fixedTime = new DateTime(2026, 9, 16, 12, 0, 0, DateTimeKind.Utc);
        var clock = new TestClock(fixedTime);
        var user = new TestCurrentUser("user-123");
        var interceptor = new AuditableEntityInterceptor(user, clock);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;

        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext(tenantId);

        await using var db = new ApplicationDbContext(options, tenantContext);

        var tenant = new Tenant
        {
            Name = "Acme Corp",
            Slug = "acme-corp"
        };

        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        Assert.Equal(fixedTime, tenant.CreatedAtUtc);
        Assert.Equal("user-123", tenant.CreatedBy);
        Assert.Null(tenant.UpdatedAtUtc);
        Assert.Null(tenant.UpdatedBy);
    }
}
