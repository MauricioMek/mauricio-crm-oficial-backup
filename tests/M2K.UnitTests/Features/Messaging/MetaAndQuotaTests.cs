using System.Net;
using System.Text;
using System.Text.Json;
using M2K.Application.Features.Messaging;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using M2K.Infrastructure.WhatsApp;
using M2K.UnitTests.Common.TestBuilders;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace M2K.UnitTests.Features.Messaging;

public class MetaAndQuotaTests
{
    private const string PhoneId = "109876543210987";

    private const string PayloadTemplate = """
        {"object":"whatsapp_business_account","entry":[{"id":"1","changes":[{"field":"messages","value":{
          "messaging_product":"whatsapp",
          "metadata":{"display_phone_number":"5511999990000","phone_number_id":"__PHONE_ID__"},
          "contacts":[{"profile":{"name":"Ana Lima"},"wa_id":"5511988887777"}],
          "messages":[__MESSAGES__]
        }}]}]}
        """;

    private static string Payload(string messages, string phoneId = PhoneId) =>
        PayloadTemplate.Replace("__PHONE_ID__", phoneId).Replace("__MESSAGES__", messages);

    private const string TextMessage = """{"from":"5511988887777","id":"wamid.AAA","timestamp":"1762700000","type":"text","text":{"body":"Oi, queria agendar"}}""";

    // ---- webhook parsing

