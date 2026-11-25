using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using M2K.UnitTests.Common.TestBuilders;

namespace M2K.UnitTests.Features.Webhooks;

public class WhatsAppAiTestModeTests
{
    private const string Authorized = "5511999990001";
    private const string Stranger = "5511988887777";

    private sealed class NoDistance : IDeliveryDistanceLookup
    {
        public Task<decimal?> DistanceKmAsync(Guid tenantId, string originZip, string destinationZip, CancellationToken cancellationToken)
            => Task.FromResult<decimal?>(null);
    }

    [Fact]
    public void TestModeOnAndAuthorizedNumberMayReceiveAnAiReply()
    {
        Assert.False(WhatsAppIgnoredNumbers.ShouldSilence(true, null, Authorized, true, "11999990001"));
    }

    [Fact]
    public void TestModeOnAndUnknownNumberIsSilenced()
    {
        Assert.True(WhatsAppIgnoredNumbers.ShouldSilence(true, null, Stranger, true, "11999990001"));
        Assert.True(WhatsAppIgnoredNumbers.ShouldSilence(true, null, Stranger, true, null));
    }

    [Fact]
    public void TestModeOffAnswersEveryone()
    {
        Assert.False(WhatsAppIgnoredNumbers.ShouldSilence(true, null, Stranger, false, "11999990001"));
        Assert.False(WhatsAppIgnoredNumbers.ShouldSilence(true, null, Stranger, false, null));
    }

    [Fact]
    public void SilentListAndSwitchedOffAiStillWinInsideTheTestMode()
    {
        Assert.True(WhatsAppIgnoredNumbers.ShouldSilence(true, "11999990001", Authorized, true, "11999990001"));
        Assert.True(WhatsAppIgnoredNumbers.ShouldSilence(false, null, Authorized, true, "11999990001"));
    }

    private static async Task<Guid> SeedAsync(M2K.Application.Common.Interfaces.IApplicationDbContext db, bool testMode)
    {
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new Tenant(tenantId)
        {
            Name = "Clínica Vida", Slug = "clinica-vida-saude", IsActive = true,
            WhatsappAiTestMode = testMode, WhatsappAiTestNumbers = "11999990001"
        });
        await db.SaveChangesAsync();
        return tenantId;
    }

    [Fact]
    public async Task AssistantContextOnlyAllowsTheAuthorizedNumberWhileTestModeIsOn()
    {
        var db = TestDbContextFactory.Create();
        var tenantId = await SeedAsync(db, true);
        var handler = new GetWhatsAppAssistantContextQueryHandler(db, new NoDistance());

        var allowed = await handler.Handle(new GetWhatsAppAssistantContextQuery(tenantId, Authorized, Message: "oi"), CancellationToken.None);
        var silenced = await handler.Handle(new GetWhatsAppAssistantContextQuery(tenantId, Stranger, Message: "oi"), CancellationToken.None);

        Assert.True(allowed.Value!.ReplyAllowed);
        Assert.False(silenced.Value!.ReplyAllowed);
        Assert.Null(silenced.Value.CannedReply);
    }

    [Fact]
    public async Task AssistantContextAnswersEveryoneWhenTestModeIsOff()
    {
        var db = TestDbContextFactory.Create();
        var tenantId = await SeedAsync(db, false);
        var handler = new GetWhatsAppAssistantContextQueryHandler(db, new NoDistance());

        var result = await handler.Handle(new GetWhatsAppAssistantContextQuery(tenantId, Stranger, Message: "oi"), CancellationToken.None);

        Assert.True(result.Value!.ReplyAllowed);
    }

    [Fact]
    public async Task IgnoredCheckAndInboundRecordKeepTheHistoryButFlagUnauthorizedSenders()
    {
        var db = TestDbContextFactory.Create();
        var tenantId = await SeedAsync(db, true);

        var check = new CheckWhatsAppIgnoredQueryHandler(db);
        Assert.True((await check.Handle(new CheckWhatsAppIgnoredQuery(tenantId, Stranger), CancellationToken.None)).Value);
        Assert.False((await check.Handle(new CheckWhatsAppIgnoredQuery(tenantId, Authorized), CancellationToken.None)).Value);

        var inbound = new ProcessWhatsAppInboundCommandHandler(db);
        var stranger = await inbound.Handle(new ProcessWhatsAppInboundCommand(tenantId, Stranger, MessageText: "oi"), CancellationToken.None);
        var tester = await inbound.Handle(new ProcessWhatsAppInboundCommand(tenantId, Authorized, MessageText: "oi"), CancellationToken.None);

        Assert.True(stranger.Value!.IsIgnored);
        Assert.NotNull(stranger.Value.LeadId); // still recorded in the history
        Assert.False(tester.Value!.IsIgnored);
    }

    [Fact]
    public void SettingsRequireAtLeastOneNumberToTurnTheTestModeOn()
    {
        var tenant = new Tenant(Guid.NewGuid()) { Name = "x", Slug = "x" };

        var empty = WhatsAppAssistantSettings.Apply(tenant, new WhatsAppAssistantSettingsDto(null, null, null, null, null, null, null, null, null, AiTestMode: true, AiTestNumbers: " "));
        var bad = WhatsAppAssistantSettings.Apply(tenant, new WhatsAppAssistantSettingsDto(null, null, null, null, null, null, null, null, null, AiTestMode: true, AiTestNumbers: "abc"));
        var ok = WhatsAppAssistantSettings.Apply(tenant, new WhatsAppAssistantSettingsDto(null, null, null, null, null, null, null, null, null, AiTestMode: true, AiTestNumbers: "(11) 99999-0001, 11999990001"));

        Assert.NotNull(empty);
        Assert.NotNull(bad);
        Assert.Null(ok);
        Assert.True(tenant.WhatsappAiTestMode);
        Assert.Equal("11999990001", tenant.WhatsappAiTestNumbers);
    }

    [Fact]
    public void SettingsSavedWithoutTheTestFieldsLeaveTheModeUntouched()
    {
        var tenant = new Tenant(Guid.NewGuid()) { Name = "x", Slug = "x", WhatsappAiTestMode = true, WhatsappAiTestNumbers = "11999990001" };

        var error = WhatsAppAssistantSettings.Apply(tenant, new WhatsAppAssistantSettingsDto(null, null, null, null, null, null, null, null, null));

        Assert.Null(error);
        Assert.True(tenant.WhatsappAiTestMode);
        Assert.Equal("11999990001", tenant.WhatsappAiTestNumbers);
    }
}
