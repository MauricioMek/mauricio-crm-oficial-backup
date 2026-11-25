namespace M2K.Application.Features.Reports.DTOs;

public record ReportOverviewDto(
    string TotalRevenue,
    string AvgDealSize,
    string WinRate,
    string SalesCycleDays);

public record ReportSourceRoiDto(
    string Source,
    int Leads,
    int WonDeals,
    string Revenue,
    string ConversionRate);

public record ReportFunnelStageDto(
    string Stage,
    int Count,
    string DropoffRate);

public record ReportLossReasonDto(
    string Reason,
    string Percentage);

public record SalesReportDto(
    ReportOverviewDto Overview,
    List<ReportSourceRoiDto> SourcesRoi,
    List<ReportFunnelStageDto> FunnelStages,
    List<ReportLossReasonDto> LossReasons);

public sealed record DailySalesPaymentMethodDto(
    string Method,
    string Label,
    decimal Amount,
    int OrdersCount,
    decimal Percentage);

public sealed record DailySalesOrderRowDto(
    Guid Id,
    string Code,
    string CustomerName,
    string CustomerPhone,
    string Kind,
    string Status,
    string PaymentStatus,
    string PaymentMethod,
    string PaymentLabel,
    decimal Total,
    decimal PaidAmount,
    decimal FreightAmount,
    IReadOnlyList<string> Items,
    DateTimeOffset CreatedAtUtc);

public sealed record DailySalesReportDto(
    string ReferenceDate,
    int OrdersSubmittedCount,
    int OrdersCount,
    int PaidOrdersCount,
    int PendingOrdersCount,
    int CancelledOrdersCount,
    decimal TotalSalesAmount,
    decimal PaidAmount,
    decimal PendingAmount,
    decimal CancelledAmount,
    decimal AverageTicket,
    decimal DeliveryFreightAmount,
    decimal ServicesTotal,
    decimal ProductsTotal,
    IReadOnlyList<DailySalesPaymentMethodDto> PaymentMethods,
    IReadOnlyList<DailySalesOrderRowDto> Orders);

public sealed record MonthlySalesDaySummaryDto(
    string Date,
    int OrdersCount,
    int PaidOrdersCount,
    int CancelledOrdersCount,
    decimal TotalSalesAmount,
    decimal PaidAmount,
    decimal PendingAmount,
    decimal DeliveryFreightAmount,
    decimal ServicesTotal,
    decimal ProductsTotal,
    decimal AverageTicket);

public sealed record MonthlySalesSummaryDto(
    int Year,
    int Month,
    int OrdersCount,
    int PaidOrdersCount,
    int CancelledOrdersCount,
    decimal TotalSalesAmount,
    decimal PaidAmount,
    decimal PendingAmount,
    decimal DeliveryFreightAmount,
    decimal ServicesTotal,
    decimal ProductsTotal,
    decimal AverageTicket,
    IReadOnlyList<MonthlySalesDaySummaryDto> Days);
