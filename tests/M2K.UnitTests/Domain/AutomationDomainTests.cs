using M2K.Domain.Entities;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.UnitTests.Domain;

public class AutomationDomainTests
{
    [Fact]
    public void CrmOutboxMessage_CreationAndProcessing_TransitionsCorrectly()
    {
        var msg = new CrmOutboxMessage("lead.created", "{\"id\": \"123\"}");

        Assert.Equal("lead.created", msg.EventType);
        Assert.Equal("{\"id\": \"123\"}", msg.Payload);
        Assert.Equal(OutboxMessageStatus.Pending, msg.Status);
        Assert.Equal(0, msg.RetryCount);
        Assert.Null(msg.ProcessedAtUtc);
        Assert.Null(msg.LastError);

        msg.MarkProcessed();
        Assert.Equal(OutboxMessageStatus.Processed, msg.Status);
        Assert.NotNull(msg.ProcessedAtUtc);
        Assert.Null(msg.LastError);
    }

    [Fact]
    public void CrmOutboxMessage_FailureAndMaxRetries_TransitionsToFailed()
    {
        var msg = new CrmOutboxMessage("webhook.dispatch", "{\"id\": \"456\"}");

        for (int i = 1; i <= 4; i++)
        {
            msg.RecordFailure($"Error attempt {i}");
            Assert.Equal(i, msg.RetryCount);
            Assert.Equal(OutboxMessageStatus.Pending, msg.Status);
            Assert.Equal($"Error attempt {i}", msg.LastError);
        }

        // 5th failure marks as Failed
        msg.RecordFailure("Error attempt 5");
        Assert.Equal(5, msg.RetryCount);
        Assert.Equal(OutboxMessageStatus.Failed, msg.Status);
    }

    [Fact]
    public void AutomationRule_CreationAndToggle()
    {
        var rule = new AutomationRule(
            "Notify Slack on Won Opportunity",
            "opportunity.won",
            AutomationActionType.Webhook,
            "{\"url\": \"https://hooks.slack.com/...\"}",
            "{\"min_value\": 1000}");

        Assert.Equal("Notify Slack on Won Opportunity", rule.Name);
        Assert.Equal("opportunity.won", rule.TriggerEvent);
        Assert.Equal(AutomationActionType.Webhook, rule.ActionType);
        Assert.Equal("{\"url\": \"https://hooks.slack.com/...\"}", rule.ActionConfigJson);
        Assert.Equal("{\"min_value\": 1000}", rule.ConditionJson);
        Assert.True(rule.IsEnabled);

        rule.Disable();
        Assert.False(rule.IsEnabled);

        rule.Enable();
        Assert.True(rule.IsEnabled);
    }
}
