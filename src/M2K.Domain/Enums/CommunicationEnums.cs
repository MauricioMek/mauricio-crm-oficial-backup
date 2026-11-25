namespace M2K.Domain.Enums;

public enum CommunicationChannel
{
    WhatsApp = 1,
    Email = 2,
    Sms = 3,
    WebChat = 4
}

public enum MessageDirection
{
    Inbound = 1,
    Outbound = 2
}

public enum MessageDeliveryStatus
{
    Pending = 1,
    Sent = 2,
    Delivered = 3,
    Read = 4,
    Failed = 5,
    Simulated = 6
}
