using M2K.Application.Features.Catalog.PersonalLinks;
using M2K.Domain.Entities;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;

namespace M2K.UnitTests.Features.Catalog;

public class PersonalDeliveryLinkTests
{
    [Fact]
    public async Task SamePhoneInOneTenantReusesTheCodeAndAnotherTenantGetsAnother()
    {
        using var db = TestDbContextFactory.Create();
        var clinic = Guid.NewGuid();
        var other = Guid.NewGuid();
        db.Tenants.Add(new Tenant(clinic) { Name = "Clínica", Slug = "clinica" });
        db.Tenants.Add(new Tenant(other) { Name = "Outra", Slug = "outra" });
        await db.SaveChangesAsync();

        var handler = new IssuePersonalDeliveryLinkCommandHandler(db);
        var first = await handler.Handle(new IssuePersonalDeliveryLinkCommand(clinic, "5511999998888", "Ana"), CancellationToken.None);
        var again = await handler.Handle(new IssuePersonalDeliveryLinkCommand(clinic, "11999998888", "Ana Souza"), CancellationToken.None);
        var elsewhere = await handler.Handle(new IssuePersonalDeliveryLinkCommand(other, "11999998888", "Ana"), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal(first.Value!.Code, again.Value!.Code);
        Assert.NotEqual(first.Value.Code, elsewhere.Value!.Code);
        Assert.Equal("/c/clinica/" + first.Value.Code, first.Value.CatalogUrl);
        Assert.Equal(first.Value.CatalogUrl, first.Value.ShortPath);
        Assert.DoesNotContain(".html", first.Value.CatalogUrl);
        Assert.DoesNotContain("?", first.Value.CatalogUrl);
        Assert.Equal(1, db.CustomerPersonalLinks.IgnoreQueryFilters().Count(x => x.TenantId == clinic));
    }

    [Fact]
    public async Task ResolveReturnsMaskedPhoneAndLastAddressWithoutTheFullNumber()
    {
        using var db = TestDbContextFactory.Create();
        var clinic = Guid.NewGuid();
        db.Tenants.Add(new Tenant(clinic) { Name = "Clínica", Slug = "clinica" });
        var link = new CustomerPersonalLink(clinic, "1199998888", "11999998888", "AB23CD45", "Ana", DateTime.UtcNow.AddDays(1));
        link.RememberAddress("01310100", "Av. Paulista", "1000", "Bela Vista", "São Paulo", "ap 2");
        db.CustomerPersonalLinks.Add(link);
        await db.SaveChangesAsync();

        var resolved = await new ResolvePersonalDeliveryLinkQueryHandler(db)
            .Handle(new ResolvePersonalDeliveryLinkQuery("ab23cd45"), CancellationToken.None);

        Assert.True(resolved.IsSuccess);
        Assert.Equal("Ana", resolved.Value!.DisplayName);
        Assert.Equal("*******8888", resolved.Value.PhoneMasked);
        Assert.Equal("11999998888", resolved.Value.Phone);
        Assert.DoesNotContain("11999998888", resolved.Value.PhoneMasked);
        Assert.Equal("01310100", resolved.Value.LastAddress.ZipCode);
        Assert.Equal("Av. Paulista", resolved.Value.LastAddress.Street);
    }

    [Fact]
    public async Task UnknownOrExpiredCodeLooksTheSame()
    {
        using var db = TestDbContextFactory.Create();
        var clinic = Guid.NewGuid();
        db.Tenants.Add(new Tenant(clinic) { Name = "Clínica", Slug = "clinica" });
        db.CustomerPersonalLinks.Add(new CustomerPersonalLink(clinic, "1199998888", "11999998888", "EXPIRED1", "Ana", DateTime.UtcNow.AddMinutes(-1)));
        await db.SaveChangesAsync();

        var handler = new ResolvePersonalDeliveryLinkQueryHandler(db);
        var expired = await handler.Handle(new ResolvePersonalDeliveryLinkQuery("EXPIRED1"), CancellationToken.None);
        var missing = await handler.Handle(new ResolvePersonalDeliveryLinkQuery("MISSING1"), CancellationToken.None);

        Assert.True(expired.IsFailure);
        Assert.True(missing.IsFailure);
        Assert.Equal(expired.Error!.Code, missing.Error!.Code);
    }
}
