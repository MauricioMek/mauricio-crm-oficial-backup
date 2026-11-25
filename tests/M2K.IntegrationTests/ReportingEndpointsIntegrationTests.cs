using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using Xunit;

namespace M2K.IntegrationTests;

public class ReportingEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task DashboardMetrics_ReturnsExpectedSections_ForAuthenticatedTenant()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/crm/dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("summary", out var summary));
        Assert.True(summary.GetArrayLength() >= 4);

        Assert.True(json.TryGetProperty("funnel", out var funnel));
        Assert.True(funnel.GetArrayLength() > 0);

        Assert.True(json.TryGetProperty("leadSources", out var sources));
        Assert.True(sources.GetArrayLength() > 0);

        Assert.True(json.TryGetProperty("recentEvents", out var events));
        Assert.True(events.GetArrayLength() > 0);

        Assert.True(json.TryGetProperty("upcomingTasks", out var tasks));
    }

    [Fact]
    public async Task SalesReport_ReturnsStructuredReport_ForAuthenticatedTenant()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/crm/reports?period=last_30_days");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("overview", out var overview));
        Assert.NotNull(overview.GetProperty("totalRevenue").GetString());
        Assert.NotNull(overview.GetProperty("avgDealSize").GetString());
        Assert.NotNull(overview.GetProperty("winRate").GetString());

        Assert.True(json.TryGetProperty("sourcesRoi", out var sourcesRoi));
        Assert.True(sourcesRoi.GetArrayLength() > 0);

        Assert.True(json.TryGetProperty("funnelStages", out var funnelStages));
        Assert.True(funnelStages.GetArrayLength() > 0);

        Assert.True(json.TryGetProperty("lossReasons", out var lossReasons));
        Assert.True(lossReasons.GetArrayLength() > 0);
    }

    [Fact]
    public async Task DashboardMetrics_RequiresAuthentication()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/crm/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
