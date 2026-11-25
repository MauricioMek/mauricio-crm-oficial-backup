using Foundation.Domain.Primitives;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Customers;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Infrastructure.Persistence;
using M2K.UnitTests.Common.TestBuilders;
using Xunit;

namespace M2K.UnitTests.Features.Customers;

public class CustomersQueryTests
{
    private sealed class DummyAudit : IAuditService
    {
        public Task RecordAsync(string action, string resourceType, string? resourceId = null, IReadOnlyDictionary<string, object?>? data = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private static ApplicationDbContext DbFor(Guid tenantId, string dbName) =>
        TestDbContextFactory.Create(new TestTenantContext().AsOwner(tenantId), dbName);

    private static Lead NewLead(Guid tenantId, string name, string? phone, string source, DateTimeOffset createdAt) =>
        new(name, null, phone, null, source) { TenantId = tenantId, CreatedAtUtc = createdAt };

    private static Opportunity NewOrder(Guid tenantId, Guid leadId, decimal amount, DateTimeOffset at, bool lost = false)
    {
        var opportunity = new Opportunity("Pedido", new Money(amount, "BRL"), Guid.NewGuid(), Guid.NewGuid(), leadId) { TenantId = tenantId, CreatedAtUtc = at };
        if (lost) opportunity.MarkAsLost("cancelado");
        return opportunity;
    }

    [Fact]
    public async Task Customers_AreGroupedByWhatsAppNumber_NoMatterTheFormat()
    {
        var tenant = Guid.NewGuid();
        var name = Guid.NewGuid().ToString();
        var now = DateTimeOffset.UtcNow;
        using var db = DbFor(tenant, name);
        var a = NewLead(tenant, "Maria", "(11) 98888-7777", "WhatsApp", now.AddDays(-30));
        var b = NewLead(tenant, "Maria Souza", "5511988887777", "catalogo_digital", now.AddDays(-2));
        var c = NewLead(tenant, "Maria", "1188887777", "catalogo_digital", now.AddDays(-1)); // without the ninth digit
        var other = NewLead(tenant, "João", "(21) 97777-1111", "catalogo_digital", now.AddDays(-1));
        db.Leads.AddRange(a, b, c, other);
        db.Opportunities.AddRange(
            NewOrder(tenant, a.Id, 100m, now.AddDays(-30)),
            NewOrder(tenant, b.Id, 250m, now.AddDays(-2)),
            NewOrder(tenant, c.Id, 999m, now.AddDays(-1), lost: true),
            NewOrder(tenant, other.Id, 40m, now.AddDays(-1)));
        await db.SaveChangesAsync();

        var result = await new GetCustomersQueryHandler(db).Handle(new GetCustomersQuery(), CancellationToken.None);

        var overview = result.Value!;
        Assert.Equal(2, overview.Summary.TotalCustomers);
        var maria = Assert.Single(overview.Items, i => i.WhatsappPhone == "5511988887777");
        Assert.Equal("(11) 98888-7777", maria.Phone);
        Assert.Equal(2, maria.TotalOrders); // the cancelled order does not count
        Assert.Equal(350m, maria.TotalSpent);
        Assert.Equal("recorrente", maria.StatusBadge);
        Assert.Equal("whatsapp", maria.SourceChannel); // first contact decides the channel
        Assert.Equal("Maria", maria.Name); // the most recently touched lead names the customer
        var joao = Assert.Single(overview.Items, i => i.Name == "João");
        Assert.Equal("novo", joao.StatusBadge);
        Assert.Equal("catalogo", joao.SourceChannel);
    }

    [Fact]
    public async Task Summary_CountsNewThisWeekRecurringAndRevenue()
    {
        var tenant = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        var oldRegular = NewLead(tenant, "Antiga", "(11) 91111-1111", "WhatsApp", now.AddDays(-60));
        var fresh = NewLead(tenant, "Nova", "(11) 92222-2222", "WhatsApp", now.AddDays(-1));
        db.Leads.AddRange(oldRegular, fresh);
        db.Opportunities.AddRange(
            NewOrder(tenant, oldRegular.Id, 100m, now.AddDays(-60)),
            NewOrder(tenant, oldRegular.Id, 50m, now.AddDays(-20)),
            NewOrder(tenant, fresh.Id, 30m, now.AddDays(-1)));
        await db.SaveChangesAsync();

        var overview = (await new GetCustomersQueryHandler(db).Handle(new GetCustomersQuery(), CancellationToken.None)).Value!;

        Assert.Equal(2, overview.Summary.TotalCustomers);
        Assert.Equal(1, overview.Summary.NewThisWeek);
        Assert.Equal(1, overview.Summary.RecurringCount);
        Assert.Equal(180m, overview.Summary.TotalRevenue);

        var recurring = (await new GetCustomersQueryHandler(db).Handle(new GetCustomersQuery(Filter: "recorrentes"), CancellationToken.None)).Value!;
        Assert.Equal("Antiga", Assert.Single(recurring.Items).Name);
        Assert.Equal(2, recurring.Summary.TotalCustomers); // the top metrics do not change with the filter
        var novos = (await new GetCustomersQueryHandler(db).Handle(new GetCustomersQuery(Filter: "novos"), CancellationToken.None)).Value!;
        Assert.Equal("Nova", Assert.Single(novos.Items).Name);
    }

    [Fact]
    public async Task Search_FindsByNameOrPhoneDigits()
    {
        var tenant = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        db.Leads.AddRange(
            NewLead(tenant, "Ana Paula", "(11) 98888-7777", "WhatsApp", now),
            NewLead(tenant, "Bruno", "(21) 97777-1111", "WhatsApp", now));
        await db.SaveChangesAsync();
        var handler = new GetCustomersQueryHandler(db);

        Assert.Equal("Ana Paula", Assert.Single((await handler.Handle(new GetCustomersQuery("ana"), CancellationToken.None)).Value!.Items).Name);
        Assert.Equal("Bruno", Assert.Single((await handler.Handle(new GetCustomersQuery("21 97777"), CancellationToken.None)).Value!.Items).Name);
        Assert.Empty((await handler.Handle(new GetCustomersQuery("zzz"), CancellationToken.None)).Value!.Items);
    }

    [Fact]
    public async Task Customers_AreIsolatedPerTenant_ListHistoryAndNotes()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();
        var now = DateTimeOffset.UtcNow;
        Lead leadA, leadB;
        using (var seed = DbFor(tenantA, dbName))
        {
            leadA = NewLead(tenantA, "Cliente A", "(11) 98888-7777", "WhatsApp", now);
            seed.Leads.Add(leadA);
            seed.Opportunities.Add(NewOrder(tenantA, leadA.Id, 100m, now));
            await seed.SaveChangesAsync();
        }

        using (var seed = DbFor(tenantB, dbName))
        {
            // The same phone number is a customer of another company too.
            leadB = NewLead(tenantB, "Cliente B", "(11) 98888-7777", "WhatsApp", now);
            seed.Leads.Add(leadB);
            seed.Opportunities.Add(NewOrder(tenantB, leadB.Id, 900m, now));
            await seed.SaveChangesAsync();
        }

        using var dbA = DbFor(tenantA, dbName);
        var overview = (await new GetCustomersQueryHandler(dbA).Handle(new GetCustomersQuery(), CancellationToken.None)).Value!;
        var onlyA = Assert.Single(overview.Items);
        Assert.Equal("Cliente A", onlyA.Name);
        Assert.Equal(100m, onlyA.TotalSpent);
        Assert.Equal(100m, overview.Summary.TotalRevenue);

        var history = await new GetCustomerHistoryQueryHandler(dbA).Handle(new GetCustomerHistoryQuery(leadA.Id), CancellationToken.None);
        Assert.Equal(1, history.Value!.TotalOrders);
        var foreign = await new GetCustomerHistoryQueryHandler(dbA).Handle(new GetCustomerHistoryQuery(leadB.Id), CancellationToken.None);
        Assert.True(foreign.IsFailure);
        Assert.Equal("not_found", foreign.Error!.Code);

        var ctxA = new TestTenantContext().AsOwner(tenantA);
        var denied = await new SetCustomerPreferencesCommandHandler(dbA, ctxA, new DummyAudit())
            .Handle(new SetCustomerPreferencesCommand(leadB.Id, "invadindo"), CancellationToken.None);
        Assert.True(denied.IsFailure);

        await new SetCustomerPreferencesCommandHandler(dbA, ctxA, new DummyAudit())
            .Handle(new SetCustomerPreferencesCommand(leadA.Id, "Prefere manhã"), CancellationToken.None);
        using var dbB = DbFor(tenantB, dbName);
        var historyB = await new GetCustomerHistoryQueryHandler(dbB).Handle(new GetCustomerHistoryQuery(leadB.Id), CancellationToken.None);
        Assert.Null(historyB.Value!.PreferenceNotes); // company A's note never reaches company B
        Assert.Equal(900m, historyB.Value.TotalSpent);
    }

