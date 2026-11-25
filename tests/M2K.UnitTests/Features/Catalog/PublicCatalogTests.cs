using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Catalog.Public.GetPublicCatalog;
using M2K.Application.Features.Catalog.Public.SubmitCatalogOrder;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace M2K.UnitTests.Features.Catalog;

public class PublicCatalogTests
{
    private sealed class DummyAuditService : IAuditService
    {
        public Task RecordAsync(string action, string resourceType, string? resourceId = null, IReadOnlyDictionary<string, object?>? data = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    [Fact]
    public async Task Get_BySlugAndGuid_ReturnsActiveProducts()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId)
        {
            Name = "Clínica Vida",
            Slug = "clinica-vida-saude",
            IsActive = true,
            PrimaryColorHex = "#0ea5e9",
            WhatsappNumber = "5511991110001",
            ThemeMode = "light"
        });
        var active = new Product("Consulta", "CONSULTA", "Clínica", ProductType.Service, 180m, "BRL") { TenantId = tenantId };
        var inactive = new Product("Arquivado", "ARQ", "Clínica", ProductType.Service, 10m) { TenantId = tenantId };
        inactive.Deactivate();
        db.Products.AddRange(active, inactive);
        await db.SaveChangesAsync();

        var handler = new GetPublicCatalogQueryHandler(db);
        var bySlug = await handler.Handle(new GetPublicCatalogQuery("clinica-vida-saude"), CancellationToken.None);
        var byGuid = await handler.Handle(new GetPublicCatalogQuery(tenantId.ToString()), CancellationToken.None);