    [Fact]
    public void ParsesTextMessagesFromTheOfficialPayload()
    {
        using var doc = JsonDocument.Parse(Payload(TextMessage));

        var messages = MetaWebhookParser.Parse(doc.RootElement);

        var message = Assert.Single(messages);
        Assert.Equal(PhoneId, message.PhoneNumberId);
        Assert.Equal("5511988887777", message.From);
        Assert.Equal("Ana Lima", message.ProfileName);
        Assert.Equal("text", message.Type);
        Assert.Equal("Oi, queria agendar", message.Text);
        Assert.Equal("wamid.AAA", message.MessageId);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1762700000), message.Timestamp);
    }

    [Fact]
    public void ButtonsInteractiveRepliesAndMediaAreNormalizedToText()
    {
        const string messages = """
            {"from":"5511988887777","id":"b1","type":"button","button":{"text":"Confirmar"}},
            {"from":"5511988887777","id":"i1","type":"interactive","interactive":{"button_reply":{"title":"Sim"}}},
            {"from":"5511988887777","id":"m1","type":"image","image":{"caption":"minha receita"}},
            {"from":"5511988887777","id":"a1","type":"audio","audio":{"id":"x"}}
            """;
        using var doc = JsonDocument.Parse(Payload(messages));

        var parsed = MetaWebhookParser.Parse(doc.RootElement);

        Assert.Equal(["Confirmar", "Sim", "minha receita", "[audio]"], parsed.Select(m => m.Text));
    }

    [Fact]
    public void DeliveryReceiptsAndForeignPayloadsProduceNoMessages()
    {
        using var receipts = JsonDocument.Parse(
            """{"object":"whatsapp_business_account","entry":[{"changes":[{"value":{"metadata":{"phone_number_id":"109876543210987"},"statuses":[{"id":"x","status":"delivered"}]}}]}]}""");
        using var relay = JsonDocument.Parse("""{"tenantId":"00000000-0000-0000-0000-000000000000","phone":"11988887777","messageText":"oi"}""");

        Assert.Empty(MetaWebhookParser.Parse(receipts.RootElement));
        Assert.True(MetaWebhookParser.IsMetaPayload(receipts.RootElement));
        Assert.False(MetaWebhookParser.IsMetaPayload(relay.RootElement));
        Assert.Empty(MetaWebhookParser.Parse(relay.RootElement));
    }

    [Fact]
    public void SignatureMustMatchTheRawBodyAndTheAppSecret()
    {
        const string body = "{\"object\":\"whatsapp_business_account\"}";
        var header = MetaWebhookSignature.Compute("app-secret", body);

        Assert.True(MetaWebhookSignature.IsValid("app-secret", body, header));
        Assert.True(MetaWebhookSignature.IsValid("app-secret", body, header.ToUpperInvariant().Replace("SHA256=", "sha256=")));
        Assert.False(MetaWebhookSignature.IsValid("other-secret", body, header));
        Assert.False(MetaWebhookSignature.IsValid("app-secret", body + " ", header));
        Assert.False(MetaWebhookSignature.IsValid("app-secret", body, null));
        Assert.False(MetaWebhookSignature.IsValid("app-secret", body, "sha256=zzzz"));
        Assert.False(MetaWebhookSignature.IsValid("app-secret", body, "md5=" + header));
    }

    // ---- inbound into the CRM

    private sealed class DirectSender(M2K.Application.Common.Interfaces.IApplicationDbContext db) : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is ProcessWhatsAppInboundCommand command)
                return (Task<TResponse>)(object)new ProcessWhatsAppInboundCommandHandler(db).Handle(command, cancellationToken);
            throw new NotSupportedException();
        }
        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task WebhookMessagesReachTheTenantOfThatPhoneNumberIdOnly()
    {
        using var db = TestDbContextFactory.Create();
        var clinic = Guid.NewGuid();
        db.Tenants.Add(new Tenant(clinic) { Name = "Clínica", Slug = "clinica", IsActive = true, WhatsappChannel = "meta", MetaPhoneNumberId = PhoneId });
        db.Tenants.Add(new Tenant(Guid.NewGuid()) { Name = "Outra", Slug = "outra", IsActive = true });
        await db.SaveChangesAsync();
        var handler = new ProcessMetaWebhookCommandHandler(db, new DirectSender(db));

        var known = await handler.Handle(new ProcessMetaWebhookCommand(Payload(TextMessage)), CancellationToken.None);
        var unknown = await handler.Handle(new ProcessMetaWebhookCommand(Payload(TextMessage, "999")), CancellationToken.None);
        var broken = await handler.Handle(new ProcessMetaWebhookCommand("not json"), CancellationToken.None);

        Assert.Equal(1, known.Value!.Processed);
        Assert.Equal(1, unknown.Value!.UnknownNumber);
        Assert.Equal(0, unknown.Value.Processed);
        Assert.True(broken.IsFailure);
        var lead = await db.Leads.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(clinic, lead.TenantId);
        var stored = await db.CommunicationMessages.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("Oi, queria agendar", stored.Body);
    }

    [Fact]
    public async Task ARetriedWebhookIsRecordedOnlyOnce()
    {
        using var db = TestDbContextFactory.Create();
        db.Tenants.Add(new Tenant(Guid.NewGuid()) { Name = "Clínica", Slug = "clinica", IsActive = true, WhatsappChannel = "meta", MetaPhoneNumberId = PhoneId });
        await db.SaveChangesAsync();
        var handler = new ProcessMetaWebhookCommandHandler(db, new DirectSender(db));

        await handler.Handle(new ProcessMetaWebhookCommand(Payload(TextMessage)), CancellationToken.None);
        await handler.Handle(new ProcessMetaWebhookCommand(Payload(TextMessage)), CancellationToken.None);

        Assert.Equal(1, await db.CommunicationMessages.IgnoreQueryFilters().CountAsync());
    }

    // ---- quota per band

    [Theory]
    [InlineData(0, 0, 0, 0.00)]
    [InlineData(1000, 1000, 0, 200.00)]
    [InlineData(1800, 1800, 0, 360.00)]
    [InlineData(1801, 1800, 1, 360.35)]
    [InlineData(2000, 1800, 200, 430.00)]
    public void QuotaChargesTheFirstBandThenTheSecond(int used, int tier1, int tier2, double total)
    {
        var result = MessageQuota.Calculate(used, 1800, 0.20m, 0.35m);

        Assert.Equal(tier1, result.Tier1Count);
        Assert.Equal(tier2, result.Tier2Count);
        Assert.Equal((decimal)total, result.Total);
        Assert.Equal(used > 1800, result.InTier2);
        Assert.Equal(Math.Max(0, 1800 - used), result.Tier1Remaining);
    }

    [Fact]
    public void QuotaClampsNegativeInputsAndRoundsToCents()
    {
        var odd = MessageQuota.Calculate(3, 1, 0.3333m, 0.5555m);
        Assert.Equal(0.33m, odd.Tier1Cost);
        Assert.Equal(1.11m, odd.Tier2Cost);

        var negative = MessageQuota.Calculate(-5, -1, -1m, -1m);
        Assert.Equal(0m, negative.Total);
        Assert.Equal(0, negative.Used);
    }

    [Fact]
    public void PeriodUsesBrasiliaTime()
    {
        Assert.Equal("2026-11", MessageQuota.PeriodOf(new DateTimeOffset(2026, 12, 1, 2, 0, 0, TimeSpan.Zero))); // still 30/11 23:00 in Brasília
        Assert.Equal("2026-12", MessageQuota.PeriodOf(new DateTimeOffset(2026, 12, 1, 3, 0, 0, TimeSpan.Zero)));
    }

    // ---- outbound through the Graph API

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }
        public int Calls { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static MetaWhatsAppService Service(M2K.Application.Common.Interfaces.IApplicationDbContext db, StubHandler handler, string? token) =>
        new(db, new StubFactory(handler),
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["WhatsApp:Meta:AccessToken"] = token }).Build(),
            NullLogger<MetaWhatsAppService>.Instance);

    private static async Task<Guid> MetaTenantAsync(M2K.Application.Common.Interfaces.IApplicationDbContext db, string channel = "meta")
    {
        var id = Guid.NewGuid();
        db.Tenants.Add(new Tenant(id) { Name = "Clínica", Slug = "clinica", IsActive = true, WhatsappChannel = channel, MetaPhoneNumberId = PhoneId });
        await db.SaveChangesAsync();
        return id;
    }

    [Fact]
    public async Task SimulationModeDoesNotCallGraphAndIsNotARealSend()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await MetaTenantAsync(db);
        var handler = new StubHandler(HttpStatusCode.OK, """{"messages":[{"id":"wamid.SHOULD_NOT"}]}""");
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["WhatsApp:Meta:AccessToken"] = "EAAG-token",
            ["WhatsApp:Meta:SimulationMode"] = "true",
            ["ASPNETCORE_ENVIRONMENT"] = "Development"
        }).Build();
        var service = new MetaWhatsAppService(db, new StubFactory(handler), config, NullLogger<MetaWhatsAppService>.Instance);

        var result = await service.SendTextAsync(tenantId, "11988887777", "resposta da IA");

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Simulated);
        Assert.StartsWith("sim-", result.Value.MessageId);
        Assert.Equal(0, handler.Calls);
        Assert.Empty(db.TenantMessageUsages.IgnoreQueryFilters());
    }

    [Fact]
    public async Task SimulationModeIsIgnoredInProduction()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await MetaTenantAsync(db);
        var handler = new StubHandler(HttpStatusCode.OK, """{"messages":[{"id":"wamid.OUT"}]}""");
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["WhatsApp:Meta:AccessToken"] = "EAAG-token",
            ["WhatsApp:Meta:SimulationMode"] = "true",
            ["ASPNETCORE_ENVIRONMENT"] = "Production"
        }).Build();
        var service = new MetaWhatsAppService(db, new StubFactory(handler), config, NullLogger<MetaWhatsAppService>.Instance);

        var result = await service.SendTextAsync(tenantId, "11988887777", "oi");

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.Simulated);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task SendsThroughTheGraphApiWithBearerTokenAndCountsTheMessage()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await MetaTenantAsync(db);
        var handler = new StubHandler(HttpStatusCode.OK, """{"messages":[{"id":"wamid.OUT1"}]}""");

        var result = await Service(db, handler, "EAAG-token").SendTextAsync(tenantId, "(11) 98888-7777", "Seu horário está confirmado");

        Assert.True(result.IsSuccess);
        Assert.Equal("wamid.OUT1", result.Value!.MessageId);
        Assert.False(result.Value.Mocked);
        Assert.Equal($"https://graph.facebook.com/v21.0/{PhoneId}/messages", handler.Request!.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.Request.Headers.Authorization!.Scheme);
        Assert.Equal("EAAG-token", handler.Request.Headers.Authorization.Parameter);
        using var sent = JsonDocument.Parse(handler.Body!);
        Assert.Equal("whatsapp", sent.RootElement.GetProperty("messaging_product").GetString());
        Assert.Equal("5511988887777", sent.RootElement.GetProperty("to").GetString());
        Assert.Equal("Seu horário está confirmado", sent.RootElement.GetProperty("text").GetProperty("body").GetString());
        var usage = await db.TenantMessageUsages.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(1, usage.MessageCount);
        Assert.Equal(MessageQuota.PeriodOf(DateTimeOffset.UtcNow), usage.Period);
    }

    [Fact]
    public async Task WithoutATokenItRunsAsASafeMockThatSendsAndCountsNothing()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await MetaTenantAsync(db);
        var handler = new StubHandler(HttpStatusCode.OK, "{}");

        var result = await Service(db, handler, null).SendTextAsync(tenantId, "11988887777", "oi");

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Mocked);
        Assert.Equal(0, handler.Calls);
        Assert.Empty(db.TenantMessageUsages.IgnoreQueryFilters());
    }

    [Fact]
    public async Task MetaRefusalsAndInactiveChannelsAreReportedWithoutCharging()
    {
        using var db = TestDbContextFactory.Create();
        var meta = await MetaTenantAsync(db);
        var evolution = Guid.NewGuid();
        db.Tenants.Add(new Tenant(evolution) { Name = "QR", Slug = "qr", IsActive = true });
        await db.SaveChangesAsync();
        var refused = new StubHandler(HttpStatusCode.BadRequest, """{"error":{"message":"Recipient phone number not in allowed list","code":131030}}""");

        var failed = await Service(db, refused, "tok").SendTextAsync(meta, "11988887777", "oi");
        var wrongChannel = await Service(db, refused, "tok").SendTextAsync(evolution, "11988887777", "oi");
        var badPhone = await Service(db, refused, "tok").SendTextAsync(meta, "abc", "oi");

        Assert.True(failed.IsFailure);
        Assert.Contains("allowed list", failed.Error!.Message);
        Assert.True(wrongChannel.IsFailure);
        Assert.True(badPhone.IsFailure);
        Assert.Equal(1, refused.Calls);
        Assert.Empty(db.TenantMessageUsages.IgnoreQueryFilters());
    }

    // ---- admin policy and consumption

    [Fact]
    public async Task AdminPolicyIsValidatedStoredAndShownWithTheMonthsConsumption()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await MetaTenantAsync(db, "evolution");
        var update = new UpdateTenantMessagingCommandHandler(db);

        var bad = await update.Handle(new UpdateTenantMessagingCommand(tenantId, "whatsapp-web", null, 1800, 0.2m, 0.35m), CancellationToken.None);
        var noId = await update.Handle(new UpdateTenantMessagingCommand(tenantId, "meta", null, 1800, 0.2m, 0.35m), CancellationToken.None);
        var inverted = await update.Handle(new UpdateTenantMessagingCommand(tenantId, "meta", PhoneId, 1800, 0.40m, 0.35m), CancellationToken.None);
        var ok = await update.Handle(new UpdateTenantMessagingCommand(tenantId, "meta", PhoneId, 1000, 0.25m, 0.40m), CancellationToken.None);
        db.TenantMessageUsages.Add(UsageRow(tenantId, 1200));
        await db.SaveChangesAsync();
        var overview = await new GetTenantMessagingQueryHandler(db).Handle(new GetTenantMessagingQuery(tenantId), CancellationToken.None);

        Assert.True(bad.IsFailure && noId.IsFailure && inverted.IsFailure);
        Assert.True(ok.IsSuccess);
        Assert.Equal("meta", overview.Value!.Channel);
        Assert.Equal(1000, overview.Value.Tier1Limit);
        Assert.Equal(1200, overview.Value.Usage.Used);
        Assert.Equal(200, overview.Value.Usage.Tier2Count);
        Assert.Equal(250m + 80m, overview.Value.Usage.Total);
    }

    [Fact]
    public async Task APhoneNumberIdBelongsToOneCompany()
    {
        using var db = TestDbContextFactory.Create();
        await MetaTenantAsync(db);
        var other = Guid.NewGuid();
        db.Tenants.Add(new Tenant(other) { Name = "Outra", Slug = "outra", IsActive = true });
        await db.SaveChangesAsync();

        var clash = await new UpdateTenantMessagingCommandHandler(db)
            .Handle(new UpdateTenantMessagingCommand(other, "meta", PhoneId, 1800, 0.2m, 0.35m), CancellationToken.None);

        Assert.True(clash.IsFailure);
    }

    private static TenantMessageUsage UsageRow(Guid tenantId, int count)
    {
        var row = new TenantMessageUsage(tenantId, MessageQuota.PeriodOf(DateTimeOffset.UtcNow));
        row.Add(count);
        return row;
    }

    // ---- exchange rate

    [Fact]
    public void ParsesTheAwesomeApiQuote()
    {
        using var doc = JsonDocument.Parse("""{"USDBRL":{"bid":"5.4321","ask":"5.4331","timestamp":"1762700000"}}""");

        var quote = AwesomeApiFxRateService.Parse(doc.RootElement);

        Assert.NotNull(quote);
        Assert.Equal(5.4321m, quote!.Bid);
        Assert.Equal(5.4331m, quote.Ask);
        Assert.Equal("AwesomeAPI", quote.Source);
        using var broken = JsonDocument.Parse("""{"USDBRL":{"bid":"abc"}}""");
        Assert.Null(AwesomeApiFxRateService.Parse(broken.RootElement));
        using var other = JsonDocument.Parse("""{"EURBRL":{}}""");
        Assert.Null(AwesomeApiFxRateService.Parse(other.RootElement));
    }
}
