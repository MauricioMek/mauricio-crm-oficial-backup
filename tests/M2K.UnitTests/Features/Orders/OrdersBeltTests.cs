using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Customers;
using M2K.Application.Features.Orders;
using M2K.Application.Features.Pipelines.Queries.GetPipelineBoard;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Infrastructure.Persistence;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Foundation.Domain.Primitives;

namespace M2K.UnitTests.Features.Orders;

public class OrdersBeltTests
{
    private sealed class DummyAudit : IAuditService
    {
        public Task RecordAsync(string action, string resourceType, string? resourceId = null, IReadOnlyDictionary<string, object?>? data = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private static ApplicationDbContext DbFor(Guid tenantId, string dbName) =>
        TestDbContextFactory.Create(new TestTenantContext().AsOwner(tenantId), dbName);

    private static CustomerOrder NewOrder(Guid tenantId, string name = "Ana", string phone = "(11) 98888-7777", decimal total = 50m, Guid? leadId = null, string items = "1x Pizza — 50,00 BRL") =>
        new(tenantId, leadId, name, phone, "delivery", total, "BRL", items, 1, "Rua A, 10", "Pix", null, null, null);

    [Fact]
    public void Order_MovesAlongTheBeltAndCanBeCancelledOrRestored()
    {
        var order = NewOrder(Guid.NewGuid());
        var now = DateTimeOffset.UtcNow;
        Assert.Equal(OrderStatus.Received, order.Status);

        order.MoveTo(OrderStatus.Preparing, now);
        order.MoveTo(OrderStatus.Ready, now);
        order.MoveTo(OrderStatus.Preparing, now); // one step back is allowed
        order.MoveTo(OrderStatus.Ready, now);
        order.MoveTo(OrderStatus.Completed, now);
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.Throws<M2K.Domain.Exceptions.DomainException>(() => order.MoveTo(OrderStatus.Cancelled, now)); // a finished order stays finished

        var other = NewOrder(Guid.NewGuid());
        Assert.Throws<M2K.Domain.Exceptions.DomainException>(() => other.MoveTo(OrderStatus.Ready, now)); // no skipping steps
        Assert.Throws<M2K.Domain.Exceptions.DomainException>(() => other.MoveTo(OrderStatus.Completed, now));
        other.MoveTo(OrderStatus.Cancelled, now);
        other.MoveTo(OrderStatus.Received, now); // restored
        Assert.Equal(OrderStatus.Received, other.Status);
    }

    [Fact]
    public async Task Belt_ShowsActiveOrdersAndOnlyTheLast24HoursOfClosedOnes()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        var now = DateTimeOffset.UtcNow;
        var received = NewOrder(tenant, "Recebido");
        var preparing = NewOrder(tenant, "Preparo");
        preparing.MoveTo(OrderStatus.Preparing, now);
        var doneToday = NewOrder(tenant, "Hoje");
        foreach (var step in new[] { OrderStatus.Preparing, OrderStatus.Ready, OrderStatus.Completed }) doneToday.MoveTo(step, now.AddHours(-2));
        var doneLongAgo = NewOrder(tenant, "Antigo");
        foreach (var step in new[] { OrderStatus.Preparing, OrderStatus.Ready, OrderStatus.Completed }) doneLongAgo.MoveTo(step, now.AddDays(-3));
        var cancelled = NewOrder(tenant, "Cancelado");
        cancelled.MoveTo(OrderStatus.Cancelled, now.AddHours(-1));
        db.CustomerOrders.AddRange(received, preparing, doneToday, doneLongAgo, cancelled);
        await db.SaveChangesAsync();

        var board = (await new GetOrdersQueryHandler(db).Handle(new GetOrdersQuery(), CancellationToken.None)).Value!;

        Assert.Equal(new[] { "Cancelado", "Hoje", "Preparo", "Recebido" }, board.Items.Select(o => o.CustomerName).OrderBy(n => n).ToArray());
        Assert.Equal(1, board.Summary.Received);
        Assert.Equal(1, board.Summary.Preparing);
        Assert.Equal(1, board.Summary.Completed);
        Assert.Equal(1, board.Summary.Cancelled);
        var card = board.Items.Single(o => o.CustomerName == "Recebido");
        Assert.Equal("(11) 98888-7777", card.Phone);
        Assert.Equal("5511988887777", card.WhatsappPhone);
        Assert.Equal("received", card.Status);
        Assert.Equal(6, card.Code.Length);
    }

