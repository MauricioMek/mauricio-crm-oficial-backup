using System.Net;
using System.Text;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Messaging;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Infrastructure.WhatsApp;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace M2K.UnitTests.Features.Messaging;

public class MetaWhatsAppServiceSimulationTests
{
    private const string PhoneId = "109876543210";

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"messages":[{"id":"wamid.REAL_OUT"}]}""", Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static async Task<Guid> CreateTenantAsync(IApplicationDbContext db, string channel = "meta")
    {
        var id = Guid.NewGuid();
        db.Tenants.Add(new Tenant(id)
        {
            Name = "Empresa Teste",
            Slug = "empresa-teste",
            IsActive = true,
            WhatsappChannel = channel,
            MetaPhoneNumberId = PhoneId
        });
        await db.SaveChangesAsync();
        return id;
    }

    private static MetaWhatsAppService CreateService(
        IApplicationDbContext db,
        HttpMessageHandler handler,
        bool simulationMode,
        string environment = "Development",
        string? token = "EAAG-test-token")
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["WhatsApp:Meta:AccessToken"] = token,
            ["WhatsApp:Meta:SimulationMode"] = simulationMode ? "true" : "false",
            ["ASPNETCORE_ENVIRONMENT"] = environment
        }).Build();

        return new MetaWhatsAppService(db, new StubFactory(handler), config, NullLogger<MetaWhatsAppService>.Instance);
    }

    [Fact]
    public async Task WhenSimulationModeIsOn_DoesNotCallGraphApi_AndStoresSimulatedMessageInDb()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await CreateTenantAsync(db);
        var handler = new RecordingHandler();
        var service = CreateService(db, handler, simulationMode: true, environment: "Development");

        var responseText = "Olá! Como posso ajudar você hoje?";
        var result = await service.SendTextAsync(tenantId, "11988887777", responseText);

        // 1. Success with simulation metadata
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value.Simulated);
        Assert.True(result.Value.Mocked);
        Assert.StartsWith("sim-", result.Value.MessageId);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal(responseText, result.Value.SimulatedResponse);
        Assert.NotNull(result.Value.SimulatedAtUtc);

        // 2. Graph API must NOT be called
        Assert.Equal(0, handler.Calls);

        // 3. Message persisted in CRM CommunicationMessages with Simulated status, NOT Sent or Delivered
        var stored = await db.CommunicationMessages.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(tenantId, stored.TenantId);
        Assert.Equal(CommunicationChannel.WhatsApp, stored.Channel);
        Assert.Equal(MessageDirection.Outbound, stored.Direction);
        Assert.Equal(MessageDeliveryStatus.Simulated, stored.Status);
        Assert.NotEqual(MessageDeliveryStatus.Sent, stored.Status);
        Assert.NotEqual(MessageDeliveryStatus.Delivered, stored.Status);
        Assert.Contains("[SIMULAÇÃO]", stored.Subject);
        Assert.Equal(responseText, stored.Body);

        // 4. Quota must NOT be charged
        Assert.Empty(db.TenantMessageUsages.IgnoreQueryFilters());
    }

    [Fact]
    public async Task WhenSimulationModeIsOff_CallsGraphApiWithBearerToken()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await CreateTenantAsync(db);
        var handler = new RecordingHandler();
        var service = CreateService(db, handler, simulationMode: false, environment: "Development");

        var result = await service.SendTextAsync(tenantId, "11988887777", "Mensagem real");

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.Simulated);
        Assert.Equal(1, handler.Calls);
        Assert.Equal($"https://graph.facebook.com/v21.0/{PhoneId}/messages", handler.Request!.RequestUri!.ToString());

        // Message usage quota recorded
        var usage = await db.TenantMessageUsages.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(1, usage.MessageCount);
    }

    [Fact]
    public async Task WhenInProduction_SimulationModeIsForcedOffForSafety()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await CreateTenantAsync(db);
        var handler = new RecordingHandler();
        // Even if config says SimulationMode: true, Production environment overrides it
        var service = CreateService(db, handler, simulationMode: true, environment: "Production");

        var result = await service.SendTextAsync(tenantId, "11988887777", "Mensagem em prod");

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.Simulated);
        Assert.Equal(1, handler.Calls); // Called Graph API
    }

    [Fact]
    public async Task RejectsInvalidPhone_BeforeCallingApiOrSimulating()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await CreateTenantAsync(db);
        var handler = new RecordingHandler();
        var service = CreateService(db, handler, simulationMode: true);

        var result = await service.SendTextAsync(tenantId, "telefone_invalido", "Texto");

        Assert.False(result.IsSuccess);
        Assert.Equal("Telefone do WhatsApp inválido.", result.Error!.Message);
        Assert.Equal(0, handler.Calls);
        Assert.Empty(db.CommunicationMessages.IgnoreQueryFilters());
    }

    [Fact]
    public async Task RejectsTenantWithoutMetaChannel()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await CreateTenantAsync(db, channel: "evolution");
        var handler = new RecordingHandler();
        var service = CreateService(db, handler, simulationMode: true);

        var result = await service.SendTextAsync(tenantId, "11988887777", "Texto");

        Assert.False(result.IsSuccess);
        Assert.Equal("O canal Meta não está ativo para esta empresa.", result.Error!.Message);
        Assert.Equal(0, handler.Calls);
    }

    private sealed class StubSender(object response) : MediatR.ISender
    {
        public Task<TResponse> Send<TResponse>(MediatR.IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
            Task.FromResult((TResponse)response);

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : MediatR.IRequest =>
            Task.CompletedTask;

        public Task<object?> Send(object request, CancellationToken cancellationToken = default) =>
            Task.FromResult<object?>(response);

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(MediatR.IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    [Fact]
    public async Task DispatchAiReply_InSimulationMode_EndToEnd_GeneratesAiReplyAndStoresAsSimulated()
    {
        using var db = TestDbContextFactory.Create();
        var tenantId = await CreateTenantAsync(db, channel: "meta");

        // Enable AI for tenant
        var tenant = await db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Id == tenantId);
        tenant.WhatsappAiEnabled = true;
        tenant.Plan = PlanTier.Professional;
        tenant.WhatsappAiInstructions = "Seja muito educado e atencioso.";
        await db.SaveChangesAsync();

        var handler = new RecordingHandler();
        var metaService = CreateService(db, handler, simulationMode: true, environment: "Development");
        var aiService = new M2K.Infrastructure.Ai.CrmAiService();

        var assistantContext = Foundation.Core.Models.OperationResult<M2K.Application.Features.Webhooks.WhatsApp.WhatsAppAssistantContextDto>.Success(
            new M2K.Application.Features.Webhooks.WhatsApp.WhatsAppAssistantContextDto(
                ReplyAllowed: true,
                WithinServiceWindow: true,
                CannedReply: null,
                Estimates: new(null, null),
                Freight: null,
                SystemPrompt: "Você é o atendente digital da empresa.",
                FallbackMessage: "Não consegui consultar isso agora.",
                RecentTurns: Array.Empty<M2K.Application.Features.Webhooks.WhatsApp.WhatsAppAssistantTurnDto>(),
                CatalogUrl: "https://m2k.com/catalogo"));

        var stubSender = new StubSender(assistantContext);

        var dispatchHandler = new M2K.Application.Features.Webhooks.WhatsApp.DispatchWhatsAppAiReplyCommandHandler(
            db, stubSender, aiService, metaService);

        var result = await dispatchHandler.Handle(
            new M2K.Application.Features.Webhooks.WhatsApp.DispatchWhatsAppAiReplyCommand(tenantId, "11988887777", "Olá, quanto custa o corte?"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, handler.Calls); // Zero calls to Graph API!

        // Message must be stored in database as simulated
        var stored = await db.CommunicationMessages.IgnoreQueryFilters()
            .Where(m => m.TenantId == tenantId && m.Direction == MessageDirection.Outbound)
            .SingleAsync();

        Assert.Equal(MessageDeliveryStatus.Simulated, stored.Status);
        Assert.Contains("[SIMULAÇÃO]", stored.Subject);
        Assert.Contains("Oi! Recebi sua mensagem", stored.Body);
    }
}
