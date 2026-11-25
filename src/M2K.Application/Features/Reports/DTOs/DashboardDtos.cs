namespace M2K.Application.Features.Reports.DTOs;

public record DashboardSummaryMetricDto(
    string Label,
    string Value,
    string Change,
    bool IsPositive,
    string Subtext);

public record DashboardFunnelStageDto(
    string Stage,
    int Count,
    string Value,
    decimal Percentage);

public record DashboardLeadSourceDto(
    string Source,
    int Count,
    decimal Percentage,
    string Color);

public record DashboardRecentEventDto(
    string Title,
    string Entity,
    string Time,
    string Type,
    string? Amount);

public record DashboardUpcomingTaskDto(
    string Title,
    string Due,
    string Priority,
    string? Assignee);

public record DashboardMetricsDto(
    List<DashboardSummaryMetricDto> Summary,
    List<DashboardFunnelStageDto> Funnel,
    List<DashboardLeadSourceDto> LeadSources,
    List<DashboardRecentEventDto> RecentEvents,
    List<DashboardUpcomingTaskDto> UpcomingTasks);
