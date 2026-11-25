namespace M2K.Domain.Enums;

public enum CrmTaskStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3
}

public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}

public enum CalendarEventType
{
    Meeting = 0,
    Call = 1,
    Demo = 2,
    FollowUp = 3,
    Internal = 4
}
