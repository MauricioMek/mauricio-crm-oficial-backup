using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using M2K.UnitTests.Common.TestBuilders;

namespace M2K.UnitTests.Features.Webhooks;

public class WhatsAppTenantResolutionTests
{
    [Fact]
    public void InstanceNameBecomesTheTenantSlug()
    {
        Assert.Equal("clinica-vida-saude", WhatsAppInstanceNames.SlugFrom("m2k-clinica-vida-saude"));
        Assert.Null(WhatsAppInstanceNames.SlugFrom("outra-instancia"));
    }

    [Fact]
    public void EmptyTenantIsAcceptedWhenTheInstanceNamesTheCompany()
    {
        var validator = new ProcessWhatsAppInboundCommandValidator();
        var valid = validator.Validate(new ProcessWhatsAppInboundCommand(Guid.Empty, "11988887777", Instance: "m2k-clinica-vida-saude"));
        var missing = validator.Validate(new ProcessWhatsAppInboundCommand(Guid.Empty, "11988887777"));
        Assert.True(valid.IsValid);
        Assert.False(missing.IsValid);
    }

    [Fact]
    public async Task InboundMessageResolvesTheCompanyFromTheInstanceSlug()
    {
        var tenantId = Guid.NewGuid();
        var db = TestDbContextFactory.Create();
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica Vida", Slug = "clinica-vida-saude", IsActive = true });
        await db.SaveChangesAsync();

        var handler = new ProcessWhatsAppInboundCommandHandler(db);
        var resolved = await handler.Handle(
            new ProcessWhatsAppInboundCommand(Guid.Empty, "11988887777", MessageText: "oi", Instance: "m2k-clinica-vida-saude"),
            CancellationToken.None);
        var unknown = await handler.Handle(
            new ProcessWhatsAppInboundCommand(Guid.Empty, "11988887777", MessageText: "oi", Instance: "m2k-empresa-inexistente"),
            CancellationToken.None);

        Assert.True(resolved.IsSuccess);
        Assert.Equal("not_found", unknown.Error!.Code);
    }
}
