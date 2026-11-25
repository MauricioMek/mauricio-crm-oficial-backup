using M2K.Domain.Common;

namespace M2K.UnitTests.Domain;

public record TenantRenamedEvent(Guid TenantId, string OldName, string NewName);

public class SampleTenantEntity : BaseEntity
{
    public string Name { get; private set; }

    public SampleTenantEntity(string name) : base()
    {
        Name = name;
    }

    public void Rename(string newName)
    {
        var old = Name;
        Name = newName;
        Raise(new TenantRenamedEvent(Id, old, newName));
    }
}

public class DomainEventsTests
{
    [Fact]
    public void BaseEntity_WhenEventRaised_ContainsDomainEvent()
    {
        var entity = new SampleTenantEntity("Original Name");
        Assert.Empty(entity.DomainEvents);

        entity.Rename("Updated Name");

        Assert.Single(entity.DomainEvents);
        var evt = Assert.IsType<TenantRenamedEvent>(entity.DomainEvents.First());
        Assert.Equal(entity.Id, evt.TenantId);
        Assert.Equal("Original Name", evt.OldName);
        Assert.Equal("Updated Name", evt.NewName);
    }

    [Fact]
    public void DrainDomainEvents_ReturnsEventsAndClearsInternalCollection()
    {
        var entity = new SampleTenantEntity("Company A");
        entity.Rename("Company B");

        var drained = entity.DrainDomainEvents();

        Assert.Single(drained);
        Assert.Empty(entity.DomainEvents);

        // Subsequent drain is empty
        var secondDrain = entity.DrainDomainEvents();
        Assert.Empty(secondDrain);
    }
}
