using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Leads.Public.CreatePublicLead;
using M2K.Domain.Entities;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace M2K.UnitTests.Features.Leads;

public class CreatePublicLeadTests
{
    private class DummyAuditService : IAuditService
    {
        public Task RecordAsync(
            string action,
            string resourceType,
            string? resourceId = null,
            IReadOnlyDictionary<string, object?>? data = null,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Handle_WithValidActiveTenant_CreatesLeadWithCorrectTenantId()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        var tenant = new Tenant(tenantId)
        {
            Name = "Clínica Teste",
            Slug = "clinica-teste",
            IsActive = true
        };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var handler = new CreatePublicLeadCommandHandler(db, new DummyAuditService());
        var command = new CreatePublicLeadCommand(
            TenantId: tenantId,
            Name: "Carlos Oliveira",
            Email: "carlos@teste.com",
            Phone: "11988887777",
            Source: "landing_page",
            Notes: "Interesse em consulta");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value);

        var createdLead = await db.Leads.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.Id == result.Value);
        Assert.NotNull(createdLead);
        Assert.Equal(tenantId, createdLead.TenantId);
        Assert.Equal("Carlos Oliveira", createdLead.Name);
        Assert.Equal("carlos@teste.com", createdLead.Email);
        Assert.Equal("11988887777", createdLead.Phone);
        Assert.Equal("landing_page", createdLead.Source);
        Assert.Contains("Interesse em consulta", createdLead.Notes);
    }

    [Fact]
    public async Task Handle_WithInactiveOrNonexistentTenant_ReturnsFailure()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = Guid.NewGuid();
        var tenant = new Tenant(tenantId)
        {
            Name = "Academia Inativa",
            Slug = "academia-inativa",
            IsActive = false
        };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var handler = new CreatePublicLeadCommandHandler(db, new DummyAuditService());
        var command = new CreatePublicLeadCommand(
            TenantId: tenantId,
            Name: "Maria Souza",
            Email: "maria@teste.com");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("not_found", result.Error?.Code);
    }
}

