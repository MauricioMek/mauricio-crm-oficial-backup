using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Catalog.PersonalLinks;
using M2K.Application.Features.Catalog.Public.SubmitCatalogOrder;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace M2K.UnitTests.Features.Catalog;

public class PersonalLinkPhoneLockTests
{
    private sealed class DummyAudit : IAuditService
    {
        public Task RecordAsync(string action, string resourceType, string? resourceId = null, IReadOnlyDictionary<string, object?>? data = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private static async Task<(M2K.Infrastructure.Persistence.ApplicationDbContext Db, Guid TenantId, Product Product)> SeedAsync(string? dbName = null)
    {
        var db = TestDbContextFactory.Create(dbName: dbName);
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica Vida", Slug = "clinica-vida-saude", IsActive = true });
        var product = new Product("Kit Consulta", "KIT-CONSULTA", "Produtos", ProductType.Product, 250m, "BRL") { TenantId = tenantId };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return (db, tenantId, product);
    }

    private static SubmitCatalogOrderCommand Order(Guid tenantId, Guid productId, string phone, string? code = null, string? extra = null) => new(
        tenantId, "Ana Lima", phone, null, null, [new CatalogOrderLine(productId, 1)],
        PersonalCode: code, DeliveryContactPhone: extra);

    [Fact]
    public void NewCodesAreShortOpaqueBase62AndDifferent()
    {
        var codes = Enumerable.Range(0, 200).Select(_ => PersonalDeliveryCodes.Create()).ToList();

        Assert.All(codes, c => { Assert.Equal(10, c.Length); Assert.True(c.All(char.IsAsciiLetterOrDigit)); });
        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.Contains(codes, c => c.Any(char.IsAsciiLetterLower)); // Base62, not the old uppercase-only alphabet
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("abc.html")]
    [InlineData("%2e%2e%2f")]
    [InlineData("a b c d e f")]
    [InlineData("abc")]
    [InlineData("x'; drop table--")]
    public void MalformedCodesNeverReachTheDatabase(string code)
    {
        Assert.False(PersonalDeliveryCodes.IsWellFormed(code));
    }

    [Fact]
    public async Task ShortRouteResolvesOnlyForItsOwnCompanyAndTraversalLooksLikeAMissingLink()
    {
        var (db, tenantId, _) = await SeedAsync();
        using var _ = db;
        var issued = await new IssuePersonalDeliveryLinkCommandHandler(db)
            .Handle(new IssuePersonalDeliveryLinkCommand(tenantId, "11999998888", "Ana"), CancellationToken.None);
        var code = issued.Value!.Code;
        var resolver = new ResolvePersonalDeliveryLinkQueryHandler(db);

        Assert.Equal("/c/clinica-vida-saude/" + code, issued.Value.ShortPath);
        Assert.True((await resolver.Handle(new ResolvePersonalDeliveryLinkQuery(code, "clinica-vida-saude"), CancellationToken.None)).IsSuccess);
        Assert.True((await resolver.Handle(new ResolvePersonalDeliveryLinkQuery(code), CancellationToken.None)).IsSuccess);
        Assert.True((await resolver.Handle(new ResolvePersonalDeliveryLinkQuery(code, "outra-empresa"), CancellationToken.None)).IsFailure);
        Assert.True((await resolver.Handle(new ResolvePersonalDeliveryLinkQuery("../../etc/passwd", "clinica-vida-saude"), CancellationToken.None)).IsFailure);
        // Base62 is case sensitive: a different casing is a different (missing) code.
        Assert.True((await resolver.Handle(new ResolvePersonalDeliveryLinkQuery(code.ToLowerInvariant() == code ? code.ToUpperInvariant() : code.ToLowerInvariant()), CancellationToken.None)).IsFailure);
    }

    [Fact]
    public async Task OrderFromAPersonalLinkIsSavedUnderTheVerifiedPhoneNotTheTypedOne()
    {
        var (db, tenantId, product) = await SeedAsync();
        using var _ = db;
        var issued = await new IssuePersonalDeliveryLinkCommandHandler(db)
            .Handle(new IssuePersonalDeliveryLinkCommand(tenantId, "11999998888", "Ana"), CancellationToken.None);

        var result = await new SubmitCatalogOrderCommandHandler(db, new DummyAudit())
            .Handle(Order(tenantId, product.Id, "(21) 98888-7777", issued.Value!.Code), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var order = await db.CustomerOrders.IgnoreQueryFilters().SingleAsync(o => o.Id == result.Value!.OrderId);
        var lead = await db.Leads.IgnoreQueryFilters().SingleAsync(l => l.Id == result.Value!.LeadId);
        Assert.Equal("11999998888", order.CustomerPhone);
        Assert.Equal("11999998888", lead.Phone);
    }

    [Fact]
    public async Task ExtraDeliveryPhoneGoesToTheTicketAndNeverReplacesTheIdentity()
    {
        var (db, tenantId, product) = await SeedAsync();
        using var _ = db;
        var issued = await new IssuePersonalDeliveryLinkCommandHandler(db)
            .Handle(new IssuePersonalDeliveryLinkCommand(tenantId, "11999998888", "Ana"), CancellationToken.None);

        var result = await new SubmitCatalogOrderCommandHandler(db, new DummyAudit())
            .Handle(Order(tenantId, product.Id, "11999998888", issued.Value!.Code, "(11) 97777-6666"), CancellationToken.None);

        var order = await db.CustomerOrders.IgnoreQueryFilters().SingleAsync(o => o.Id == result.Value!.OrderId);
        Assert.Equal("11999998888", order.CustomerPhone);
        Assert.Contains("Contato na entrega (recado/portaria): (11) 97777-6666", order.FulfillmentText);
    }

    [Fact]
    public async Task UnknownExpiredOrOtherCompanyCodeRefusesTheOrder()
    {
        var (db, tenantId, product) = await SeedAsync();
        using var _ = db;
        var other = Guid.NewGuid();
        db.Tenants.Add(new Tenant(other) { Name = "Outra", Slug = "outra", IsActive = true });
        db.CustomerPersonalLinks.Add(new CustomerPersonalLink(other, "1199998888", "11999998888", "OtherCode1", "Bia", DateTime.UtcNow.AddDays(1)));
        db.CustomerPersonalLinks.Add(new CustomerPersonalLink(tenantId, "2199998888", "21999998888", "ExpiredC01", "Cris", DateTime.UtcNow.AddMinutes(-1)));
        await db.SaveChangesAsync();
        var handler = new SubmitCatalogOrderCommandHandler(db, new DummyAudit());

        foreach (var code in new[] { "OtherCode1", "ExpiredC01", "NoSuchCode9" })
        {
            var result = await handler.Handle(Order(tenantId, product.Id, "11999998888", code), CancellationToken.None);
            Assert.True(result.IsFailure);
        }
        Assert.Empty(db.CustomerOrders.IgnoreQueryFilters());
    }

    [Fact]
    public async Task OrderWithoutAPersonalLinkKeepsTheTypedPhone()
    {
        var (db, tenantId, product) = await SeedAsync();
        using var _ = db;

        var result = await new SubmitCatalogOrderCommandHandler(db, new DummyAudit())
            .Handle(Order(tenantId, product.Id, "(21) 98888-7777"), CancellationToken.None);

        var order = await db.CustomerOrders.IgnoreQueryFilters().SingleAsync(o => o.Id == result.Value!.OrderId);
        Assert.Equal("(21) 98888-7777", order.CustomerPhone);
    }
}
