using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Forms.Commands.CreateForm;
using Xunit;

namespace M2K.IntegrationTests;

public class FormsEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task FormsAndCapture_FullLifecycle_WorksEndToEnd()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        // 1. Create Form in Tenant Alpha
        var fieldsJson = "[{\"id\":\"name\",\"label\":\"Nome Completo\",\"type\":\"text\",\"required\":true}," +
                         "{\"id\":\"email\",\"label\":\"E-mail Corporativo\",\"type\":\"email\",\"required\":true}," +
                         "{\"id\":\"company\",\"label\":\"Empresa\",\"type\":\"text\",\"required\":false}]";

        var createCmd = new CreateFormCommand("Formulário de Contato Web", "contato-web", fieldsJson);
        var createResp = await clientAlpha.PostAsJsonAsync("/api/crm/forms", createCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var formId = Guid.Parse(createJson.GetProperty("id").GetString()!);

        // 2. Get Form Detail to retrieve PublicToken
        var getResp = await clientAlpha.GetAsync($"/api/crm/forms/{formId}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
        var getJson = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        var publicToken = getJson.GetProperty("publicToken").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(publicToken));

        // 3. Public GET without any auth
        var publicClient = factory.CreateClient();
        var publicGetResp = await publicClient.GetAsync($"/api/public/forms/{publicToken}");
        Assert.Equal(HttpStatusCode.OK, publicGetResp.StatusCode);
        var publicGetJson = await publicGetResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Formulário de Contato Web", publicGetJson.GetProperty("title").GetString());
        // Verify tenant ID is NOT leaked
        Assert.False(publicGetJson.TryGetProperty("tenantId", out _));

        // 4. Public Submit without any auth
        var submissionPayload = new Dictionary<string, string>
        {
            ["name"] = "Lead Capturado Via Web",
            ["email"] = "captured@acme.corp",
            ["company"] = "Acme Corp"
        };
        var submitResp = await publicClient.PostAsJsonAsync($"/api/public/forms/{publicToken}/submit", submissionPayload);
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);
        var submitJson = await submitResp.Content.ReadFromJsonAsync<JsonElement>();
        var leadId = Guid.Parse(submitJson.GetProperty("leadId").GetString()!);

        // 5. Verify created Lead in Tenant Alpha
        var leadResp = await clientAlpha.GetAsync($"/api/crm/leads/{leadId}");
        Assert.Equal(HttpStatusCode.OK, leadResp.StatusCode);
        var leadJson = await leadResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Lead Capturado Via Web", leadJson.GetProperty("name").GetString());
        Assert.Equal("captured@acme.corp", leadJson.GetProperty("email").GetString());

        // 6. Verify Submissions in Tenant Alpha
        var subsResp = await clientAlpha.GetAsync($"/api/crm/forms/{formId}/submissions");
        Assert.Equal(HttpStatusCode.OK, subsResp.StatusCode);
        var subsJson = await subsResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(subsJson.GetArrayLength() >= 1);

        // 7. Deactivate form
        var deactResp = await clientAlpha.PostAsync($"/api/crm/forms/{formId}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactResp.StatusCode);

        // 8. Subsequent submit should return 404
        var submitDeactResp = await publicClient.PostAsJsonAsync($"/api/public/forms/{publicToken}/submit", submissionPayload);
        Assert.Equal(HttpStatusCode.NotFound, submitDeactResp.StatusCode);
    }

    [Fact]
    public async Task Forms_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        var createCmd = new CreateFormCommand("Alpha Form", "alpha-exclusive", "[]");
        var createResp = await clientAlpha.PostAsJsonAsync("/api/crm/forms", createCmd);
        var formId = Guid.Parse((await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // Tenant Beta tries to access
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var getResp = await clientBeta.GetAsync($"/api/crm/forms/{formId}");
        Assert.Equal(HttpStatusCode.NotFound, getResp.StatusCode);
    }
}
