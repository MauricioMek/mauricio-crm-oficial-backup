using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Automation.Commands.CreateAutomationRule;
using M2K.Application.Features.Automation.Commands.EnqueueOutboxMessage;
using M2K.Application.Features.Automation.Commands.UpdateAutomationRule;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.IntegrationTests;

public class AutomationEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task AutomationRules_CrudAndToggle_WorksAcrossEndpoints()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Rule
        var createCmd = new CreateAutomationRuleCommand(
            "Send n8n Webhook on Lead Created",
            "lead.created",
            AutomationActionType.Webhook,
            "{\"endpoint\": \"https://n8n.webhook/test\"}",
            "{\"source\": \"website\"}");

        var createResp = await client.PostAsJsonAsync("/api/crm/automations/rules", createCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var ruleId = Guid.Parse(createJson.GetProperty("id").GetString()!);
        Assert.True(createJson.GetProperty("isEnabled").GetBoolean());

        // 2. Query Rules
        var listResp = await client.GetAsync("/api/crm/automations/rules?triggerEvent=lead.created");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetArrayLength() > 0);

        // 3. Update Rule
        var updateCmd = new UpdateAutomationRuleCommand(
            ruleId,
            "Updated Lead Created Rule",
            "lead.created",
            AutomationActionType.Webhook,
            "{\"endpoint\": \"https://n8n.webhook/v2\"}");

        var updateResp = await client.PutAsJsonAsync($"/api/crm/automations/rules/{ruleId}", updateCmd);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        // 4. Toggle Rule (Disable)
        var toggleResp = await client.PostAsync($"/api/crm/automations/rules/{ruleId}/toggle?enable=false", null);
        Assert.Equal(HttpStatusCode.OK, toggleResp.StatusCode);
        var toggleJson = await toggleResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(toggleJson.GetProperty("isEnabled").GetBoolean());

        // 5. Delete Rule
        var deleteResp = await client.DeleteAsync($"/api/crm/automations/rules/{ruleId}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);
    }

    [Fact]
    public async Task Outbox_EnqueueAndProcess_WorksAcrossEndpoints()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Enqueue Outbox Message
        var enqueueCmd = new EnqueueOutboxMessageCommand("opportunity.stage_changed", "{\"opportunityId\": \"xyz\"}");
        var enqueueResp = await client.PostAsJsonAsync("/api/crm/automations/outbox/enqueue", enqueueCmd);
        Assert.Equal(HttpStatusCode.OK, enqueueResp.StatusCode);
        var enqueueJson = await enqueueResp.Content.ReadFromJsonAsync<JsonElement>();
        var msgId = Guid.Parse(enqueueJson.GetProperty("id").GetString()!);

        // 2. Query Outbox Messages
        var queryResp = await client.GetAsync("/api/crm/automations/outbox?pageNumber=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, queryResp.StatusCode);
        var queryJson = await queryResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(queryJson.GetProperty("totalCount").GetInt32() > 0);

        // 3. Process Batch
        var processResp = await client.PostAsync("/api/crm/automations/outbox/process?batchSize=10", null);
        Assert.Equal(HttpStatusCode.OK, processResp.StatusCode);
        var processJson = await processResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(processJson.GetProperty("processedCount").GetInt32() >= 1);
    }

    [Fact]
    public async Task Automation_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        // Alpha creates rule
        var createCmd = new CreateAutomationRuleCommand(
            "Alpha Rule",
            "lead.created",
            AutomationActionType.CreateTask,
            "{\"task\": \"Alpha follow up\"}");
        var createResp = await clientAlpha.PostAsJsonAsync("/api/crm/automations/rules", createCmd);
        var ruleId = Guid.Parse((await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // Beta accesses rules
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var listResp = await clientBeta.GetAsync("/api/crm/automations/rules");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();

        var items = listJson.EnumerateArray();
        Assert.DoesNotContain(items, item =>
            item.TryGetProperty("id", out var idProp) && idProp.GetString() == ruleId.ToString());

        var deleteResp = await clientBeta.DeleteAsync($"/api/crm/automations/rules/{ruleId}");
        Assert.Equal(HttpStatusCode.NotFound, deleteResp.StatusCode);
    }
}
