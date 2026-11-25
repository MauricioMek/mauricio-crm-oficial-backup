using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Opportunities.Commands.CreateOpportunity;
using M2K.Application.Features.Pipelines.Commands.CreatePipeline;
using M2K.Application.Features.Products.Commands.CreateProduct;
using M2K.Domain.Enums;
using M2K_n8n_Saas.Controllers.Crm;
using Xunit;

namespace M2K.IntegrationTests;

public class ProductsEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task ProductsAndOpportunityItems_FullLifecycle_WorksEndToEnd()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Product
        var prodCmd = new CreateProductCommand(
            "M2K SaaS Scale",
            "M2K-SCALE-" + Guid.NewGuid().ToString("N")[..6],
            "Software",
            ProductType.Subscription,
            2500m,
            "BRL",
            "monthly",
            "25 users scale license");

        var prodResp = await client.PostAsJsonAsync("/api/crm/products", prodCmd);
        Assert.Equal(HttpStatusCode.OK, prodResp.StatusCode);
        var prodJson = await prodResp.Content.ReadFromJsonAsync<JsonElement>();
        var prodId = Guid.Parse(prodJson.GetProperty("id").GetString()!);

        // 2. Query Products
        var listResp = await client.GetAsync("/api/crm/products");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetProperty("totalCount").GetInt32() > 0);

        // 3. Create Pipeline & Opportunity
        var pipeCmd = new CreatePipelineCommand("Sales Flow " + Guid.NewGuid().ToString("N")[..4], new List<string> { "Discovery", "Won" });
        var pipeResp = await client.PostAsJsonAsync("/api/crm/pipelines", pipeCmd);
        var pipeId = Guid.Parse((await pipeResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        var pipeDetailResp = await client.GetAsync($"/api/crm/pipelines/{pipeId}");
        var stages = (await pipeDetailResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var stageId = Guid.Parse(stages[0].GetProperty("id").GetString()!);

        var oppCmd = new CreateOpportunityCommand("Deal Alpha", 10000m, "BRL", pipeId, stageId);
        var oppResp = await client.PostAsJsonAsync("/api/crm/opportunities", oppCmd);
        var oppId = Guid.Parse((await oppResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 4. Attach Product to Opportunity
        var addItemBody = new AddOpportunityProductDto(prodId, 2m, 2500m, "Two units");
        var addResp = await client.PostAsJsonAsync($"/api/crm/opportunities/{oppId}/products", addItemBody);
        Assert.Equal(HttpStatusCode.OK, addResp.StatusCode);
        var itemId = Guid.Parse((await addResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 5. Query Opportunity Products
        var oppProdsResp = await client.GetAsync($"/api/crm/opportunities/{oppId}/products");
        Assert.Equal(HttpStatusCode.OK, oppProdsResp.StatusCode);
        var itemsJson = await oppProdsResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(itemsJson.GetArrayLength() >= 1);

        // 6. Remove Item
        var remResp = await client.DeleteAsync($"/api/crm/opportunities/{oppId}/products/{itemId}");
        Assert.Equal(HttpStatusCode.OK, remResp.StatusCode);
    }

    [Fact]
    public async Task Products_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        var prodCmd = new CreateProductCommand(
            "Private Service",
            "PRV-" + Guid.NewGuid().ToString("N")[..6],
            "Consulting",
            ProductType.Service,
            5000m);

        var createResp = await clientAlpha.PostAsJsonAsync("/api/crm/products", prodCmd);
        var prodId = Guid.Parse((await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // Tenant Beta tries to access
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var getResp = await clientBeta.GetAsync($"/api/crm/products/{prodId}");
        Assert.Equal(HttpStatusCode.NotFound, getResp.StatusCode);
    }
}
