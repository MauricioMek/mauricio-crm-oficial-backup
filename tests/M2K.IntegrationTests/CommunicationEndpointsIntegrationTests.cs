using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Communication.Commands.CreateMessageTemplate;
using M2K.Application.Features.Communication.Commands.ReceiveInboundMessage;
using M2K.Application.Features.Communication.Commands.SendMessage;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.IntegrationTests;

public class CommunicationEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task Communication_SendMessageAndInbox_WorksSuccessfully()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Send Outbound Message
        var sendCmd = new SendMessageCommand(
            CommunicationChannel.Email,
            "patient@test.com",
            "Your appointment is confirmed for tomorrow.",
            "Appointment Confirmation");

        var sendResp = await client.PostAsJsonAsync("/api/crm/communication/messages/send", sendCmd);
        Assert.Equal(HttpStatusCode.OK, sendResp.StatusCode);
        var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonElement>();
        var sentId = Guid.Parse(sendJson.GetProperty("id").GetString()!);
        Assert.NotEqual(Guid.Empty, sentId);

        // 2. Simulate Inbound Message
        var inboundCmd = new ReceiveInboundMessageCommand(
            CommunicationChannel.WhatsApp,
            "+5511988887777",
            "Thanks, see you tomorrow!");

        var inboundResp = await client.PostAsJsonAsync("/api/crm/communication/messages/inbound", inboundCmd);
        Assert.Equal(HttpStatusCode.OK, inboundResp.StatusCode);
        var inboundJson = await inboundResp.Content.ReadFromJsonAsync<JsonElement>();
        var inboundId = Guid.Parse(inboundJson.GetProperty("id").GetString()!);
        Assert.NotEqual(Guid.Empty, inboundId);

        // 3. Query Inbox
        var inboxResp = await client.GetAsync("/api/crm/communication/inbox?pageNumber=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, inboxResp.StatusCode);
        var inboxJson = await inboxResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(inboxJson.GetProperty("totalCount").GetInt32() >= 2);
    }

    [Fact]
    public async Task Communication_MessageTemplates_CrudWorksSuccessfully()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create Template
        var templateName = "Follow-up Template " + Guid.NewGuid().ToString("N")[..6];
        var createCmd = new CreateMessageTemplateCommand(
            templateName,
            CommunicationChannel.Email,
            "Hi {{name}}, just checking in on your recent consultation.",
            "Following up with you",
            "Follow-up");

        var createResp = await client.PostAsJsonAsync("/api/crm/communication/templates", createCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var templateId = Guid.Parse(createJson.GetProperty("id").GetString()!);

        // 2. Query Templates
        var listResp = await client.GetAsync("/api/crm/communication/templates");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetArrayLength() > 0);

        // 3. Delete Template
        var deleteResp = await client.DeleteAsync($"/api/crm/communication/templates/{templateId}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);
    }

    [Fact]
    public async Task Communication_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        // Alpha sends a private message
        var sendCmd = new SendMessageCommand(
            CommunicationChannel.WebChat,
            "supervisor@clinica.com",
            "Secret internal Alpha note.",
            "Alpha Confidential");

        var alphaSendResp = await clientAlpha.PostAsJsonAsync("/api/crm/communication/messages/send", sendCmd);
        Assert.Equal(HttpStatusCode.OK, alphaSendResp.StatusCode);

        // Beta accesses inbox
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var betaInboxResp = await clientBeta.GetAsync("/api/crm/communication/inbox?channel=WebChat");
        Assert.Equal(HttpStatusCode.OK, betaInboxResp.StatusCode);
        var betaInbox = await betaInboxResp.Content.ReadFromJsonAsync<JsonElement>();

        // Beta should NOT see Alpha's confidential internal note
        var items = betaInbox.GetProperty("items").EnumerateArray();
        Assert.DoesNotContain(items, item =>
            item.TryGetProperty("subject", out var s) && s.GetString() == "Alpha Confidential");
    }
}
