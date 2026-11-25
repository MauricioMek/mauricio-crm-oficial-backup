using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Organizations.Commands.CreateOrganization;
using M2K_n8n_Saas.Controllers.Crm;
using Xunit;

namespace M2K.IntegrationTests;

public class OrganizationEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task CreateOrganization_WithoutTaxDocuments_Returns201()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Does NOT provide CNPJ/CPF/RUC - must succeed
        var cmd = new CreateOrganizationCommand("Hospital Santa Clara", "Healthcare", "https://santaclara.med.br");
        var resp = await client.PostAsJsonAsync("/api/crm/organizations", cmd);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var payload = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(payload.TryGetProperty("id", out var idProp));
        Assert.True(Guid.TryParse(idProp.GetString(), out var id));
        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public async Task UpdateOrganization_WhenValid_Returns200()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createCmd = new CreateOrganizationCommand("Original Org", "Tech", "https://orig.com");
        var createResp = await client.PostAsJsonAsync("/api/crm/organizations", createCmd);
        var createPayload = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var orgId = createPayload.GetProperty("id").GetString()!;

        var updateBody = new UpdateOrganizationBody("Updated Org", "Fintech", "https://updated.com");
        var updateResp = await client.PutAsJsonAsync($"/api/crm/organizations/{orgId}", updateBody);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var getResp = await client.GetAsync($"/api/crm/organizations/{orgId}");
        var getPayload = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated Org", getPayload.GetProperty("name").GetString());
        Assert.Equal("Fintech", getPayload.GetProperty("industry").GetString());
    }

    [Fact]
    public async Task CrossTenant_OrganizationInTenantA_CannotBeAccessedByTenantB()
    {
        var tokenA = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var createCmd = new CreateOrganizationCommand("Alpha Exclusive Hospital", "Health", null);
        var createResp = await clientA.PostAsJsonAsync("/api/crm/organizations", createCmd);
        var createPayload = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var orgId = createPayload.GetProperty("id").GetString()!;

        var tokenB = await GetTokenAsync("user@beta.com", "Password123");
        var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var respB = await clientB.GetAsync($"/api/crm/organizations/{orgId}");
        Assert.Equal(HttpStatusCode.NotFound, respB.StatusCode);
    }
}