        Assert.True(bySlug.IsSuccess);
        Assert.Equal("#0ea5e9", bySlug.Value!.PrimaryColorHex);
        Assert.Equal("5511991110001", bySlug.Value.WhatsappNumber);
        Assert.Equal("light", bySlug.Value.ThemeMode);
        Assert.Single(bySlug.Value.Products);
        Assert.Equal(active.Id, bySlug.Value.Products[0].Id);
        Assert.Equal(bySlug.Value.TenantId, byGuid.Value!.TenantId);
    }

    [Fact]
    public async Task Get_UsesCatalogColorWhenSet_AndFallsBackToAppColor()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica Vida", Slug = "clinica-vida-saude", IsActive = true, PrimaryColorHex = "#10b981", CatalogPrimaryColorHex = "#3b82f6", CatalogThemeMode = "light", ThemeMode = "dark" });
        await db.SaveChangesAsync();
        var handler = new GetPublicCatalogQueryHandler(db);

        var withCatalogColor = await handler.Handle(new GetPublicCatalogQuery("clinica-vida-saude"), CancellationToken.None);
        Assert.Equal("#3b82f6", withCatalogColor.Value!.PrimaryColorHex);
        Assert.Equal("light", withCatalogColor.Value.ThemeMode);

        var tenant = db.Tenants.IgnoreQueryFilters().Single(t => t.Id == tenantId);
        tenant.CatalogPrimaryColorHex = null;
        tenant.CatalogThemeMode = null;
        await db.SaveChangesAsync();
        var fallback = await handler.Handle(new GetPublicCatalogQuery("clinica-vida-saude"), CancellationToken.None);
        Assert.Equal("#10b981", fallback.Value!.PrimaryColorHex);
        Assert.Equal("dark", fallback.Value.ThemeMode);
    }

    [Fact]
    public async Task Submit_CreatesLeadAndABeltOrderWithoutTouchingTheSalesPipeline()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica Vida", Slug = "clinica-vida-saude", IsActive = true });
        var product = new Product("Kit Consulta", "KIT-CONSULTA", "Produtos", ProductType.Product, 250m, "BRL") { TenantId = tenantId };
        var extra = new Product("Kit Retorno", "KIT-RETORNO", "Produtos", ProductType.Product, 80m, "BRL") { TenantId = tenantId };
        db.Products.AddRange(product, extra); // no pipeline at all: orders do not need one
        await db.SaveChangesAsync();

        var handler = new SubmitCatalogOrderCommandHandler(db, new DummyAuditService());
        var result = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId,
            "Ana Lima",
            "11999998888",
            "ana@email.com",
            "Manhã",
            [new CatalogOrderLine(product.Id, 2), new CatalogOrderLine(extra.Id, 1)]), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var lead = await db.Leads.IgnoreQueryFilters().SingleAsync(l => l.Id == result.Value!.LeadId);
        var order = await db.CustomerOrders.IgnoreQueryFilters().SingleAsync(o => o.Id == result.Value!.OrderId);
        Assert.Equal("catalogo_digital", lead.Source);
        Assert.Equal(tenantId, lead.TenantId);
        Assert.Equal(580m, order.Total);
        Assert.Equal("BRL", order.Currency);
        Assert.Equal(OrderStatus.Received, order.Status);
        Assert.Equal(lead.Id, order.LeadId);
        Assert.Equal(tenantId, order.TenantId);
        Assert.Equal(3, order.ItemCount);
        Assert.Contains("2x Kit Consulta", order.ItemsText);
        Assert.Contains("x2", lead.Notes);
        Assert.Equal(result.Value!.OrderId, result.Value.OpportunityId); // legacy alias
        Assert.Empty(await db.Opportunities.IgnoreQueryFilters().ToListAsync()); // the Kanban never receives it
    }

    [Fact]
    public async Task Get_ReturnsActiveCategoriesInDisplayOrder()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica Vida", Slug = "clinica-cats", IsActive = true });
        var later = new ProductCategory("Lanches", displayOrder: 2) { TenantId = tenantId };
        var first = new ProductCategory("Bebidas", "https://cdn.example/bebidas.jpg", 0) { TenantId = tenantId };
        var hidden = new ProductCategory("Arquivo", displayOrder: 1) { TenantId = tenantId };
        hidden.SetActive(false);
        db.ProductCategories.AddRange(later, first, hidden);
        await db.SaveChangesAsync();

        var result = await new GetPublicCatalogQueryHandler(db).Handle(new GetPublicCatalogQuery("clinica-cats"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(["Bebidas", "Lanches"], result.Value!.Categories!.Select(c => c.Name).ToArray());
        Assert.Equal("https://cdn.example/bebidas.jpg", result.Value.Categories![0].ImageUrl);
    }

    [Fact]
    public async Task Submit_MoneyChangeIsStoredAndRejectsAShortAmount()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica Vida", Slug = "clinica-pay", IsActive = true });
        var product = new Product("Kit Consulta", "KIT-CONSULTA", "Produtos", ProductType.Product, 40m, "BRL") { TenantId = tenantId };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new SubmitCatalogOrderCommandHandler(db, new DummyAuditService());
        var shortChange = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId, "Ana Lima", "11999998888", Items: [new CatalogOrderLine(product.Id, 1)],
            PaymentMethod: "money", ChangeFor: 10m), CancellationToken.None);
        Assert.True(shortChange.IsFailure);

        var paid = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId, "Ana Lima", "11999998888", Items: [new CatalogOrderLine(product.Id, 1)],
            PaymentMethod: "money", ChangeFor: 50m), CancellationToken.None);
        Assert.True(paid.IsSuccess);
        Assert.Equal("money", paid.Value!.PaymentMethod);
        Assert.Equal(50m, paid.Value.ChangeFor);
        var lead = await db.Leads.IgnoreQueryFilters().SingleAsync(l => l.Id == paid.Value.LeadId);
        var order = await db.CustomerOrders.IgnoreQueryFilters().SingleAsync(o => o.Id == paid.Value.OrderId);
        Assert.Contains("Pagamento: Dinheiro (Troco para R$ 50,00)", lead.Notes);
        Assert.Equal("Dinheiro (Troco para R$ 50,00)", order.PaymentLabel);

        var pix = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId, "Bia Souza", "11988887777", Items: [new CatalogOrderLine(product.Id, 1)],
            PaymentMethod: "pix"), CancellationToken.None);
        var pixLead = await db.Leads.IgnoreQueryFilters().SingleAsync(l => l.Id == pix.Value!.LeadId);
        Assert.Contains("Pagamento: Pix na entrega", pixLead.Notes);
        Assert.Null(pix.Value!.ChangeFor);
    }
}
