using System.Text.RegularExpressions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Messaging;

/// <summary>The merchant's own view of this month's WhatsApp consumption.</summary>
public sealed record WhatsAppUsageDto(
    string Period,
    int UsedCount,
    int Tier1Limit,
    decimal Tier1Rate,
    decimal Tier2Rate,
    decimal Tier1Cost,
    decimal Tier2Cost,
    decimal TotalCost,
    int Percentage,
    string Channel,
    bool AllowOverquota,
    /// <summary>ok (under 80%), warning (80% to 99%), limit (reached the band) or over (already in the excess band).</summary>
    string Level);

public static class QuotaLevels
{
    public static string Of(int used, int limit)
    {
        if (limit <= 0) return used > 0 ? "over" : "ok";
        if (used > limit) return "over";
        if (used == limit) return "limit";
        return used * 100 >= limit * 80 ? "warning" : "ok";
    }

    /// <summary>Share of the first band already used, as a whole percent (it can pass 100 when there is excess).</summary>
    public static int Percentage(int used, int limit) =>
        limit <= 0 ? (used > 0 ? 100 : 0) : (int)Math.Floor(used * 100d / limit);
}

public sealed record GetWhatsAppUsageQuery : IRequest<OperationResult<WhatsAppUsageDto>>;

public sealed class GetWhatsAppUsageQueryHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<GetWhatsAppUsageQuery, OperationResult<WhatsAppUsageDto>>
{
    public async Task<OperationResult<WhatsAppUsageDto>> Handle(GetWhatsAppUsageQuery request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<WhatsAppUsageDto>.Failure(OperationError.Unauthorized("Nenhuma empresa ativa."));

        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return OperationResult<WhatsAppUsageDto>.Failure(OperationError.NotFound("Empresa não encontrada."));

        var now = DateTimeOffset.UtcNow;
        var used = await MessageUsageRecorder.CurrentCountAsync(db, tenantId, now, cancellationToken);
        var quota = MessageQuota.Calculate(used, tenant.MessageTier1Limit, tenant.MessageTier1Rate, tenant.MessageTier2Rate);
        return OperationResult<WhatsAppUsageDto>.Success(new WhatsAppUsageDto(
            MessageQuota.PeriodOf(now), quota.Used, quota.Tier1Limit, quota.Tier1Rate, quota.Tier2Rate,
            quota.Tier1Cost, quota.Tier2Cost, quota.Total, QuotaLevels.Percentage(quota.Used, quota.Tier1Limit),
            tenant.WhatsappChannel, tenant.AllowOverquota, QuotaLevels.Of(quota.Used, quota.Tier1Limit)));
    }
}

public sealed record BillingRowDto(
    Guid TenantId,
    string Name,
    string Slug,
    string Channel,
    int Messages,
    int Tier1Count,
    int Tier2Count,
    decimal Tier1Cost,
    decimal Tier2Cost,
    decimal Total);

public sealed record BillingTotalsDto(int Tenants, int Messages, decimal Tier1Cost, decimal Tier2Cost, decimal Total);

public sealed record BillingSummaryDto(string Period, IReadOnlyList<BillingRowDto> Rows, BillingTotalsDto Totals);

/// <summary>SuperAdmin month-end closing: what every active tenant owes for its Meta messages in one month.</summary>
public sealed record GetMessagingBillingSummaryQuery(string? Period) : IRequest<OperationResult<BillingSummaryDto>>;

public sealed partial class GetMessagingBillingSummaryQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetMessagingBillingSummaryQuery, OperationResult<BillingSummaryDto>>
{
    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex PeriodRegex();

    public async Task<OperationResult<BillingSummaryDto>> Handle(GetMessagingBillingSummaryQuery request, CancellationToken cancellationToken)
    {
        var period = string.IsNullOrWhiteSpace(request.Period) ? MessageQuota.PeriodOf(DateTimeOffset.UtcNow) : request.Period.Trim();
        if (!PeriodRegex().IsMatch(period))
            return OperationResult<BillingSummaryDto>.Failure(OperationError.Validation("Use o período no formato AAAA-MM, por exemplo 2026-11."));

        var tenants = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.IsActive)
            .Select(t => new { t.Id, t.Name, t.Slug, t.WhatsappChannel, t.MessageTier1Limit, t.MessageTier1Rate, t.MessageTier2Rate })
            .ToListAsync(cancellationToken);
        var usage = await db.TenantMessageUsages.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.Period == period)
            .ToDictionaryAsync(u => u.TenantId, u => u.MessageCount, cancellationToken);

        var rows = tenants.Select(t =>
        {
            var q = MessageQuota.Calculate(usage.GetValueOrDefault(t.Id), t.MessageTier1Limit, t.MessageTier1Rate, t.MessageTier2Rate);
            return new BillingRowDto(t.Id, t.Name, t.Slug, t.WhatsappChannel, q.Used, q.Tier1Count, q.Tier2Count, q.Tier1Cost, q.Tier2Cost, q.Total);
        })
        .OrderByDescending(r => r.Total).ThenBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

        var totals = new BillingTotalsDto(rows.Count, rows.Sum(r => r.Messages), rows.Sum(r => r.Tier1Cost), rows.Sum(r => r.Tier2Cost), rows.Sum(r => r.Total));
        return OperationResult<BillingSummaryDto>.Success(new BillingSummaryDto(period, rows, totals));
    }
}
