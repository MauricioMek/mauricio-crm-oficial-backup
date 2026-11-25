using M2K.Application.Features.Reports.DTOs;
using Xunit;

namespace M2K.UnitTests.Domain;

public class ReportingDomainTests
{
    [Fact]
    public void DashboardMetricsDto_Instantiates_WithAllCollections()
    {
        var summary = new List<DashboardSummaryMetricDto>
        {
            new("Active Leads", "42", "+10%", true, "Recent")
        };
        var funnel = new List<DashboardFunnelStageDto>
        {
            new("Discovery", 10, "R$ 50.000,00", 25.0m)
        };
        var leadSources = new List<DashboardLeadSourceDto>
        {
            new("Ads", 15, 35, "#10b981")
        };
        var recentEvents = new List<DashboardRecentEventDto>
        {
            new("Call finished", "Timeline", "Hoje", "call", null)
        };
        var upcomingTasks = new List<DashboardUpcomingTaskDto>
        {
            new("Follow-up", "Amanhã", "high", "Sales Team")
        };

        var dto = new DashboardMetricsDto(summary, funnel, leadSources, recentEvents, upcomingTasks);

        Assert.Single(dto.Summary);
        Assert.Single(dto.Funnel);
        Assert.Single(dto.LeadSources);
        Assert.Single(dto.RecentEvents);
        Assert.Single(dto.UpcomingTasks);
    }

    [Fact]
    public void SalesReportDto_Instantiates_WithAllSections()
    {
        var overview = new ReportOverviewDto("R$ 120.000,00", "R$ 12.000,00", "28.5%", "15 dias");
        var sourcesRoi = new List<ReportSourceRoiDto>
        {
            new("Inbound", 100, 20, "R$ 80.000,00", "20%")
        };
        var funnelStages = new List<ReportFunnelStageDto>
        {
            new("Prospect", 50, "10%")
        };
        var lossReasons = new List<ReportLossReasonDto>
        {
            new("Preço", "50%")
        };

        var report = new SalesReportDto(overview, sourcesRoi, funnelStages, lossReasons);

        Assert.Equal("R$ 120.000,00", report.Overview.TotalRevenue);
        Assert.Single(report.SourcesRoi);
        Assert.Single(report.FunnelStages);
        Assert.Single(report.LossReasons);
    }
}
