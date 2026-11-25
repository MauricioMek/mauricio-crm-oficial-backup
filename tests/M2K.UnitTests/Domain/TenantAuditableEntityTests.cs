using M2K.Domain.Common;

namespace M2K.UnitTests.Domain;

public class TenantAuditableEntityTests
{
    private class DummyTenantEntity : TenantAuditableEntity
    {
        public string Title { get; set; } = string.Empty;
    }

    [Fact]
    public void TenantAuditableEntity_ImplementsBothITenantEntityAndIAuditableEntity()
    {
        var entity = new DummyTenantEntity
        {
            TenantId = Guid.NewGuid(),
            Title = "Test Entity"
        };

        Assert.IsAssignableFrom<ITenantEntity>(entity);
        Assert.IsAssignableFrom<IAuditableEntity>(entity);
        Assert.IsAssignableFrom<BaseEntity>(entity);
        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.NotEqual(Guid.Empty, entity.TenantId);
    }
}
