using M2K.Application.Features.Customers;
using M2K.Application.Features.Orders;
using M2K.Domain.Entities;

namespace M2K.Application.Features.Cash;

public record CashOrderDto(
    Guid Id,
    string Code,
    Guid? LeadId,
    string CustomerName,
    string? Phone,
    string? WhatsappPhone,
    string Kind,
    string Status,
    decimal Total,
    string Currency,
    string PaymentStatus,
    string? PaymentMethod,
    string? PaymentLabel,
    decimal? PaidAmount,
    DateTimeOffset? PaidAtUtc,
    IReadOnlyList<string> Items,
    int ItemCount,
    string? FulfillmentText,
    string? Notes,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset StatusChangedAtUtc);

public record DailyCashSummaryDto(
    decimal TotalPix,
    decimal TotalDinheiro,
    decimal TotalDebito,
    decimal TotalCredito,
    decimal TotalPendente,
    decimal TotalGeral,
    int PendingCount,
    int PaidCount);

public record DailyCashReportDto(
    string ReferenceDate,
    DailyCashSummaryDto Summary,
    IReadOnlyList<CashOrderDto> PendingOrders,
    IReadOnlyList<CashOrderDto> PaidOrders);

public record MarkAllPaidResultDto(
    int PaidOrdersCount,
    DailyCashReportDto Report);

public static class CashMappingExtensions
{
    public static readonly TimeSpan Utc3Offset = TimeSpan.FromHours(-3);

    public static DateOnly GetTodayBrasilia() =>
        DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(Utc3Offset).DateTime);

    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtc, string DateString) GetDayUtcRange(DateOnly? date)
    {
        var nowUtc3 = DateTimeOffset.UtcNow.ToOffset(Utc3Offset);
        var refDate = date ?? DateOnly.FromDateTime(nowUtc3.DateTime);
        var startLocal = refDate.ToDateTime(TimeOnly.MinValue);
        var startUtc3 = new DateTimeOffset(startLocal, Utc3Offset);
        var startUtc = startUtc3.ToUniversalTime();
        var endUtc = startUtc.AddDays(1);
        return (startUtc, endUtc, refDate.ToString("yyyy-MM-dd"));
    }

    public static CashOrderDto ToDto(CustomerOrder o) => new(
        o.Id,
        o.Id.ToString("N")[..6].ToUpperInvariant(),
        o.LeadId,
        o.CustomerName,
        CustomerKeys.Display(o.CustomerPhone),
        CustomerKeys.WhatsappNumber(o.CustomerPhone),
        o.Kind,
        OrderStatusNames.ToName(o.Status),
        o.Total,
        o.Currency,
        string.IsNullOrWhiteSpace(o.PaymentStatus) ? "Pending" : o.PaymentStatus,
        o.PaymentMethod ?? (!string.IsNullOrWhiteSpace(o.PaymentLabel) ? CustomerOrder.NormalizePaymentMethod(o.PaymentLabel) : null),
        o.PaymentLabel,
        o.PaidAmount,
        o.PaidAtUtc,
        o.ItemsText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        o.ItemCount,
        o.FulfillmentText,
        o.Notes,
        o.CreatedAtUtc,
        o.StatusChangedAtUtc);

    public static DailyCashReportDto BuildReport(
        string dateString,
        IReadOnlyList<CustomerOrder> orders)
    {
        var dtos = orders.Select(ToDto).ToList();
        var pending = dtos.Where(o => o.PaymentStatus != "Paid").ToList();
        var paid = dtos.Where(o => o.PaymentStatus == "Paid").ToList();

        var totalPix = paid.Where(o => o.PaymentMethod == "pix").Sum(o => o.PaidAmount ?? o.Total);
        var totalDinheiro = paid.Where(o => o.PaymentMethod == "money").Sum(o => o.PaidAmount ?? o.Total);
        var totalDebito = paid.Where(o => o.PaymentMethod == "debit_card").Sum(o => o.PaidAmount ?? o.Total);
        var totalCredito = paid.Where(o => o.PaymentMethod == "credit_card").Sum(o => o.PaidAmount ?? o.Total);
        var totalPendente = pending.Sum(o => o.Total);
        var totalGeral = totalPix + totalDinheiro + totalDebito + totalCredito;

        var summary = new DailyCashSummaryDto(
            decimal.Round(totalPix, 2),
            decimal.Round(totalDinheiro, 2),
            decimal.Round(totalDebito, 2),
            decimal.Round(totalCredito, 2),
            decimal.Round(totalPendente, 2),
            decimal.Round(totalGeral, 2),
            pending.Count,
            paid.Count);

        return new DailyCashReportDto(dateString, summary, pending, paid);
    }
}
