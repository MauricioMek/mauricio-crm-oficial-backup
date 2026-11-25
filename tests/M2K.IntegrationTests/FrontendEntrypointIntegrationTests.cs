using System.Net;
using Xunit;

namespace M2K.IntegrationTests;

public class FrontendEntrypointIntegrationTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task RootRoute_ReturnsLandingV4Html()
    {
        var response = await _client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("M2K Matrix · A Infraestrutura Central Para Múltiplos Softwares Sob Medida", content);
        Assert.Contains("id=\"landingRoot\"", content);
        Assert.Contains("id=\"appRoot\"", content);
        Assert.Contains("/app.css", content);
        Assert.Contains("/app.js", content);
        Assert.Contains("Entrar", content);
        Assert.Contains("Falar com a equipe", content);
    }

    [Fact]
    public async Task StaticCss_ReturnsAppCss()
    {
        var response = await _client.GetAsync("/app.css");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains(".crm-layout", content);
        Assert.Contains(".auth-card", content);
    }

    [Fact]
    public async Task StaticJs_ReturnsAppJs()
    {
        var response = await _client.GetAsync("/app.js");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("AuthStore", content);
        Assert.Contains("Router", content);
        Assert.DoesNotContain("/api/auth/register", content);
    }

    [Theory]
    [InlineData("/login")]
    [InlineData("/register")]
    [InlineData("/app")]
    [InlineData("/app/leads")]
    public async Task SpaRoutes_FallbackToIndexHtml(string route)
    {
        var response = await _client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("id=\"landingRoot\"", content);
        Assert.Contains("id=\"appRoot\"", content);
        Assert.Contains("/app.js", content);
    }
}