    [Fact]
    public async Task Belt_SearchFindsByCustomerItemPhoneOrCode()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        var pizza = NewOrder(tenant, "Ana", "(11) 98888-7777", items: "2x Pizza Calabresa — 80,00 BRL");
        var consulta = NewOrder(tenant, "Bruno", "(21) 97777-1111", items: "1x Consulta — 250,00 BRL");
        db.CustomerOrders.AddRange(pizza, consulta);
        await db.SaveChangesAsync();
        var handler = new GetOrdersQueryHandler(db);

        Assert.Equal("Ana", Assert.Single((await handler.Handle(new GetOrdersQuery("ana"), CancellationToken.None)).Value!.Items).CustomerName);
        Assert.Equal("Ana", Assert.Single((await handler.Handle(new GetOrdersQuery("calabresa"), CancellationToken.None)).Value!.Items).CustomerName);
        Assert.Equal("Bruno", Assert.Single((await handler.Handle(new GetOrdersQuery("97777"), CancellationToken.None)).Value!.Items).CustomerName);
        Assert.Equal("Bruno", Assert.Single((await handler.Handle(new GetOrdersQuery(consulta.Id.ToString("N")[..6]), CancellationToken.None)).Value!.Items).CustomerName);
        Assert.Empty((await handler.Handle(new GetOrdersQuery("zzz"), CancellationToken.None)).Value!.Items);
    }

    [Fact]
    public async Task Belt_IsIsolatedPerTenantAndCannotBeChangedByAnother()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();
        CustomerOrder orderA, orderB;
        using (var seed = DbFor(tenantA, dbName)) { orderA = NewOrder(tenantA, "Cliente A"); seed.CustomerOrders.Add(orderA); await seed.SaveChangesAsync(); }
        using (var seed = DbFor(tenantB, dbName)) { orderB = NewOrder(tenantB, "Cliente B"); seed.CustomerOrders.Add(orderB); await seed.SaveChangesAsync(); }

        using var dbA = DbFor(tenantA, dbName);
        var board = (await new GetOrdersQueryHandler(dbA).Handle(new GetOrdersQuery(), CancellationToken.None)).Value!;
        Assert.Equal("Cliente A", Assert.Single(board.Items).CustomerName);

        var handler = new UpdateOrderStatusCommandHandler(dbA, new DummyAudit());
        var foreign = await handler.Handle(new UpdateOrderStatusCommand(orderB.Id, "preparing"), CancellationToken.None);
        Assert.Equal("not_found", foreign.Error!.Code);

