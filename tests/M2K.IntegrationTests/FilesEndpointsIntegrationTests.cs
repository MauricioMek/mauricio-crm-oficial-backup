using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using Xunit;

namespace M2K.IntegrationTests;

public class FilesEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task Files_FullLifecycle_UploadDownloadDelete_WorksEndToEnd()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Upload File
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("Contract Agreement Sample Content 2026"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");

        using var form = new MultipartFormDataContent();
        form.Add(fileContent, "file", "contract.txt");
        form.Add(new StringContent("Opportunity"), "targetEntityType");
        form.Add(new StringContent(Guid.NewGuid().ToString()), "targetEntityId");
        form.Add(new StringContent("Alpha Contract"), "description");

        var uploadResp = await client.PostAsync("/api/crm/files/upload", form);
        Assert.Equal(HttpStatusCode.OK, uploadResp.StatusCode);

        var uploadJson = await uploadResp.Content.ReadFromJsonAsync<JsonElement>();
        var fileId = Guid.Parse(uploadJson.GetProperty("id").GetString()!);
        Assert.Equal("contract.txt", uploadJson.GetProperty("fileName").GetString());

        // 2. Query Files
        var listResp = await client.GetAsync("/api/crm/files");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetProperty("totalCount").GetInt32() > 0);

        // 3. Download File
        var downloadResp = await client.GetAsync($"/api/crm/files/{fileId}/download");
        Assert.Equal(HttpStatusCode.OK, downloadResp.StatusCode);
        var downloadedText = await downloadResp.Content.ReadAsStringAsync();
        Assert.Equal("Contract Agreement Sample Content 2026", downloadedText);

        // 4. Delete File
        var delResp = await client.DeleteAsync($"/api/crm/files/{fileId}");
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);

        // 5. Verify Not Found after deletion
        var verifyResp = await client.GetAsync($"/api/crm/files/{fileId}/download");
        Assert.Equal(HttpStatusCode.NotFound, verifyResp.StatusCode);
    }

    [Fact]
    public async Task Files_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        // Upload in Tenant Alpha
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("Alpha Secret Notes"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        using var form = new MultipartFormDataContent();
        form.Add(fileContent, "file", "secret_alpha.txt");

        var uploadResp = await clientAlpha.PostAsync("/api/crm/files/upload", form);
        var uploadJson = await uploadResp.Content.ReadFromJsonAsync<JsonElement>();
        var fileId = Guid.Parse(uploadJson.GetProperty("id").GetString()!);

        // Tenant Beta tries to download
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var downloadResp = await clientBeta.GetAsync($"/api/crm/files/{fileId}/download");
        Assert.Equal(HttpStatusCode.NotFound, downloadResp.StatusCode);
    }
}
