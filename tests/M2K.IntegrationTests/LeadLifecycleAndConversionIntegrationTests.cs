using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Leads.Commands.CreateLead;
using M2K.Application.Features.Pipelines.Commands.CreatePipeline;
using M2K.Infrastructure.Persistence;
using M2K_n8n_Saas.Controllers.Crm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace M2K.IntegrationTests;

public class LeadLifecycleAndConversionIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task UpdateLead_WhenValid_Returns200()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createCmd = new CreateLeadCommand("Lead Before Update", "before@test.com", "111", "Old Corp");
        var createResp = await client.PostAsJsonAsync("/api/crm/leads", createCmd);
        var leadId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var updateBody = new UpdateLeadBody("Lead After Update", "after@test.com", "222", "New Corp", "Updated note");
        var updateResp = await client.PutAsJsonAsync($"/api/crm/leads/{leadId}", updateBody);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var getResp = await client.GetAsync($"/api/crm/leads/{leadId}");
        var getPayload = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Lead After Update", getPayload.GetProperty("name").GetString());
        Assert.Equal("after@test.com", getPayload.GetProperty("email").GetString());
    }

    [Fact]
    public async Task DisqualifyLead_WhenValid_MarksStatusLost()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createCmd = new CreateLeadCommand("Lead To Disqualify", "disq@test.com");
        var createResp = await client.PostAsJsonAsync("/api/crm/leads", createCmd);
        var leadId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var disqResp = await client.PutAsJsonAsync($"/api/crm/leads/{leadId}/disqualify", new DisqualifyLeadBody("Budget incompatible"));
        Assert.Equal(HttpStatusCode.OK, disqResp.StatusCode);

        var getResp = await client.GetAsync($"/api/crm/leads/{leadId}");
        var getPayload = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        var statusProp = getPayload.GetProperty("status");
        var statusStr = statusProp.ValueKind == JsonValueKind.String ? statusProp.GetString() : ((M2K.Domain.Enums.LeadStatus)statusProp.GetInt32()).ToString();
        Assert.Equal("Lost", statusStr);
    }

    [Fact]
    public async Task ConvertLead_AtomicallyCoordinatesContactOrganizationOpportunityAndStatusConverted()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Setup Pipeline
        var pipeResp = await client.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand(
            "Conversion Pipeline", new List<string> { "Discovery", "Qualified", "Closing" }));
        var pipeId = (await pipeResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var getPipe = await client.GetAsync($"/api/crm/pipelines/{pipeId}");
        var stages = (await getPipe.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var stageId = Guid.Parse(stages[0].GetProperty("id").GetString()!);

        // 2. Create Lead
        var leadCmd = new CreateLeadCommand("Dra. Beatriz Santos", "beatriz@santossaude.com.br", "11987654321", "Santos Medicina Especializada");
        var leadResp = await client.PostAsJsonAsync("/api/crm/leads", leadCmd);
        var leadId = Guid.Parse((await leadResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 3. Convert Lead
        var convertBody = new ConvertLeadBody(
            PipelineId: Guid.Parse(pipeId),
            PipelineStageId: stageId,
            CreateContact: true,
            ExistingContactId: null,
            ExistingOrganizationId: null,
            OrganizationName: "Santos Medicina Especializada",
            OpportunityName: "Contrato SaaS Anual Santos",
            OpportunityAmount: 36000m,
            OpportunityCurrency: "BRL");

        var convertResp = await client.PostAsJsonAsync($"/api/crm/leads/{leadId}/convert", convertBody);
        var convertRespBody = await convertResp.Content.ReadAsStringAsync();
        Assert.True(convertResp.IsSuccessStatusCode, $"Status: {convertResp.StatusCode}, Body: {convertRespBody}");

        var convertResult = await convertResp.Content.ReadFromJsonAsync<JsonElement>();
        var contactId = Guid.Parse(convertResult.GetProperty("contactId").GetString()!);
        var organizationId = Guid.Parse(convertResult.GetProperty("organizationId").GetString()!);
        var opportunityId = Guid.Parse(convertResult.GetProperty("opportunityId").GetString()!);

        Assert.NotEqual(Guid.Empty, contactId);
        Assert.NotEqual(Guid.Empty, organizationId);
        Assert.NotEqual(Guid.Empty, opportunityId);

        // 4. Verify in database that all entities belong to Tenant A and are properly linked
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var convertedLead = db.Leads.IgnoreQueryFilters().FirstOrDefault(l => l.Id == leadId);
        Assert.NotNull(convertedLead);
        Assert.Equal(M2K.Domain.Enums.LeadStatus.Converted, convertedLead.Status);
        Assert.Equal(TestWebApplicationFactory.ValidTenantId, convertedLead.TenantId);

        var contact = db.Contacts.IgnoreQueryFilters().FirstOrDefault(c => c.Id == contactId);
        Assert.NotNull(contact);
        Assert.Equal("Dra. Beatriz Santos", contact.Name);
        Assert.Equal(organizationId, contact.OrganizationId);
        Assert.Equal(TestWebApplicationFactory.ValidTenantId, contact.TenantId);

        var org = db.Organizations.IgnoreQueryFilters().FirstOrDefault(o => o.Id == organizationId);
        Assert.NotNull(org);
        Assert.Equal("Santos Medicina Especializada", org.Name);
        Assert.Equal(TestWebApplicationFactory.ValidTenantId, org.TenantId);

        var opp = db.Opportunities.IgnoreQueryFilters().FirstOrDefault(o => o.Id == opportunityId);
        Assert.NotNull(opp);
        Assert.Equal("Contrato SaaS Anual Santos", opp.Name);
        Assert.Equal(36000m, opp.Amount);
        Assert.Equal("BRL", opp.Currency);
        Assert.Equal(leadId, opp.LeadId);
        Assert.Equal(contactId, opp.ContactId);
        Assert.Equal(organizationId, opp.OrganizationId);
        Assert.Equal(TestWebApplicationFactory.ValidTenantId, opp.TenantId);
    }

    [Fact]
    public async Task ConvertLead_WithoutOrganization_CreatesContactAndOpportunityWithoutCreatingOrganization()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Setup Pipeline
        var pipeResp = await client.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand(
            "Decoupled Conversion Pipeline", new List<string> { "Discovery", "Qualified" }));
        var pipeId = (await pipeResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var getPipe = await client.GetAsync($"/api/crm/pipelines/{pipeId}");
        var stages = (await getPipe.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var stageId = Guid.Parse(stages[0].GetProperty("id").GetString()!);

        // 2. Create Lead without Company
        var leadCmd = new CreateLeadCommand("Carlos Sem Empresa", "carlos@solteiro.com", "11911112222", null);
        var leadResp = await client.PostAsJsonAsync("/api/crm/leads", leadCmd);
        var leadId = Guid.Parse((await leadResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 3. Convert Lead without Organization
        var convertBody = new ConvertLeadBody(
            PipelineId: Guid.Parse(pipeId),
            PipelineStageId: stageId,
            CreateContact: true,
            ExistingContactId: null,
            ExistingOrganizationId: null,
            OrganizationName: null,
            OpportunityName: "Negócio Carlos Pessoa Física",
            OpportunityAmount: 1200m,
            OpportunityCurrency: "BRL");

        var convertResp = await client.PostAsJsonAsync($"/api/crm/leads/{leadId}/convert", convertBody);
        var convertRespBody = await convertResp.Content.ReadAsStringAsync();
        Assert.True(convertResp.IsSuccessStatusCode, $"Status: {convertResp.StatusCode}, Body: {convertRespBody}");

        var convertResult = await convertResp.Content.ReadFromJsonAsync<JsonElement>();
        var contactId = Guid.Parse(convertResult.GetProperty("contactId").GetString()!);
        var opportunityId = Guid.Parse(convertResult.GetProperty("opportunityId").GetString()!);

        Assert.NotEqual(Guid.Empty, contactId);
        Assert.NotEqual(Guid.Empty, opportunityId);
        Assert.True(!convertResult.TryGetProperty("organizationId", out var orgProp) || orgProp.ValueKind == JsonValueKind.Null || orgProp.GetString() == null);
    }
}
