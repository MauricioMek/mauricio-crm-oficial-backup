using System.Net;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using M2K.Infrastructure.WhatsApp;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.Extensions.Configuration;

namespace M2K.UnitTests.Infrastructure;

public class WhatsAppConnectionLifecycleTests
{
    [Fact]
    public async Task GetStatus_ReturnsTheQrThatEvolutionRotates()
    {
        var tenantId = Guid.NewGuid();
        var db = TestDbContextFactory.Create(new Common.TestBuilders.TestTenantContext().AsOwner(tenantId));
        db.Tenants.Add(new Tenant(tenantId) { Name = "Clínica Vida", Slug = "clinica-vida-saude", IsActive = true });
        await db.SaveChangesAsync();

        var handler = new RotatingQrHandler("first-code", "second-code");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Evolution:BaseUrl"] = "http://evolution.test",
            ["Evolution:ApiKey"] = "test-key"
        }).Build();
        var service = new EvolutionWhatsAppConnectionService(new SingleHandlerFactory(handler), db, new Common.TestBuilders.TestTenantContext().AsOwner(tenantId), configuration);

        var first = await service.GetStatusAsync(CancellationToken.None);
        var second = await service.GetStatusAsync(CancellationToken.None);

        Assert.Equal("data:image/png;base64,first-code", first.QrCodeBase64);
        Assert.Equal("data:image/png;base64,second-code", second.QrCodeBase64);
        Assert.False(first.IsConnected);
        Assert.Equal(2, handler.ConnectCalls);
    }

    private sealed class RotatingQrHandler(string first, string second) : HttpMessageHandler
    {
        private int _connects;
        public int ConnectCalls => _connects;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? "";
            if (path.Contains("connectionState", StringComparison.Ordinal))
                return Task.FromResult(Json("{\"instance\":{\"state\":\"connecting\"}}"));
            if (path.Contains("/connect/", StringComparison.Ordinal))
            {
                var code = Interlocked.Increment(ref _connects) == 1 ? first : second;
                return Task.FromResult(Json($"{{\"qrcode\":{{\"base64\":\"{code}\"}}}}"));
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static HttpResponseMessage Json(string body) =>
            new(HttpStatusCode.OK) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };
    }

    private sealed class SingleHandlerFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
}
