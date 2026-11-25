namespace M2K.Domain.Enums;

public enum OutboxMessageStatus
{
    Pending = 1,
    Processed = 2,
    Failed = 3
}

public enum AutomationActionType
{
    Webhook = 1,
    SendEmail = 2,
    CreateTask = 3,
    UpdateLeadStatus = 4
}
