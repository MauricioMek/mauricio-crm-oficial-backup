using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Contacts.Commands.CreateContact;
using M2K.Application.Features.Organizations.Commands.CreateOrganization;
using M2K.Infrastructure.Persistence;
using M2K_n8n_Saas.Controllers.Crm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace M2K.IntegrationTests;

public class ContactEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task CreateContact_WithoutAuth_Returns401()
    {
        var cmd = new CreateContactCommand("Jane Doe", "jane@example.com", "12345");
        var resp = await _client.PostAsJsonAsync("/api/crm/contacts", cmd);
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task CreateContact_WithoutPermission_Returns403()
    {
        var token = await GetTokenAsync("billing@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var cmd = new CreateContactCommand("Jane Doe", "jane@example.com", "12345");
        var resp = await client.PostAsJsonAsync("/api/crm/contacts", cmd);
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task CreateContact_WithValidData_Returns201AndId()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var cmd = new CreateContactCommand("Carlos Mendes", "carlos@mendes.com", "11988887777");
        var resp = await client.PostAsJsonAsync("/api/crm/contacts", cmd);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var payload = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(payload.TryGetProperty("id", out var idProp));
        Assert.True(Guid.TryParse(idProp.GetString(), out var id));
        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public async Task UpdateContact_WhenValid_Returns200()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create
        var createCmd = new CreateContactCommand("Original Name", "orig@test.com", "111");
        var createResp = await client.PostAsJsonAsync("/api/crm/contacts", createCmd);
        var createPayload = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var contactId = createPayload.GetProperty("id").GetString()!;

        // 2. Update
        var updateBody = new UpdateContactBody("Updated Name", "updated@test.com", "222", null);
        var updateResp = await client.PutAsJsonAsync($"/api/crm/contacts/{contactId}", updateBody);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        // 3. Verify
        var getResp = await client.GetAsync($"/api/crm/contacts/{contactId}");
        var getPayload = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated Name", getPayload.GetProperty("name").GetString());
        Assert.Equal("updated@test.com", getPayload.GetProperty("email").GetString());
    }

    [Fact]
    public async Task CrossTenant_ContactInTenantA_CannotBeAccessedByTenantB()
    {
        var tokenA = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var createCmd = new CreateContactCommand("Tenant A Contact", "alpha@contact.com", "123");
        var createResp = await clientA.PostAsJsonAsync("/api/crm/contacts", createCmd);
        var createPayload = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var contactId = createPayload.GetProperty("id").GetString()!;

        var tokenB = await GetTokenAsync("user@beta.com", "Password123");
        var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var respB = await clientB.GetAsync($"/api/crm/contacts/{contactId}");
        Assert.Equal(HttpStatusCode.NotFound, respB.StatusCode);
    }
}
