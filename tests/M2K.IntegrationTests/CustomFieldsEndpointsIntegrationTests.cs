using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.CustomFields.Commands.CreateCustomFieldDefinition;
using M2K.Application.Features.CustomFields.DTOs;
using M2K.Application.Features.Leads.Commands.CreateLead;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.IntegrationTests;

public class CustomFieldsEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task CustomFields_DefinitionsAndValues_Lifecycle_WorksEndToEnd()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Field Definition for Lead
        var defCmd = new CreateCustomFieldDefinitionCommand(
            "Lead",
            "patient_priority_" + Guid.NewGuid().ToString("N")[..4],
            "Patient Priority",
            CustomFieldType.Select,
            IsRequired: false,
            Options: new List<string> { "Standard", "Urgent", "VIP" },
            DefaultValue: "Standard");

        var createDefResp = await client.PostAsJsonAsync("/api/crm/custom-fields/definitions", defCmd);
        Assert.Equal(HttpStatusCode.OK, createDefResp.StatusCode);

        // 2. Query Definitions
        var getDefsResp = await client.GetAsync("/api/crm/custom-fields/definitions?entityType=Lead");
        Assert.Equal(HttpStatusCode.OK, getDefsResp.StatusCode);
        var defs = await getDefsResp.Content.ReadFromJsonAsync<List<CustomFieldDefinitionDto>>();
        Assert.NotNull(defs);
        Assert.Contains(defs, d => d.FieldKey == defCmd.FieldKey);

        // 3. Create a Lead to attach custom values to
        var leadCmd = new CreateLeadCommand("Custom Field Lead " + Guid.NewGuid().ToString("N")[..4], "custom@lead.com");
        var leadResp = await client.PostAsJsonAsync("/api/crm/leads", leadCmd);
        var leadId = Guid.Parse((await leadResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 4. Set Custom Field Values
        var valuesPayload = new Dictionary<string, string?>
        {
            [defCmd.FieldKey] = "VIP"
        };
        var setResp = await client.PostAsJsonAsync($"/api/crm/custom-fields/values/Lead/{leadId}", valuesPayload);
        Assert.Equal(HttpStatusCode.OK, setResp.StatusCode);

        // 5. Get Custom Field Values
        var getValsResp = await client.GetAsync($"/api/crm/custom-fields/values/Lead/{leadId}");
        Assert.Equal(HttpStatusCode.OK, getValsResp.StatusCode);
        var vals = await getValsResp.Content.ReadFromJsonAsync<Dictionary<string, string?>>();
        Assert.NotNull(vals);
        Assert.True(vals.ContainsKey(defCmd.FieldKey));
        Assert.Equal("VIP", vals[defCmd.FieldKey]);
    }

    [Fact]
    public async Task CustomFields_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        var key = "alpha_key_" + Guid.NewGuid().ToString("N")[..4];
        var defCmd = new CreateCustomFieldDefinitionCommand(
            "Contact",
            key,
            "Alpha Key",
            CustomFieldType.Text);

        var createResp = await clientAlpha.PostAsJsonAsync("/api/crm/custom-fields/definitions", defCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);

        // Tenant Beta queries Contact definitions
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var getDefsResp = await clientBeta.GetAsync("/api/crm/custom-fields/definitions?entityType=Contact");
        Assert.Equal(HttpStatusCode.OK, getDefsResp.StatusCode);
        var defs = await getDefsResp.Content.ReadFromJsonAsync<List<CustomFieldDefinitionDto>>();
        Assert.NotNull(defs);
        Assert.DoesNotContain(defs, d => d.FieldKey == key);
    }
}
