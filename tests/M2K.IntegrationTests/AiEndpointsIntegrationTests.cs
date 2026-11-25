using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Ai.Commands.ExtractStructuredData;
using M2K.Application.Features.Ai.Commands.GenerateReplySuggestion;
using M2K.Application.Features.Leads.Commands.CreateLead;
using Xunit;

namespace M2K.IntegrationTests;

public class AiEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task Ai_SummarizeLead_WorksSuccessfully()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create a lead to summarize
        var createLeadCmd = new CreateLeadCommand("Dr. Roberto AI Test", "roberto.ai@hospital.com", "+5511999990000", "Hospital Alpha");
        var leadResp = await client.PostAsJsonAsync("/api/crm/leads", createLeadCmd);
        var leadId = Guid.Parse((await leadResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 2. Call Summarize Lead
        var summaryResp = await client.PostAsync($"/api/crm/ai/summarize-lead/{leadId}", null);
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);
        var summaryJson = await summaryResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotNull(summaryJson.GetProperty("summary").GetString());
        Assert.True(summaryJson.GetProperty("tokensUsed").GetInt32() > 0);

        // 3. Verify interaction was recorded in history
        var historyResp = await client.GetAsync($"/api/crm/ai/history?leadId={leadId}");
        Assert.Equal(HttpStatusCode.OK, historyResp.StatusCode);
        var historyJson = await historyResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(historyJson.GetProperty("totalCount").GetInt32() > 0);
    }

    [Fact]
    public async Task Ai_SuggestReplyAndExtractData_WorksAcrossEndpoints()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Suggest Reply
        var replyCmd = new GenerateReplySuggestionCommand("What are the pricing tiers?");
        var replyResp = await client.PostAsJsonAsync("/api/crm/ai/suggest-reply", replyCmd);
        Assert.Equal(HttpStatusCode.OK, replyResp.StatusCode);
        var replyJson = await replyResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotNull(replyJson.GetProperty("suggestedReply").GetString());

        // 2. Extract Data
        var extractCmd = new ExtractStructuredDataCommand("Olá, nome: Bruno Gomes, email: bruno@startup.com, empresa: NextGen");
        var extractResp = await client.PostAsJsonAsync("/api/crm/ai/extract-data", extractCmd);
        Assert.Equal(HttpStatusCode.OK, extractResp.StatusCode);
        var extractJson = await extractResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Bruno Gomes", extractJson.GetProperty("name").GetString());
        Assert.Equal("bruno@startup.com", extractJson.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Ai_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        // Alpha creates a private lead and summarizes it
        var createLeadCmd = new CreateLeadCommand("Secret Alpha Lead", "secret@alpha.com", null, "Alpha Secret Corp");
        var leadResp = await clientAlpha.PostAsJsonAsync("/api/crm/leads", createLeadCmd);
        var leadId = Guid.Parse((await leadResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        var summaryResp = await clientAlpha.PostAsync($"/api/crm/ai/summarize-lead/{leadId}", null);
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);

        // Beta accesses history
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var betaHistoryResp = await clientBeta.GetAsync($"/api/crm/ai/history?leadId={leadId}");
        Assert.Equal(HttpStatusCode.OK, betaHistoryResp.StatusCode);
        var betaHistory = await betaHistoryResp.Content.ReadFromJsonAsync<JsonElement>();

        // Beta cannot see Alpha's lead AI history
        Assert.Equal(0, betaHistory.GetProperty("totalCount").GetInt32());

        // Beta cannot summarize Alpha's lead
        var betaSummarizeResp = await clientBeta.PostAsync($"/api/crm/ai/summarize-lead/{leadId}", null);
        Assert.Equal(HttpStatusCode.NotFound, betaSummarizeResp.StatusCode);
    }
}
