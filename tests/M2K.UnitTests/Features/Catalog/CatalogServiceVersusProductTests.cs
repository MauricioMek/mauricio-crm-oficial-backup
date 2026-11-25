using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Catalog.Public.GetPublicCatalog;
using M2K.Application.Features.Catalog.Public.SubmitCatalogOrder;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;

namespace M2K.UnitTests.Features.Catalog;

public class CatalogServiceVersusProductTests
{
    private sealed class DummyAudit : IAuditService
    {
        public Task RecordAsync(string action, string resourceType, string? resourceId = null, IReadOnlyDictionary<string, object?>? data = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class FixedDistance(decimal km) : IDeliveryDistanceLookup
    {
        public Task<decimal?> DistanceKmAsync(Guid tenantId, string originZip, string destinationZip, CancellationToken cancellationToken)
            => Task.FromResult<decimal?>(km);
    }

    [Fact]
    public async Task Catalog_ServiceOnly_DoesNotAdvertiseDelivery()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId)
        {
            Name = "Clínica",
            Slug = "so-servico",
            IsActive = true,
            DeliveryOriginZipCode = "01310100",
            DeliveryPricePerKm = 2m,
            DeliveryEstimateMinutes = 40,
            PickupEstimateMinutes = 15
        });
        var service = new Product("Hemograma", "HEMO", "Exames", ProductType.Service, 80m, estimatedDurationMinutes: 20);
        service.TenantId = tenantId;
        service.SetServiceDetails(ServiceModality.InPerson | ServiceModality.Online, "jejum de 8h");
        db.Products.Add(service);
        await db.SaveChangesAsync();

        var catalog = await new GetPublicCatalogQueryHandler(db).Handle(new GetPublicCatalogQuery("so-servico"), CancellationToken.None);
        Assert.False(catalog.Value!.Fulfillment!.DeliveryAvailable);
        Assert.Null(catalog.Value.Fulfillment.DeliveryMinutes);
        Assert.Null(catalog.Value.Fulfillment.PickupMinutes);
        var item = Assert.Single(catalog.Value.Products);
        Assert.Equal(ProductType.Service, item.Type);
        Assert.Equal(20, item.EstimatedDurationMinutes);
        Assert.Equal("jejum de 8h", item.PreparationNotes);
        Assert.Equal(ServiceModality.InPerson | ServiceModality.Online, item.ServiceModalities);
    }

    [Fact]
    public async Task Order_ServiceSchedulesWithoutFreight_ProductDeliveryKeepsFreight()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId)
        {
            Name = "Loja",
            Slug = "loja-mista",
            IsActive = true,
            DeliveryOriginZipCode = "01310100",
            DeliveryBaseFee = 10m,
            DeliveryFranchiseKm = 0,
            DeliveryPricePerKm = 2m
        });
        var service = new Product("Consulta", "CONS", "Clínica", ProductType.Service, 100m, estimatedDurationMinutes: 45);
        service.TenantId = tenantId;
        service.SetServiceDetails(ServiceModality.InPerson, null);
        var goods = new Product("Kit", "KIT", "Loja", ProductType.Product, 30m) { TenantId = tenantId };
        var pipeline = new Pipeline("Comercial") { TenantId = tenantId };
        pipeline.AddStage("Novo", 0).TenantId = tenantId;
        db.Products.AddRange(service, goods);
        db.Pipelines.Add(pipeline);
        await db.SaveChangesAsync();

        var handler = new SubmitCatalogOrderCommandHandler(db, new DummyAudit(), new FixedDistance(5));
        var day = new DateOnly(2026, 11, 15);
        var booked = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId, "Ana Lima", "11999998888",
            Items: [new CatalogOrderLine(service.Id, 1)],
            Fulfillment: "delivery",
            ScheduledDate: day,
            ScheduledTimeSlot: "tarde",
            ServiceModality: "presencial"), CancellationToken.None);

        Assert.True(booked.IsSuccess);
        Assert.Equal(0m, booked.Value!.FreightAmount);
        Assert.Equal(100m, booked.Value.Total);
        var lead = await db.Leads.IgnoreQueryFilters().SingleAsync(l => l.Id == booked.Value.LeadId);
        Assert.Contains("Agendamento solicitado para 15/11/2026 - Tarde (Presencial) | Duração: 45 min", lead.Notes);
        Assert.Contains("sem frete de entrega", lead.Notes);

        var shipped = await handler.Handle(new SubmitCatalogOrderCommand(
            tenantId, "Bia Souza", "11988887777",
            Items: [new CatalogOrderLine(goods.Id, 1)],
            Fulfillment: "delivery",
            DeliveryZip: "04538133",
            DeliveryStreet: "Rua A",
            DeliveryNumber: "10",
            DeliveryDistrict: "Centro",
            DeliveryCity: "Sao Paulo"), CancellationToken.None);

        Assert.True(shipped.IsSuccess);
        Assert.Equal(20m, shipped.Value!.FreightAmount);
        Assert.Equal(50m, shipped.Value.Total);
    }
}
