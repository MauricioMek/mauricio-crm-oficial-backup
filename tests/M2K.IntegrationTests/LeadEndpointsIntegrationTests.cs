using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Leads.Commands.CreateLead;
using M2K.Domain.Entities;
using M2K.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace M2K.IntegrationTests;

public class LeadEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task CreateLead_WithoutAuth_Returns401()
    {
        var command = new CreateLeadCommand("New Lead", "lead@test.com", "12345", "Acme Corp");
        var response = await _client.PostAsJsonAsync("/api/crm/leads", command);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateLead_WithoutPermission_Returns403()
    {
        var token = await GetTokenAsync("billing@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var command = new CreateLeadCommand("New Lead", "lead@test.com", "12345", "Acme Corp");
        var response = await client.PostAsJsonAsync("/api/crm/leads", command);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateLead_WithInvalidData_Returns400()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Name is empty
        var command = new CreateLeadCommand("", "lead@test.com", "12345", "Acme Corp");
        var response = await client.PostAsJsonAsync("/api/crm/leads", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateLead_WithValidData_Returns201AndId()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var command = new CreateLeadCommand("Dr. João Silva", "joao@silva.com", "1199999999", "Silva Saúde");
        var response = await client.PostAsJsonAsync("/api/crm/leads", command);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(payload.TryGetProperty("id", out var idProp));
        Assert.True(Guid.TryParse(idProp.GetString(), out var leadId));
        Assert.NotEqual(Guid.Empty, leadId);
    }

    [Fact]
    public async Task GetLeadById_WhenExistsInCurrentTenant_Returns200()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create lead
        var createCmd = new CreateLeadCommand("Lead For Get", "get@lead.com", null, null);
        var createResp = await client.PostAsJsonAsync("/api/crm/leads", createCmd);
        var createPayload = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var leadId = createPayload.GetProperty("id").GetString()!;

        // 2. Query lead
        var response = await client.GetAsync($"/api/crm/leads/{leadId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var getPayload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Lead For Get", getPayload.GetProperty("name").GetString());
        Assert.Equal("get@lead.com", getPayload.GetProperty("email").GetString());
    }

    [Fact]
    public async Task GetLeadById_WhenNotFound_Returns404()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var randomId = Guid.NewGuid();
        var response = await client.GetAsync($"/api/crm/leads/{randomId}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetLeadsPaged_ReturnsPaginatedResults()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create 2 leads
        await client.PostAsJsonAsync("/api/crm/leads", new CreateLeadCommand("Paged Lead 1", "p1@lead.com"));
        await client.PostAsJsonAsync("/api/crm/leads", new CreateLeadCommand("Paged Lead 2", "p2@lead.com"));

        var response = await client.GetAsync("/api/crm/leads?pageNumber=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(payload.TryGetProperty("items", out var itemsProp));
        Assert.True(itemsProp.GetArrayLength() >= 2);
    }

    [Fact]
    public async Task QualifyLead_WhenValid_Returns200()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createCmd = new CreateLeadCommand("Lead To Qualify", "qualify@lead.com");
        var createResp = await client.PostAsJsonAsync("/api/crm/leads", createCmd);
        var createPayload = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var leadId = createPayload.GetProperty("id").GetString()!;

        var response = await client.PutAsync($"/api/crm/leads/{leadId}/qualify", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TenantIsolation_LeadCreatedInTenantA_CannotBeReadByTenantB()
    {
        // 1. Create lead under Tenant A
        var tokenA = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var createCmd = new CreateLeadCommand("Secret Alpha Lead", "secret@alpha.com");
        var createResp = await clientA.PostAsJsonAsync("/api/crm/leads", createCmd);
        var createPayload = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var leadId = createPayload.GetProperty("id").GetString()!;

        // 2. Attempt to read lead under Tenant B
        var tokenB = await GetTokenAsync("user@beta.com", "Password123");
        var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var responseB = await clientB.GetAsync($"/api/crm/leads/{leadId}");

        // Due to global query filter for TenantId, the lead doesn't exist for Tenant B -> 404
        Assert.Equal(HttpStatusCode.NotFound, responseB.StatusCode);
    }

    [Fact]
    public async Task TenantIsolation_PersistedLeadAlwaysBelongsToCurrentTenant()
    {
        var tokenA = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var createCmd = new CreateLeadCommand("Direct Lead Check", "direct@check.com");
        var createResp = await clientA.PostAsJsonAsync("/api/crm/leads", createCmd);
        var createPayload = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var leadId = Guid.Parse(createPayload.GetProperty("id").GetString()!);

        // Verify direct database entity
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var entity = db.Leads.IgnoreQueryFilters().FirstOrDefault(l => l.Id == leadId);

        Assert.NotNull(entity);
        Assert.Equal(TestWebApplicationFactory.ValidTenantId, entity.TenantId);
    }

    [Fact]
    public async Task CreateLead_WithoutOrganization_AndWithSource_PersistsSuccessfully()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var command = new CreateLeadCommand("Lead Sem Empresa", "semempresa@test.com", "11988887777", null);
        var response = await client.PostAsJsonAsync("/api/crm/leads", command);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var leadId = payload.GetProperty("id").GetString()!;

        var getResp = await client.GetAsync($"/api/crm/leads/{leadId}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var getPayload = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Lead Sem Empresa", getPayload.GetProperty("name").GetString());
        Assert.True(!getPayload.TryGetProperty("companyName", out var comp) || comp.ValueKind == JsonValueKind.Null || string.IsNullOrEmpty(comp.GetString()));
    }
}