        using var dbB = DbFor(tenantB, dbName);
        Assert.Equal(OrderStatus.Received, (await dbB.CustomerOrders.SingleAsync()).Status);
    }

    [Fact]
    public async Task UpdateStatus_MovesValidatesAndRefusesBadTransitions()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        var order = NewOrder(tenant);
        db.CustomerOrders.Add(order);
        await db.SaveChangesAsync();
        var handler = new UpdateOrderStatusCommandHandler(db, new DummyAudit());

        var moved = await handler.Handle(new UpdateOrderStatusCommand(order.Id, "preparing"), CancellationToken.None);
        Assert.True(moved.IsSuccess);
        Assert.Equal("preparing", moved.Value!.Status);
        Assert.True((await handler.Handle(new UpdateOrderStatusCommand(order.Id, "ready"), CancellationToken.None)).IsSuccess);
        Assert.Equal("validation_error", (await handler.Handle(new UpdateOrderStatusCommand(order.Id, "teleport"), CancellationToken.None)).Error!.Code);
        Assert.True((await handler.Handle(new UpdateOrderStatusCommand(order.Id, "received"), CancellationToken.None)).IsFailure); // cannot skip back two steps
        Assert.Equal("not_found", (await handler.Handle(new UpdateOrderStatusCommand(Guid.NewGuid(), "preparing"), CancellationToken.None)).Error!.Code);
    }

    [Fact]
    public async Task Customers_CountBeltOrdersAsPurchases()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        var lead = new Lead("Carla", null, "(11) 98888-7777", null, "catalogo_digital") { TenantId = tenant, CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-5) };
        db.Leads.Add(lead);
        db.CustomerOrders.AddRange(NewOrder(tenant, "Carla", total: 100m, leadId: lead.Id), NewOrder(tenant, "Carla", total: 60m, leadId: lead.Id));
        var cancelled = NewOrder(tenant, "Carla", total: 999m, leadId: lead.Id);
        cancelled.MoveTo(OrderStatus.Cancelled, DateTimeOffset.UtcNow);
        db.CustomerOrders.Add(cancelled);
        await db.SaveChangesAsync();

        var customer = Assert.Single((await new GetCustomersQueryHandler(db).Handle(new GetCustomersQuery(), CancellationToken.None)).Value!.Items);
        Assert.Equal(2, customer.TotalOrders);
        Assert.Equal(160m, customer.TotalSpent);
        Assert.Equal("recorrente", customer.StatusBadge);

        var history = (await new GetCustomerHistoryQueryHandler(db).Handle(new GetCustomerHistoryQuery(lead.Id), CancellationToken.None)).Value!;
        Assert.Equal(2, history.TotalOrders);
        Assert.Equal(3, history.Orders.Count); // the cancelled one is listed, only not counted
    }

    [Fact]
    public async Task SalesBoard_HidesLegacyCatalogOrdersAndAutomaticWhatsAppChats()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        var pipeline = new Pipeline("Comercial") { TenantId = tenant };
        var stage = pipeline.AddStage("Novo", 0);
        stage.TenantId = tenant;
        var catalogLead = new Lead("Cliente Catálogo", null, "11988887777", null, "catalogo_digital") { TenantId = tenant };
        var chatLead = new Lead("Contato", null, "11977776666", null, "WhatsApp") { TenantId = tenant };
        var dealLead = new Lead("Empresa B2B", null, "1133334444", null, "Indicação") { TenantId = tenant };
        db.Leads.AddRange(catalogLead, chatLead, dealLead);
        db.Pipelines.Add(pipeline);
        db.Opportunities.AddRange(
            new Opportunity("Pedido antigo", new Money(10m, "BRL"), pipeline.Id, stage.Id, leadId: catalogLead.Id) { TenantId = tenant },
            new Opportunity("WhatsApp — Contato", new Money(0m, "BRL"), pipeline.Id, stage.Id, leadId: chatLead.Id) { TenantId = tenant },
            new Opportunity("Contrato anual", new Money(5000m, "BRL"), pipeline.Id, stage.Id, leadId: dealLead.Id) { TenantId = tenant },
            new Opportunity("Sem lead", new Money(1m, "BRL"), pipeline.Id, stage.Id) { TenantId = tenant });
        await db.SaveChangesAsync();

        var board = (await new GetPipelineBoardQueryHandler(db).Handle(new GetPipelineBoardQuery(null), CancellationToken.None)).Value!;

        var names = board.Stages.SelectMany(s => s.Opportunities).Select(o => o.Name).OrderBy(n => n).ToArray();
        Assert.Equal(new[] { "Contrato anual", "Sem lead" }, names);
    }

    [Fact]
    public async Task FirstWhatsAppMessage_CreatesALeadButNoOpportunity()
    {
        var tenant = Guid.NewGuid();
        using var db = TestDbContextFactory.Create();
        db.Tenants.Add(new Tenant(tenant) { Name = "Clínica", Slug = "clinica-oi", IsActive = true });
        await db.SaveChangesAsync();

        var result = await new ProcessWhatsAppInboundCommandHandler(db).Handle(
            new ProcessWhatsAppInboundCommand(tenant, "11988887777", "Maria", "Oi, quanto custa?"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.IsNewLead);
        Assert.Single(await db.Leads.IgnoreQueryFilters().ToListAsync());
        Assert.Empty(await db.Opportunities.IgnoreQueryFilters().ToListAsync());
        Assert.Null(result.Value.OpportunityId);
    }

    [Fact]
    public async Task Simulate_CreatesAReceivedTestOrderFromActiveProducts()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        db.Tenants.Add(new Tenant(tenant) { Name = "Loja", Slug = "loja", IsActive = true, WhatsappNumber = "11988887777" });
        db.Products.Add(new Product("Suco", "SUCO", "Bebidas", ProductType.Product, 12m, "BRL") { TenantId = tenant });
        await db.SaveChangesAsync();

        var result = await new SimulateTestOrderCommandHandler(db, new TestTenantContext().AsOwner(tenant))
            .Handle(new SimulateTestOrderCommand(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var order = Assert.Single(db.CustomerOrders);
        Assert.Equal(OrderStatus.Received, order.Status);
        Assert.Equal("Cliente Teste (Simulador)", order.CustomerName);
        Assert.Equal(12m, order.Total);
        Assert.Contains("[SIMULAÇÃO/TESTE]", order.Notes);
        Assert.Contains("Suco", order.ItemsText);
    }
}
