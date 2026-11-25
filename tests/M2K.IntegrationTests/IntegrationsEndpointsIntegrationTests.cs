using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Integrations.Commands.CreateIntegrationConnection;
using M2K.Application.Features.Integrations.Commands.UpdateIntegrationConnection;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.IntegrationTests;

public class IntegrationsEndpointsIntegrationTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> GetTokenAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        return payload.GetProperty("token").GetString()!;
    }

    [Fact]
    public async Task Integrations_CrudAndTokenRegeneration_WorksAcrossEndpoints()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Connection
        var createCmd = new CreateIntegrationConnectionCommand(
            "Primary n8n Webhook",
            IntegrationProvider.N8n,
            "https://n8n.mycompany.com",
            "test_secret_abc123",
            "{\"timeout\": 30}");

        var createResp = await client.PostAsJsonAsync("/api/crm/integrations", createCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var connectionId = Guid.Parse(createJson.GetProperty("id").GetString()!);
        var webhookToken = createJson.GetProperty("webhookToken").GetString()!;
        Assert.NotNull(webhookToken);

        // 2. Query Connections
        var listResp = await client.GetAsync("/api/crm/integrations");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetArrayLength() > 0);

        // 3. Get By ID
        var getResp = await client.GetAsync($"/api/crm/integrations/{connectionId}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
        var getJson = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Primary n8n Webhook", getJson.GetProperty("name").GetString());

        // 4. Update Connection
        var updateCmd = new UpdateIntegrationConnectionCommand(
            connectionId,
            "Updated n8n Webhook",
            "https://n8n-updated.mycompany.com",
            "new_secret",
            "{\"timeout\": 60}",
            IntegrationStatus.Active);

        var updateResp = await client.PutAsJsonAsync($"/api/crm/integrations/{connectionId}", updateCmd);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        // 5. Regenerate Token
        var regenResp = await client.PostAsync($"/api/crm/integrations/{connectionId}/regenerate-token", null);
        Assert.Equal(HttpStatusCode.OK, regenResp.StatusCode);
        var regenJson = await regenResp.Content.ReadFromJsonAsync<JsonElement>();
        var newToken = regenJson.GetProperty("webhookToken").GetString()!;
        Assert.NotEqual(webhookToken, newToken);

        // 6. Delete Connection
        var deleteResp = await client.DeleteAsync($"/api/crm/integrations/{connectionId}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);
    }

    [Fact]
    public async Task PublicWebhooks_ReceiveAndIngestLead_WorksSuccessfully()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Connection for Webhook
        var createCmd = new CreateIntegrationConnectionCommand(
            "Evolution WhatsApp Ingest",
            IntegrationProvider.EvolutionApi);

        var createResp = await client.PostAsJsonAsync("/api/crm/integrations", createCmd);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var webhookToken = createJson.GetProperty("webhookToken").GetString()!;

        // 2. Post to Public Webhook endpoint anonymously
        var anonymousClient = factory.CreateClient();
        var payload = new
        {
            name = "Inbound Webhook Lead",
            email = "inbound.webhook@lead.com",
            phone = "+5511977778888",
            company = "Acme Corp"
        };

        var webhookResp = await anonymousClient.PostAsJsonAsync(
            $"/api/public/webhooks/{webhookToken}?eventType=contact.created",
            payload);

        Assert.Equal(HttpStatusCode.OK, webhookResp.StatusCode);
        var webhookResult = await webhookResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(webhookResult.GetProperty("success").GetBoolean());
        Assert.NotNull(webhookResult.GetProperty("logId").GetString());

        // 3. Verify Lead was created in Alpha's tenant
        var leadsResp = await client.GetAsync("/api/crm/leads?searchTerm=Inbound Webhook Lead");
        Assert.Equal(HttpStatusCode.OK, leadsResp.StatusCode);
        var leadsJson = await leadsResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(leadsJson.GetProperty("totalCount").GetInt32() > 0);
    }

    [Fact]
    public async Task Integrations_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        // Alpha creates integration
        var createCmd = new CreateIntegrationConnectionCommand("Alpha Secret Integration", IntegrationProvider.Zapier);
        var createResp = await clientAlpha.PostAsJsonAsync("/api/crm/integrations", createCmd);
        var connectionId = Guid.Parse((await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // Beta accesses integration
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var getResp = await clientBeta.GetAsync($"/api/crm/integrations/{connectionId}");
        Assert.Equal(HttpStatusCode.NotFound, getResp.StatusCode);

        var deleteResp = await clientBeta.DeleteAsync($"/api/crm/integrations/{connectionId}");
        Assert.Equal(HttpStatusCode.NotFound, deleteResp.StatusCode);
    }
}
