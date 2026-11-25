namespace M2K.Domain.Common;

/// <summary>What a tenant owes for the WhatsApp (Meta) messages sent in one month.</summary>
public sealed record MessageQuotaResult(
    int Used,
    int Tier1Limit,
    int Tier1Count,
    int Tier2Count,
    decimal Tier1Rate,
    decimal Tier2Rate,
    decimal Tier1Cost,
    decimal Tier2Cost,
    decimal Total,
    int Tier1Remaining)
{
    public bool InTier2 => Tier2Count > 0;
}

/// <summary>Two-band pricing: the first <c>tier1Limit</c> messages cost <c>tier1Rate</c> each, the rest cost <c>tier2Rate</c>.</summary>
public static class MessageQuota
{
    public const int DefaultTier1Limit = 1800;
    public const decimal DefaultTier1Rate = 0.20m;
    public const decimal DefaultTier2Rate = 0.35m;

    public static MessageQuotaResult Calculate(int used, int tier1Limit, decimal tier1Rate, decimal tier2Rate)
    {
        used = Math.Max(0, used);
        tier1Limit = Math.Max(0, tier1Limit);
        tier1Rate = Math.Max(0m, tier1Rate);
        tier2Rate = Math.Max(0m, tier2Rate);

        var tier1 = Math.Min(used, tier1Limit);
        var tier2 = used - tier1;
        var cost1 = decimal.Round(tier1 * tier1Rate, 2, MidpointRounding.AwayFromZero);
        var cost2 = decimal.Round(tier2 * tier2Rate, 2, MidpointRounding.AwayFromZero);
        return new MessageQuotaResult(used, tier1Limit, tier1, tier2, tier1Rate, tier2Rate, cost1, cost2, cost1 + cost2, Math.Max(0, tier1Limit - used));
    }

    /// <summary>Month key used by the usage counter, in Brasília time (for example 2026-11).</summary>
    public static string PeriodOf(DateTimeOffset moment) =>
        moment.ToOffset(TimeSpan.FromHours(-3)).ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
}
