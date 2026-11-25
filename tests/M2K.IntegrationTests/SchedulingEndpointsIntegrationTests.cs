using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Calendar.Commands.CreateCalendarEvent;
using M2K.Application.Features.Tasks.Commands.CreateTask;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.IntegrationTests;

public class SchedulingEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task Tasks_CrudAndLifecycle_WorksAcrossEndpoints()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Task
        var createCmd = new CreateTaskCommand(
            "Integration Task",
            "Task Description for Testing",
            TaskPriority.High,
            DateTimeOffset.UtcNow.AddDays(1));

        var createResp = await client.PostAsJsonAsync("/api/crm/tasks", createCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var taskId = Guid.Parse(createJson.GetProperty("id").GetString()!);

        // 2. Query Tasks
        var listResp = await client.GetAsync("/api/crm/tasks");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetProperty("totalCount").GetInt32() > 0);

        // 3. Get Task By ID
        var getResp = await client.GetAsync($"/api/crm/tasks/{taskId}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
        var getJson = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Integration Task", getJson.GetProperty("title").GetString());
        Assert.False(getJson.GetProperty("isCompleted").GetBoolean());

        // 4. Complete Task
        var completeResp = await client.PostAsync($"/api/crm/tasks/{taskId}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completeResp.StatusCode);

        // 5. Verify Completed
        var verifyResp = await client.GetAsync($"/api/crm/tasks/{taskId}");
        var verifyJson = await verifyResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(verifyJson.GetProperty("isCompleted").GetBoolean());

        // 6. Reopen Task
        var reopenResp = await client.PostAsync($"/api/crm/tasks/{taskId}/reopen", null);
        Assert.Equal(HttpStatusCode.OK, reopenResp.StatusCode);
    }

    [Fact]
    public async Task CalendarEvents_CreateQueryAndCancel_WorksAcrossEndpoints()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Event
        var start = DateTimeOffset.UtcNow.AddHours(2);
        var end = DateTimeOffset.UtcNow.AddHours(3);
        var createCmd = new CreateCalendarEventCommand(
            "Demo Meeting",
            "Demo Description",
            CalendarEventType.Demo,
            start,
            end);

        var createResp = await client.PostAsJsonAsync("/api/crm/calendar/events", createCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var eventId = Guid.Parse(createJson.GetProperty("id").GetString()!);

        // 2. Query Events
        var listResp = await client.GetAsync("/api/crm/calendar/events");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetArrayLength() > 0);

        // 3. Update and read the event as the calendar UI does
        var updatedStart = start.AddHours(1);
        var updateResp = await client.PutAsJsonAsync($"/api/crm/calendar/events/{eventId}", new
        {
            title = "Updated Demo Meeting",
            description = "Updated Description",
            type = CalendarEventType.Meeting,
            startAt = updatedStart,
            endAt = updatedStart.AddHours(1),
            organizerId = (Guid?)null
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var detailResp = await client.GetAsync($"/api/crm/calendar/events/{eventId}");
        Assert.Equal(HttpStatusCode.OK, detailResp.StatusCode);
        var detailJson = await detailResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated Demo Meeting", detailJson.GetProperty("title").GetString());

        // 4. Cancel Event
        var cancelResp = await client.DeleteAsync($"/api/crm/calendar/events/{eventId}");
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
    }

    [Fact]
    public async Task Tasks_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        // Alpha creates task
        var createCmd = new CreateTaskCommand("Alpha Private Task", null, TaskPriority.Low, DateTimeOffset.UtcNow.AddDays(3));
        var createResp = await clientAlpha.PostAsJsonAsync("/api/crm/tasks", createCmd);
        var taskId = Guid.Parse((await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // Beta (different tenant) tries to access Alpha's task
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var getResp = await clientBeta.GetAsync($"/api/crm/tasks/{taskId}");
        Assert.Equal(HttpStatusCode.NotFound, getResp.StatusCode);

        var completeResp = await clientBeta.PostAsync($"/api/crm/tasks/{taskId}/complete", null);
        Assert.Equal(HttpStatusCode.NotFound, completeResp.StatusCode);
    }
}
