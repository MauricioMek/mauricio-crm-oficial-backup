using M2K.Domain.Entities;

namespace M2K.UnitTests.Domain;

public class TenantTests
{
    [Fact]
    public void NewTenant_HasGeneratedIdAndIsActiveByDefault()
    {
        var tenant = new Tenant { Name = "Acme", Slug = "acme" };

        Assert.NotEqual(Guid.Empty, tenant.Id);
        Assert.True(tenant.IsActive);
    }

    [Fact]
    public void NewTenant_HasNoAuditStampsUntilPersisted()
    {
        var tenant = new Tenant { Name = "Acme", Slug = "acme" };

        Assert.Equal(default, tenant.CreatedAtUtc);
        Assert.Null(tenant.CreatedBy);
        Assert.Null(tenant.UpdatedAtUtc);
    }
}
