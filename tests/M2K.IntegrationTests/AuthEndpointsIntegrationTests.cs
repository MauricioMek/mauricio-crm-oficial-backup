using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;

namespace M2K.IntegrationTests;

public class AuthEndpointsIntegrationTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Login_WithValidCredentials_Returns200AndToken()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            "dr.alpha@clinica.com",
            "Password123"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(payload.TryGetProperty("token", out var tokenProp));
        Assert.False(string.IsNullOrWhiteSpace(tokenProp.GetString()));

        var userProp = payload.GetProperty("user");
        Assert.Equal("dr.alpha@clinica.com", userProp.GetProperty("email").GetString());

        var activeTenantProp = payload.GetProperty("activeTenant");
        Assert.Equal("Clinica Alpha", activeTenantProp.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            "dr.alpha@clinica.com",
            "WrongPassword"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Credenciais inválidas.", body);
    }

    [Fact]
    public async Task GetCurrentUser_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_WithValidToken_Returns200()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            "dr.alpha@clinica.com",
            "Password123"));

        var loginPayload = await loginResp.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginPayload.GetProperty("token").GetString();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var userPayload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("dr.alpha@clinica.com", userPayload.GetProperty("user").GetProperty("email").GetString());
    }

    [Fact]
    public async Task TestPermission_WithAuthorizedTenant_Returns200()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            "dr.alpha@clinica.com",
            "Password123"));

        var loginPayload = await loginResp.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginPayload.GetProperty("token").GetString();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/test-permission");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Tenant-Id", TestWebApplicationFactory.ValidTenantId.ToString());

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TestPermission_WithUnauthorizedCrossTenant_Returns403Forbidden()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            "dr.alpha@clinica.com",
            "Password123"));

        var loginPayload = await loginResp.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginPayload.GetProperty("token").GetString();

        // Cross-tenant attempt: user Dr. Alpha trying to operate on UnauthorizedTenantId (Empresa Beta)
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/test-permission");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Tenant-Id", TestWebApplicationFactory.UnauthorizedTenantId.ToString());

        var response = await _client.SendAsync(request);

        // MUST be 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("O usuário autenticado não possui acesso ao Tenant especificado.", body);
    }

    [Fact]
    public async Task Logout_RevokesSession_AndSubsequentRequestsAre401()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            "dr.alpha@clinica.com",
            "Password123"));

        var loginPayload = await loginResp.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginPayload.GetProperty("token").GetString();

        // 1. Verify token works
        using (var req1 = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me"))
        {
            req1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var resp1 = await _client.SendAsync(req1);
            Assert.Equal(HttpStatusCode.OK, resp1.StatusCode);
        }

        // 2. Perform Logout
        using (var logoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout"))
        {
            logoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var logoutResp = await _client.SendAsync(logoutReq);
            Assert.Equal(HttpStatusCode.OK, logoutResp.StatusCode);
        }

        // 3. Verify token is now revoked and rejected
        using var req2 = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        req2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var resp2 = await _client.SendAsync(req2);
        Assert.Equal(HttpStatusCode.Unauthorized, resp2.StatusCode);
        var body = await resp2.Content.ReadAsStringAsync();
        Assert.Contains("SESSION_REVOKED", body);
    }

    [Fact]
    public async Task Register_PublicEndpoint_IsRemoved()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Dr. Teste",
            email = $"test.{Guid.NewGuid():N}@clinica.com",
            password = "PasswordSecure123!",
            companyName = "Clinica Teste"
        });

        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed);
    }
}