    [Fact]
    public async Task History_AggregatesOrdersAppointmentsAddressAndNotesByPhone()
    {
        var tenant = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        var first = NewLead(tenant, "Carla", "(11) 98888-7777", "WhatsApp", now.AddDays(-10));
        var second = NewLead(tenant, "Carla", "5511988887777", "catalogo_digital", now.AddDays(-1));
        second.UpdateDetails("Carla", "carla@email.com", "5511988887777", null,
            "Pedido pelo catálogo digital:\n- Consulta x1 = 250,00 BRL (primeira vez)\n- Exame x2 = 160,00 BRL\nRetirada na unidade\nTotal: 410,00 BRL\nPagamento: Pix na entrega");
        db.Leads.AddRange(first, second);
        var oldOrder = NewOrder(tenant, first.Id, 100m, now.AddDays(-10));
        var newOrder = NewOrder(tenant, second.Id, 410m, now.AddDays(-1));
        db.Opportunities.AddRange(oldOrder, newOrder);
        db.CalendarEvents.Add(new CalendarEvent("[Catálogo] Carla", null, CalendarEventType.Meeting, now.AddDays(3), now.AddDays(3).AddHours(1),
            leadId: second.Id, opportunityId: newOrder.Id) { TenantId = tenant });
        var link = new CustomerPersonalLink(tenant, "1188887777", "11988887777", "ABCD2345", "Carla", DateTime.UtcNow.AddDays(10));
        link.RememberAddress("01310100", "Av. Paulista", "1000", "Bela Vista", "São Paulo/SP", "Apto 5");
        db.CustomerPersonalLinks.Add(link);
        await db.SaveChangesAsync();

        var ctx = new TestTenantContext().AsOwner(tenant);
        await new SetCustomerPreferencesCommandHandler(db, ctx, new DummyAudit())
            .Handle(new SetCustomerPreferencesCommand(first.Id, "  Prefere atendimento matutino  "), CancellationToken.None);

        // The sheet opens from either lead of the same number and shows the same customer.
        var fromOld = (await new GetCustomerHistoryQueryHandler(db).Handle(new GetCustomerHistoryQuery(first.Id), CancellationToken.None)).Value!;
        var fromNew = (await new GetCustomerHistoryQueryHandler(db).Handle(new GetCustomerHistoryQuery(second.Id), CancellationToken.None)).Value!;
        Assert.Equal(fromOld.TotalOrders, fromNew.TotalOrders);

        Assert.Equal("Carla", fromNew.Name);
        Assert.Equal("carla@email.com", fromNew.Email);
        Assert.Equal("5511988887777", fromNew.WhatsappPhone);
        Assert.Equal(2, fromNew.TotalOrders);
        Assert.Equal(510m, fromNew.TotalSpent);
        Assert.Equal("recorrente", fromNew.StatusBadge);
        Assert.Equal("whatsapp", fromNew.SourceChannel);
        Assert.True(fromNew.HasPersonalLink);
        Assert.Equal("Av. Paulista", fromNew.Address!.Street);
        Assert.Equal("Prefere atendimento matutino", fromNew.PreferenceNotes);
        Assert.Equal(2, fromNew.Orders.Count);
        var latest = fromNew.Orders[0];
        Assert.Equal(newOrder.Id, latest.Id);
        Assert.Equal(["Consulta x1 = 250,00 BRL (primeira vez)", "Exame x2 = 160,00 BRL"], latest.Items);
        Assert.Equal("Pix na entrega", latest.Payment);
        Assert.NotNull(latest.ScheduledFor);
        Assert.Equal("open", latest.Status);
    }

