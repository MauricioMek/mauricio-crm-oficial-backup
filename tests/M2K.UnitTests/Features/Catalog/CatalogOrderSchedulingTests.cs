using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Calendar.Queries.GetCalendarEventById;
using M2K.Application.Features.Calendar.Queries.GetCalendarEvents;
using M2K.Application.Features.Catalog.Public.SubmitCatalogOrder;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace M2K.UnitTests.Features.Catalog;

public class CatalogOrderSchedulingTests
{
    private sealed class DummyAuditService : IAuditService
    {
        public Task RecordAsync(string action, string resourceType, string? resourceId = null, IReadOnlyDictionary<string, object?>? data = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private static async Task<(M2K.Infrastructure.Persistence.ApplicationDbContext Db, Guid TenantId, Product Product)> SeedAsync(string? dbName = null)
    {
        var db = TestDbContextFactory.Create(dbName: dbName);
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica Vida", Slug = "clinica-vida-saude", IsActive = true });
        var product = new Product("Consulta", "CONSULTA", "Clínica", ProductType.Service, 250m, "BRL") { TenantId = tenantId };
        var pipeline = new Pipeline("Comercial") { TenantId = tenantId };
        pipeline.AddStage("Novo", 0).TenantId = tenantId;
        db.Products.Add(product);
        db.Pipelines.Add(pipeline);
        await db.SaveChangesAsync();
        return (db, tenantId, product);
    }

    private static SubmitCatalogOrderCommand Order(Guid tenantId, Guid productId, DateOnly? date, string? slot) => new(
        tenantId, "Ana Lima", "(11) 99999-8888", "ana@email.com", null,
        [new CatalogOrderLine(productId, 1)], PreferredDate: date, PreferredTimeSlot: slot);

    [Fact]
    public async Task Order_WithPreferredDate_CreatesLinkedCalendarEvent()
    {
        var (db, tenantId, product) = await SeedAsync();
        using var _ = db;
        var date = SubmitCatalogOrderCommandValidator.TodayInBrazil().AddDays(2);

        var result = await new SubmitCatalogOrderCommandHandler(db, new DummyAuditService())
            .Handle(Order(tenantId, product.Id, date, "tarde"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value!.CalendarEventId);
        var ev = await db.CalendarEvents.IgnoreQueryFilters().SingleAsync(e => e.Id == result.Value.CalendarEventId);
        Assert.Equal(tenantId, ev.TenantId);
        Assert.Equal(result.Value.LeadId, ev.LeadId);
        Assert.Null(ev.OpportunityId); // an appointment lives in the Agenda and never becomes a sales opportunity
        var order = await db.CustomerOrders.IgnoreQueryFilters().SingleAsync(o => o.Id == result.Value.OrderId);
        Assert.Equal(ev.StartAt, order.ScheduledAt);
        Assert.StartsWith("[Catálogo] Ana Lima", ev.Title);
        Assert.Equal(new DateTimeOffset(date.ToDateTime(new TimeOnly(14, 0)), TimeSpan.FromHours(-3)), ev.StartAt);
        Assert.Equal(ev.StartAt.AddHours(1), ev.EndAt);
        Assert.Equal(TimeSpan.Zero, ev.StartAt.Offset); // Npgsql rejects non-UTC offsets for timestamptz
        Assert.Equal(TimeSpan.Zero, ev.EndAt.Offset);
    }

    [Fact]
    public async Task ServiceOrder_WithoutDateAndTime_IsRejected()
    {
        var (db, tenantId, product) = await SeedAsync();
        using var _ = db;

        var result = await new SubmitCatalogOrderCommandHandler(db, new DummyAuditService())
            .Handle(Order(tenantId, product.Id, null, null), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Escolha a data do agendamento.", result.Error!.Message);
        Assert.Empty(await db.CalendarEvents.IgnoreQueryFilters().ToListAsync());
        Assert.Empty(await db.CustomerOrders.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task CalendarQueries_ExposeTheLeadOfABeltOrder()
    {
        var dbName = Guid.NewGuid().ToString();
        var (seedDb, tenantId, product) = await SeedAsync(dbName);
        using var _ = seedDb;
        var date = SubmitCatalogOrderCommandValidator.TodayInBrazil().AddDays(1);
        var order = await new SubmitCatalogOrderCommandHandler(seedDb, new DummyAuditService())
            .Handle(Order(tenantId, product.Id, date, "18:45"), CancellationToken.None);

        // Read as the tenant's own user: the calendar queries run under the tenant query filter.
        using var db = TestDbContextFactory.Create(new TestTenantContext().AsAdmin(tenantId), dbName);
        var list = await new GetCalendarEventsQueryHandler(db).Handle(new GetCalendarEventsQuery(), CancellationToken.None);
        var summary = Assert.Single(list.Value!);
        Assert.Equal("Ana Lima", summary.LeadName);
        Assert.Null(summary.OpportunityAmount);

        var detail = await new GetCalendarEventByIdQueryHandler(db).Handle(new GetCalendarEventByIdQuery(order.Value!.CalendarEventId!.Value), CancellationToken.None);
        Assert.Equal("(11) 99999-8888", detail.Value!.LeadPhone);
        Assert.Null(detail.Value.OpportunityTitle);
    }

    [Theory]
    [InlineData(-1, "manhã", false)]
    [InlineData(1, "manhã", true)]
    [InlineData(1, "noite", true)]
    [InlineData(1, "20:30", true)]
    [InlineData(1, "25:99", false)]
    [InlineData(1, "madrugada", false)]
    [InlineData(400, "tarde", false)]
    public void Validator_ChecksPreferredDateAndSlot(int dayOffset, string slot, bool valid)
    {
        var date = SubmitCatalogOrderCommandValidator.TodayInBrazil().AddDays(dayOffset);

        var result = new SubmitCatalogOrderCommandValidator().Validate(Order(Guid.NewGuid(), Guid.NewGuid(), date, slot));

        Assert.Equal(valid, result.IsValid);
    }
}
