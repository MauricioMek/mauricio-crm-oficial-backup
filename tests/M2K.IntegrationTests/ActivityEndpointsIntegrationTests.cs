using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Activities.Commands.CreateActivity;
using M2K.Application.Features.Leads.Commands.CreateLead;
using M2K.Domain.Enums;
using M2K_n8n_Saas.Controllers.Crm;
using Xunit;

namespace M2K.IntegrationTests;

public class ActivityEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task CreateActivity_WithoutEntities_Returns400()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // No Lead, Contact, Opportunity or Org
        var cmd = new CreateActivityCommand(ActivityType.Note, "Orphan Note", "No relation");
        var resp = await client.PostAsJsonAsync("/api/crm/activities", cmd);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task CreateActivity_AndQueryTimeline_ReturnsTimelineEntries()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Lead
        var leadResp = await client.PostAsJsonAsync("/api/crm/leads", new CreateLeadCommand("Lead for Timeline", "time@lead.com"));
        var leadId = Guid.Parse((await leadResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 2. Create Note and Call activities
        var noteCmd = new CreateActivityCommand(ActivityType.Note, "First Meeting Notes", "Client is very interested.", LeadId: leadId);
        var noteResp = await client.PostAsJsonAsync("/api/crm/activities", noteCmd);
        Assert.Equal(HttpStatusCode.OK, noteResp.StatusCode);

        var callCmd = new CreateActivityCommand(ActivityType.Call, "Follow-up Phone Call", "Discussed pricing proposal.", LeadId: leadId);
        var callResp = await client.PostAsJsonAsync("/api/crm/activities", callCmd);
        Assert.Equal(HttpStatusCode.OK, callResp.StatusCode);

        // 3. Query Timeline for this Lead
        var timelineResp = await client.GetAsync($"/api/crm/activities?leadId={leadId}");
        Assert.Equal(HttpStatusCode.OK, timelineResp.StatusCode);

        var timelineData = await timelineResp.Content.ReadFromJsonAsync<JsonElement>();
        var items = timelineData.GetProperty("items");
        Assert.True(items.GetArrayLength() >= 2);
    }
}
