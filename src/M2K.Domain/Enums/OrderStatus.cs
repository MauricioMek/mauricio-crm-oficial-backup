namespace M2K.Domain.Enums;

/// <summary>Operational stages of an order from the public catalog (the daily belt, not the sales funnel).</summary>
public enum OrderStatus
{
    Received = 0,
    Preparing = 1,
    Ready = 2,
    Completed = 3,
    Cancelled = 4
}
