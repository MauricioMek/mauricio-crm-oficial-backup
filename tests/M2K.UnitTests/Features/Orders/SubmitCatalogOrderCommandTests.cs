using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Catalog.Public.SubmitCatalogOrder;
using M2K.Application.Features.Orders;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;

namespace M2K.UnitTests.Features.Orders;

public class SubmitCatalogOrderCommandTests
{
    private const string MixedOrderMessage =
        "Não é possível misturar agendamento de serviços com produtos físicos no mesmo pedido. Por favor, conclua o agendamento e o pedido separadamente.";

    private sealed class DummyAudit : IAuditService
    {
        public Task RecordAsync(
            string action,
            string resourceType,
            string? resourceId = null,
            IReadOnlyDictionary<string, object?>? data = null,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private static async Task<(M2K.Infrastructure.Persistence.ApplicationDbContext Db, Guid TenantId, Product Service, Product Product)> SeedAsync()
    {
        var tenantId = Guid.NewGuid();
        var db = TestDbContextFactory.Create(new TestTenantContext().AsOwner(tenantId));
        db.Tenants.Add(new Tenant(tenantId) { Name = "Empresa Mista", Slug = $"empresa-{tenantId:N}", IsActive = true });

        var service = new Product("Consulta", "CONS", "Serviços", ProductType.Service, 120m, estimatedDurationMinutes: 45)
        {
            TenantId = tenantId
        };
        service.SetServiceDetails(ServiceModality.InPerson | ServiceModality.Online, null);
        var product = new Product("Kit", "KIT", "Produtos", ProductType.Product, 35m) { TenantId = tenantId };
        db.Products.AddRange(service, product);
        await db.SaveChangesAsync();
        return (db, tenantId, service, product);
    }

    [Fact]
    public async Task MixedServiceAndPhysicalProduct_IsRejectedWithoutPersistingAnything()
    {
        var (db, tenantId, service, product) = await SeedAsync();
        using var _ = db;
        var handler = new SubmitCatalogOrderCommandHandler(db, new DummyAudit());

        var result = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId,
            "Ana Lima",
            "11999998888",
            Items: [new CatalogOrderLine(service.Id, 1), new CatalogOrderLine(product.Id, 1)],
            ScheduledDate: SubmitCatalogOrderCommandValidator.TodayInBrazil().AddDays(1),
            ScheduledTimeSlot: "14:00"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("validation_error", result.Error!.Code);
        Assert.Equal(MixedOrderMessage, result.Error.Message);
        Assert.Empty(await db.CustomerOrders.IgnoreQueryFilters().ToListAsync());
        Assert.Empty(await db.CalendarEvents.IgnoreQueryFilters().ToListAsync());
        Assert.Empty(await db.Leads.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task ServiceOnly_CreatesScheduledAgendaEntryWithoutFreightOrOrderBeltCard()
    {
        var (db, tenantId, service, _) = await SeedAsync();
        using var dispose = db;
        var day = SubmitCatalogOrderCommandValidator.TodayInBrazil().AddDays(2);
        var handler = new SubmitCatalogOrderCommandHandler(db, new DummyAudit());

        var result = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId,
            "Bia Souza",
            "11988887777",
            Items: [new CatalogOrderLine(service.Id, 1)],
            Fulfillment: "delivery",
            ScheduledDate: day,
            ScheduledTimeSlot: "tarde",
            ServiceModality: "online"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("service", result.Value!.Fulfillment);
        Assert.Equal(0m, result.Value.FreightAmount);
        Assert.NotNull(result.Value.CalendarEventId);

        var order = await db.CustomerOrders.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("service", order.Kind);
        Assert.NotNull(order.ScheduledAt);
        Assert.Equal("Online", order.ServiceModality);
        Assert.Contains("sem frete de entrega", order.FulfillmentText);

        var calendarEvent = await db.CalendarEvents.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(order.ScheduledAt, calendarEvent.StartAt);
        Assert.Equal(calendarEvent.StartAt.AddMinutes(45), calendarEvent.EndAt);

        var belt = await new GetOrdersQueryHandler(db).Handle(new GetOrdersQuery(), CancellationToken.None);
        Assert.Empty(belt.Value!.Items);
    }

    [Fact]
    public async Task PhysicalProduct_IgnoresLegacyScheduleAndStaysOnlyOnOrderBelt()
    {
        var (db, tenantId, _, product) = await SeedAsync();
        using var dispose = db;
        var handler = new SubmitCatalogOrderCommandHandler(db, new DummyAudit());

        var result = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId,
            "Caio Alves",
            "11977776666",
            Items: [new CatalogOrderLine(product.Id, 2)],
            Fulfillment: "pickup",
            PreferredDate: SubmitCatalogOrderCommandValidator.TodayInBrazil().AddDays(3),
            PreferredTimeSlot: "manhã"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("pickup", result.Value!.Fulfillment);
        Assert.Null(result.Value.CalendarEventId);

        var order = await db.CustomerOrders.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("pickup", order.Kind);
        Assert.Null(order.ScheduledAt);
        Assert.Empty(await db.CalendarEvents.IgnoreQueryFilters().ToListAsync());

        var belt = await new GetOrdersQueryHandler(db).Handle(new GetOrdersQuery(), CancellationToken.None);
        Assert.Equal(order.Id, Assert.Single(belt.Value!.Items).Id);
    }
}
