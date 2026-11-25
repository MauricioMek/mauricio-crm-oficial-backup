using Foundation.Domain.Primitives;
using M2K.Application.Features.Attendance;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;

namespace M2K.UnitTests.Features.Attendance;

public class HumanHandoffTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task ReasonOutsideOneToSixIsRejectedWithoutMuting(int code)
    {
        var tenantId = Guid.NewGuid();
        using var db = TestDbContextFactory.Create();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica", Slug = "clinica", IsActive = true, OwnerAlertPhone = "11977776666" });
        await db.SaveChangesAsync();

        var result = await new RequestHumanInterventionCommandHandler(db)
            .Handle(new RequestHumanInterventionCommand(tenantId, "11999998888", code), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Empty(db.AttendanceSessions.IgnoreQueryFilters());
        Assert.Empty(db.OutboxMessages.IgnoreQueryFilters());
    }

    [Fact]
    public async Task ValidReasonMutesAndFuseIgnoresASecondAlert()
    {
        var tenantId = Guid.NewGuid();
        using var db = TestDbContextFactory.Create();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica", Slug = "clinica", IsActive = true, Plan = PlanTier.Professional, OwnerAlertPhone = "11977776666", EnableHumanHandoffAlerts = true });
        await db.SaveChangesAsync();

        var handler = new RequestHumanInterventionCommandHandler(db);
        var first = await handler.Handle(new RequestHumanInterventionCommand(tenantId, "11999998888", 2), CancellationToken.None);
        var second = await handler.Handle(new RequestHumanInterventionCommand(tenantId, "11999998888", 5), CancellationToken.None);

        Assert.True(first.Value!.Accepted);
        Assert.True(first.Value.AlertSent);
        Assert.False(second.Value!.Accepted);
        Assert.False(second.Value.AlertSent);
        var session = Assert.Single(db.AttendanceSessions.IgnoreQueryFilters());
        Assert.True(session.IsAiMuted);
        Assert.Equal(2, session.HumanAttentionReasonCode);
        Assert.Equal(1, db.OutboxMessages.IgnoreQueryFilters().Count());
        Assert.Contains("https://wa.me/5511999998888", db.OutboxMessages.IgnoreQueryFilters().Single().Payload);
    }

    [Fact]
    public async Task ToggleOnlyChangesTheCurrentTenantConversation()
    {
        var mine = Guid.NewGuid();
        var other = Guid.NewGuid();
        using var db = TestDbContextFactory.Create(new TestTenantContext().AsOwner(mine));
        var foreign = new AttendanceSession("1199998888", "11999998888") { TenantId = other };
        foreign.SetAiMuted(false, DateTime.UtcNow);
        db.AttendanceSessions.Add(foreign);
        await db.SaveChangesAsync();

        var muted = await new ToggleConversationAiCommandHandler(db, new TestTenantContext().AsOwner(mine))
            .Handle(new ToggleConversationAiCommand("11999998888", true), CancellationToken.None);

        Assert.True(muted.Value);
        var rows = db.AttendanceSessions.IgnoreQueryFilters().ToList();
        Assert.Equal(2, rows.Count);
        Assert.False(rows.Single(r => r.TenantId == other).IsAiMuted);
        Assert.True(rows.Single(r => r.TenantId == mine).IsAiMuted);
    }

    [Fact]
    public async Task ConsentCreatesThePersonalLinkOnlyForTheOrderTenant()
    {
        using var db = TestDbContextFactory.Create();
        var clinic = Guid.NewGuid();
        var other = Guid.NewGuid();
        db.Tenants.Add(new Tenant(clinic) { Name = "Clínica", Slug = "clinica", IsActive = true });
        db.Tenants.Add(new Tenant(other) { Name = "Outra", Slug = "outra", IsActive = true });
        var lead = new Lead("Ana", null, "11999998888", null, "catalogo_digital") { TenantId = clinic };
        lead.UpdateDetails(lead.Name, null, lead.Phone, null, "Entrega: Rua A, 10 - Centro, Sao Paulo - CEP 01310-100");
#pragma warning disable CS0618
        var order = new Opportunity("Consulta", new Money(100m, "BRL"), Guid.NewGuid(), Guid.NewGuid(), lead.Id) { TenantId = clinic };
#pragma warning restore CS0618
        db.Leads.Add(lead);
        db.Opportunities.Add(order);
        await db.SaveChangesAsync();

        var handler = new GrantPersonalLinkConsentCommandHandler(db);
        var denied = await handler.Handle(new GrantPersonalLinkConsentCommand("outra", order.Id, true), CancellationToken.None);
        Assert.True(denied.IsFailure);
        Assert.Empty(db.CustomerPersonalLinks.IgnoreQueryFilters());

        var granted = await handler.Handle(new GrantPersonalLinkConsentCommand("clinica", order.Id, true), CancellationToken.None);
        Assert.True(granted.IsSuccess);
        Assert.Matches("^/c/[^/]+/" + granted.Value!.Code + "$", granted.Value.ShortPath);
        var link = Assert.Single(db.CustomerPersonalLinks.IgnoreQueryFilters());
        Assert.Equal(clinic, link.TenantId);
        Assert.Equal("catalog_post_checkout", link.ConsentSource);
        Assert.NotNull(link.ConsentAt);
        Assert.Equal("01310100", link.LastZipCode);
        Assert.Equal("Rua A", link.LastStreet);
    }

    [Fact]
    public async Task BasicPlanMutesWithoutSendingTheOwnerAlert()
    {
        var tenantId = Guid.NewGuid();
        using var db = TestDbContextFactory.Create();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica", Slug = "clinica", IsActive = true, Plan = PlanTier.Basic, OwnerAlertPhone = "11977776666", EnableHumanHandoffAlerts = true });
        await db.SaveChangesAsync();

        var result = await new RequestHumanInterventionCommandHandler(db)
            .Handle(new RequestHumanInterventionCommand(tenantId, "11999998888", 2), CancellationToken.None);

        Assert.True(result.Value!.Accepted);
        Assert.False(result.Value.AlertSent);
        Assert.Empty(db.OutboxMessages.IgnoreQueryFilters());
    }
}
