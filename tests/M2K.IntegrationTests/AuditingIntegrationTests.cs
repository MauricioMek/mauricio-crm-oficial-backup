using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Leads.Commands.CreateLead;
using M2K.Application.Features.Organizations.Commands.CreateOrganization;
using M2K.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace M2K.IntegrationTests;

public class AuditingIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task CorrelationId_PropagatesToResponseHeader_AndPersistsInAuditStore()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var customCorrelationId = "corr-test-" + Guid.NewGuid().ToString("N");
        client.DefaultRequestHeaders.Add("X-Correlation-Id", customCorrelationId);

        var cmd = new CreateLeadCommand("Audit Trail Lead", "audit@trail.com");
        var response = await client.PostAsJsonAsync("/api/crm/leads", cmd);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        // 1. Verify response header echoes X-Correlation-Id
        Assert.True(response.Headers.Contains("X-Correlation-Id"));
        var respCorrId = response.Headers.GetValues("X-Correlation-Id").FirstOrDefault();
        Assert.Equal(customCorrelationId, respCorrId);

        var leadId = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // 2. Verify AuditEvent in database
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var auditEvent = await db.AuditEvents
            .FirstOrDefaultAsync(a => a.CorrelationId == customCorrelationId && a.ResourceId == leadId);

        Assert.NotNull(auditEvent);
        Assert.Equal("crm.lead.create", auditEvent.Action);
        Assert.Equal("Lead", auditEvent.ResourceType);
        Assert.Equal(TestWebApplicationFactory.ValidTenantId.ToString(), auditEvent.TenantId);
        Assert.Equal(TestWebApplicationFactory.AccountId.ToString(), auditEvent.ActorId);
        Assert.NotNull(auditEvent.DataJson);
        Assert.Contains("Audit Trail Lead", auditEvent.DataJson);
    }

    [Fact]
    public async Task Auditing_RedactsSensitiveKeys_WhenPresentInData()
    {
        using var scope = factory.Services.CreateScope();
        var auditService = scope.ServiceProvider.GetRequiredService<M2K.Application.Common.Interfaces.IAuditService>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var testAction = "test.security.action." + Guid.NewGuid().ToString("N");
        await auditService.RecordAsync(
            action: testAction,
            resourceType: "SecurityTest",
            resourceId: "sec-1",
            data: new Dictionary<string, object?>
            {
                ["username"] = "admin_user",
                ["password"] = "super_secret_password_123",
                ["api_token"] = "eyJhGciOi...",
                ["safe_field"] = "visible_value"
            });

        var record = await db.AuditEvents.FirstOrDefaultAsync(a => a.Action == testAction);
        Assert.NotNull(record);
        Assert.Contains("[REDACTED]", record.DataJson);
        Assert.DoesNotContain("super_secret_password_123", record.DataJson);
        Assert.DoesNotContain("eyJhGciOi...", record.DataJson);
        Assert.Contains("visible_value", record.DataJson);
    }
}
