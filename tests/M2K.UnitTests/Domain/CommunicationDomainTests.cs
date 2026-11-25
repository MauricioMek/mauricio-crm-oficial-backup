using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Domain.Exceptions;
using Xunit;

namespace M2K.UnitTests.Domain;

public class CommunicationDomainTests
{
    [Fact]
    public void CommunicationMessage_Outbound_Creation_SetsDefaults()
    {
        var msg = new CommunicationMessage(
            CommunicationChannel.Email,
            MessageDirection.Outbound,
            "agent@m2k.io",
            "lead@example.com",
            "Hello, let's connect!",
            "Welcome to M2K");

        Assert.Equal(CommunicationChannel.Email, msg.Channel);
        Assert.Equal(MessageDirection.Outbound, msg.Direction);
        Assert.Equal(MessageDeliveryStatus.Pending, msg.Status);
        Assert.Equal("agent@m2k.io", msg.Sender);
        Assert.Equal("lead@example.com", msg.Recipient);
        Assert.Equal("Hello, let's connect!", msg.Body);
        Assert.Equal("Welcome to M2K", msg.Subject);
        Assert.Null(msg.SentAtUtc);
    }

    [Fact]
    public void CommunicationMessage_Inbound_Creation_SetsReceivedStatus()
    {
        var msg = new CommunicationMessage(
            CommunicationChannel.WhatsApp,
            MessageDirection.Inbound,
            "+5511999999999",
            "+5511888888888",
            "Can I get a quote?");

        Assert.Equal(CommunicationChannel.WhatsApp, msg.Channel);
        Assert.Equal(MessageDirection.Inbound, msg.Direction);
        Assert.Equal(MessageDeliveryStatus.Delivered, msg.Status);
        Assert.NotNull(msg.DeliveredAtUtc);
    }

    [Fact]
    public void CommunicationMessage_MarkSentAndDeliveredAndRead_TransitionsCorrectly()
    {
        var msg = new CommunicationMessage(
            CommunicationChannel.Email,
            MessageDirection.Outbound,
            "sales@m2k.io",
            "client@example.com",
            "Proposal attached");

        msg.MarkSent();
        Assert.Equal(MessageDeliveryStatus.Sent, msg.Status);
        Assert.NotNull(msg.SentAtUtc);

        msg.MarkDelivered();
        Assert.Equal(MessageDeliveryStatus.Delivered, msg.Status);
        Assert.NotNull(msg.DeliveredAtUtc);

        msg.MarkRead();
        Assert.Equal(MessageDeliveryStatus.Read, msg.Status);
        Assert.NotNull(msg.ReadAtUtc);
    }

    [Fact]
    public void CommunicationMessage_MarkFailed_SetsStatus()
    {
        var msg = new CommunicationMessage(
            CommunicationChannel.Sms,
            MessageDirection.Outbound,
            "12345",
            "+15551234567",
            "Verification code");

        msg.MarkFailed();
        Assert.Equal(MessageDeliveryStatus.Failed, msg.Status);
    }

    [Fact]
    public void MessageTemplate_CreationAndDeactivation()
    {
        var template = new MessageTemplate("Welcome Email", CommunicationChannel.Email, "Hello {{name}}, welcome!", "Welcome!", "Onboarding");

        Assert.Equal("Welcome Email", template.Name);
        Assert.Equal(CommunicationChannel.Email, template.Channel);
        Assert.Equal("Hello {{name}}, welcome!", template.Content);
        Assert.Equal("Welcome!", template.Subject);
        Assert.Equal("Onboarding", template.Category);
        Assert.True(template.IsActive);

        template.Deactivate();
        Assert.False(template.IsActive);

        template.Activate();
        Assert.True(template.IsActive);
    }
}