    [Fact]
    public async Task Preferences_AreUpsertedValidatedAndShared()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());
        var lead = NewLead(tenant, "Dani", "(11) 95555-4444", "manual", DateTimeOffset.UtcNow);
        db.Leads.Add(lead);
        await db.SaveChangesAsync();
        var handler = new SetCustomerPreferencesCommandHandler(db, new TestTenantContext().AsOwner(tenant), new DummyAudit());

        Assert.True((await handler.Handle(new SetCustomerPreferencesCommand(lead.Id, "Sem cebola"), CancellationToken.None)).IsSuccess);
        Assert.True((await handler.Handle(new SetCustomerPreferencesCommand(lead.Id, "Sem cebola e sem pimenta"), CancellationToken.None)).IsSuccess);
        Assert.Single(db.CustomerProfiles);
        Assert.Equal("Sem cebola e sem pimenta", db.CustomerProfiles.Single().PreferenceNotes);

        var tooLong = await handler.Handle(new SetCustomerPreferencesCommand(lead.Id, new string('x', 1001)), CancellationToken.None);
        Assert.True(tooLong.IsFailure);

        await handler.Handle(new SetCustomerPreferencesCommand(lead.Id, "   "), CancellationToken.None);
        Assert.Null(db.CustomerProfiles.Single().PreferenceNotes);
    }

    [Theory]
    [InlineData("WhatsApp", "whatsapp")]
    [InlineData("instagram_bio", "instagram_bio")]
    [InlineData("QR Balcão", "qr_balcao")]
    [InlineData("catalogo_digital", "catalogo")]
    [InlineData("landing_page", "site")]
    [InlineData(null, "manual")]
    [InlineData("Indicação", "manual")]
    public void Channel_IsNormalized(string? source, string expected) => Assert.Equal(expected, CustomerKeys.Channel(source));
}
