using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace M2K.IntegrationTests;

/// <summary>
/// Boots the full API host in-memory and verifies the dependency-free smoke
/// endpoint responds. Confirms the composition root wires up without a database.
/// </summary>
public class PingEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetPing_ReturnsOk()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/ping");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("ok", body);
    }
}
