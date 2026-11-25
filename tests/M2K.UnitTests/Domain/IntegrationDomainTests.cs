using M2K.Domain.Entities;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.UnitTests.Domain;

public class IntegrationDomainTests
{
    [Fact]
    public void IntegrationConnection_Creation_SetsDefaultsAndGeneratesToken()
    {
        var connection = new IntegrationConnection(
            "n8n Workflow Hub",
            IntegrationProvider.N8n,
            "https://n8n.internal.io",
            "secret_key_123",
            "{\"retry\": 3}");

        Assert.Equal("n8n Workflow Hub", connection.Name);
        Assert.Equal(IntegrationProvider.N8n, connection.Provider);
        Assert.Equal("https://n8n.internal.io", connection.BaseUrl);
        Assert.Equal("secret_key_123", connection.ApiKeyOrSecret);
        Assert.Equal("{\"retry\": 3}", connection.ConfigJson);
        Assert.Equal(IntegrationStatus.Active, connection.Status);
        Assert.NotNull(connection.WebhookToken);
        Assert.Equal(64, connection.WebhookToken.Length);
        Assert.Null(connection.LastSyncAtUtc);
        Assert.Null(connection.LastErrorMessage);
    }

    [Fact]
    public void IntegrationConnection_StatusTransitions_WorkAsExpected()
    {
        var connection = new IntegrationConnection("Stripe Webhook", IntegrationProvider.Stripe);

        connection.Deactivate();
        Assert.Equal(IntegrationStatus.Inactive, connection.Status);

        connection.Activate();
        Assert.Equal(IntegrationStatus.Active, connection.Status);

        connection.RecordSyncFailure("Connection timeout");
        Assert.Equal(IntegrationStatus.Error, connection.Status);
        Assert.Equal("Connection timeout", connection.LastErrorMessage);
        Assert.NotNull(connection.LastSyncAtUtc);

        connection.RecordSyncSuccess();
        Assert.Equal(IntegrationStatus.Active, connection.Status);
        Assert.Null(connection.LastErrorMessage);
    }

    [Fact]
    public void IntegrationConnection_RegenerateToken_ChangesWebhookToken()
    {
        var connection = new IntegrationConnection("Custom Webhook", IntegrationProvider.CustomWebhook);
        var initialToken = connection.WebhookToken;

        connection.RegenerateWebhookToken();
        Assert.NotEqual(initialToken, connection.WebhookToken);
        Assert.Equal(64, connection.WebhookToken.Length);
    }

    [Fact]
    public void WebhookEventLog_Lifecycle_ProcessesCorrectly()
    {
        var connectionId = Guid.NewGuid();
        var log = new WebhookEventLog(connectionId, "lead.captured", "{\"name\": \"Alice\"}");

        Assert.Equal(connectionId, log.IntegrationConnectionId);
        Assert.Equal("lead.captured", log.EventType);
        Assert.Equal("{\"name\": \"Alice\"}", log.Payload);
        Assert.False(log.Processed);
        Assert.Null(log.ProcessedAtUtc);

        log.MarkProcessed();
        Assert.True(log.Processed);
        Assert.NotNull(log.ProcessedAtUtc);
        Assert.Null(log.ErrorMessage);

        log.MarkFailed("Invalid payload schema");
        Assert.False(log.Processed);
        Assert.Equal("Invalid payload schema", log.ErrorMessage);
    }
}
