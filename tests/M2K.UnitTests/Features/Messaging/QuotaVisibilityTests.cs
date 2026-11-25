using System.Net;
using System.Text;
using M2K.Application.Features.Messaging;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using M2K.Infrastructure.WhatsApp;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace M2K.UnitTests.Features.Messaging;

public class QuotaVisibilityTests
{
    private const string PhoneId = "109876543210987";
    private static string ThisMonth => MessageQuota.PeriodOf(DateTimeOffset.UtcNow);

    private static Tenant NewTenant(string name, string channel = "meta", bool active = true, string? phoneId = null)
    {
        var tenant = new Tenant(Guid.NewGuid()) { Name = name, Slug = name.ToLowerInvariant().Replace(' ', '-'), IsActive = active, WhatsappChannel = channel, MetaPhoneNumberId = phoneId };
        return tenant;
    }

    private static TenantMessageUsage Usage(Guid tenantId, int count, string? period = null)
    {
        var row = new TenantMessageUsage(tenantId, period ?? ThisMonth);
        row.Add(count);
        return row;
    }

    // ---- alert levels

    [Theory]
    [InlineData(0, 1800, "ok")]
    [InlineData(1439, 1800, "ok")]
    [InlineData(1440, 1800, "warning")]   // exactly 80%
    [InlineData(1799, 1800, "warning")]
    [InlineData(1800, 1800, "limit")]     // exactly 100%
    [InlineData(1801, 1800, "over")]
    [InlineData(5, 0, "over")]
    [InlineData(0, 0, "ok")]
    public void LevelsFollowTheEightyAndHundredPercentRules(int used, int limit, string level)
    {
        Assert.Equal(level, QuotaLevels.Of(used, limit));
    }

    [Theory]
    [InlineData(0, 1800, 0)]
    [InlineData(900, 1800, 50)]
    [InlineData(1799, 1800, 99)]
    [InlineData(1800, 1800, 100)]
    [InlineData(2700, 1800, 150)]
    [InlineData(3, 0, 100)]
    public void PercentageIsTheShareOfTheFirstBand(int used, int limit, int percent)
    {
        Assert.Equal(percent, QuotaLevels.Percentage(used, limit));
    }

    // ---- GET /api/crm/whatsapp/usage

    [Fact]
    public async Task UsageShowsOnlyTheActiveCompanyWithCostsAndPercentage()
    {
        using var db = TestDbContextFactory.Create();
        var mine = NewTenant("Minha Loja", phoneId: PhoneId);
        var other = NewTenant("Outra Loja");
        db.Tenants.AddRange(mine, other);
        db.TenantMessageUsages.Add(Usage(mine.Id, 1500));
        db.TenantMessageUsages.Add(Usage(other.Id, 9000));
        db.TenantMessageUsages.Add(Usage(mine.Id, 700, "2020-01")); // an old month never leaks into this one
        await db.SaveChangesAsync();

        var result = await new GetWhatsAppUsageQueryHandler(db, new TestTenantContext().AsOwner(mine.Id))
            .Handle(new GetWhatsAppUsageQuery(), CancellationToken.None);

        var usage = result.Value!;
        Assert.Equal(ThisMonth, usage.Period);
        Assert.Equal(1500, usage.UsedCount);
        Assert.Equal(1800, usage.Tier1Limit);
        Assert.Equal(0.20m, usage.Tier1Rate);
        Assert.Equal(0.35m, usage.Tier2Rate);
        Assert.Equal(300.00m, usage.Tier1Cost);
        Assert.Equal(0m, usage.Tier2Cost);
        Assert.Equal(300.00m, usage.TotalCost);
        Assert.Equal(83, usage.Percentage);
        Assert.Equal("warning", usage.Level);
        Assert.Equal("meta", usage.Channel);
        Assert.True(usage.AllowOverquota);
    }

    [Fact]
    public async Task UsageInTheExcessBandChargesTierTwoAndFlagsOver()
    {
        using var db = TestDbContextFactory.Create();
        var tenant = NewTenant("Loja Cheia");
        db.Tenants.Add(tenant);
        db.TenantMessageUsages.Add(Usage(tenant.Id, 2000));
        await db.SaveChangesAsync();

        var usage = (await new GetWhatsAppUsageQueryHandler(db, new TestTenantContext().AsOwner(tenant.Id))
            .Handle(new GetWhatsAppUsageQuery(), CancellationToken.None)).Value!;

        Assert.Equal(360.00m, usage.Tier1Cost);
        Assert.Equal(70.00m, usage.Tier2Cost);
        Assert.Equal(430.00m, usage.TotalCost);
        Assert.Equal(111, usage.Percentage);
        Assert.Equal("over", usage.Level);
    }

    [Fact]
    public async Task QrCodeCompaniesReportTheEvolutionChannelAndNoUsage()
    {
        using var db = TestDbContextFactory.Create();
        var tenant = NewTenant("Loja QR", channel: "evolution");
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var usage = (await new GetWhatsAppUsageQueryHandler(db, new TestTenantContext().AsOwner(tenant.Id))
            .Handle(new GetWhatsAppUsageQuery(), CancellationToken.None)).Value!;

        Assert.Equal("evolution", usage.Channel);
        Assert.Equal(0, usage.UsedCount);
        Assert.Equal("ok", usage.Level);
    }

    [Fact]
    public async Task UsageNeedsAnActiveCompany()
    {
        using var db = TestDbContextFactory.Create();

        var result = await new GetWhatsAppUsageQueryHandler(db, new TestTenantContext())
            .Handle(new GetWhatsAppUsageQuery(), CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    // ---- overquota policy

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static MetaWhatsAppService Service(M2K.Application.Common.Interfaces.IApplicationDbContext db, StubHandler handler, string? token = "EAAG-token") =>
        new(db, new StubFactory(handler),
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["WhatsApp:Meta:AccessToken"] = token }).Build(),
            NullLogger<MetaWhatsAppService>.Instance);

    private static async Task<Tenant> SeedMetaTenantAsync(M2K.Application.Common.Interfaces.IApplicationDbContext db, int used, bool allowOverquota, int limit = 1800)
    {
        var tenant = NewTenant("Loja Meta", phoneId: PhoneId);
        tenant.AllowOverquota = allowOverquota;
        tenant.MessageTier1Limit = limit;
        db.Tenants.Add(tenant);
        if (used > 0) db.TenantMessageUsages.Add(Usage(tenant.Id, used));
        await db.SaveChangesAsync();
        return tenant;
    }

    private const string OkBody = """{"messages":[{"id":"wamid.OUT"}]}""";

    [Fact]
    public async Task WithoutPermissionToExceedTheAutomaticSendStopsAtTheLimit()
    {
        using var db = TestDbContextFactory.Create();
        var tenant = await SeedMetaTenantAsync(db, used: 1800, allowOverquota: false);
        var handler = new StubHandler(HttpStatusCode.OK, OkBody);

        var result = await Service(db, handler).SendTextAsync(tenant.Id, "11988887777", "oi");

        Assert.True(result.IsFailure);
        Assert.Equal("quota_exceeded", result.Error!.Code);
        Assert.Contains("atendimento manual", result.Error.Message);
        Assert.Equal(0, handler.Calls);
        Assert.Equal(1800, (await db.TenantMessageUsages.IgnoreQueryFilters().SingleAsync()).MessageCount); // nothing was charged
    }

    [Fact]
    public async Task WithoutPermissionToExceedTheLastMessageOfTheBandStillGoesOut()
    {
        using var db = TestDbContextFactory.Create();
        var tenant = await SeedMetaTenantAsync(db, used: 1799, allowOverquota: false);
        var handler = new StubHandler(HttpStatusCode.OK, OkBody);

        var result = await Service(db, handler).SendTextAsync(tenant.Id, "11988887777", "oi");

        Assert.True(result.IsSuccess);
        Assert.Equal(1, handler.Calls);
        Assert.Equal(1800, (await db.TenantMessageUsages.IgnoreQueryFilters().SingleAsync()).MessageCount);
    }

    [Fact]
    public async Task WithPermissionToExceedMessagesKeepGoingAndAreChargedInTierTwo()
    {
        using var db = TestDbContextFactory.Create();
        var tenant = await SeedMetaTenantAsync(db, used: 1800, allowOverquota: true);
        var handler = new StubHandler(HttpStatusCode.OK, OkBody);

        var result = await Service(db, handler).SendTextAsync(tenant.Id, "11988887777", "oi");

        Assert.True(result.IsSuccess);
        var count = (await db.TenantMessageUsages.IgnoreQueryFilters().SingleAsync()).MessageCount;
        Assert.Equal(1801, count);
        var quota = MessageQuota.Calculate(count, tenant.MessageTier1Limit, tenant.MessageTier1Rate, tenant.MessageTier2Rate);
        Assert.Equal(1, quota.Tier2Count);
        Assert.Equal(0.35m, quota.Tier2Cost);
    }

    [Fact]
    public async Task AnotherMonthsUsageDoesNotBlockTheNewMonth()
    {
        using var db = TestDbContextFactory.Create();
        var tenant = NewTenant("Loja Meta", phoneId: PhoneId);
        tenant.AllowOverquota = false;
        db.Tenants.Add(tenant);
        db.TenantMessageUsages.Add(Usage(tenant.Id, 5000, "2020-01"));
        await db.SaveChangesAsync();
        var handler = new StubHandler(HttpStatusCode.OK, OkBody);

        var result = await Service(db, handler).SendTextAsync(tenant.Id, "11988887777", "oi");

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task AdminCanSwitchTheOverquotaPolicy()
    {
        using var db = TestDbContextFactory.Create();
        var tenant = await SeedMetaTenantAsync(db, used: 0, allowOverquota: true);

        var saved = await new UpdateTenantMessagingCommandHandler(db)
            .Handle(new UpdateTenantMessagingCommand(tenant.Id, "meta", PhoneId, 1800, 0.20m, 0.35m, AllowOverquota: false), CancellationToken.None);

        Assert.True(saved.IsSuccess);
        Assert.False(saved.Value!.AllowOverquota);
        Assert.False((await db.Tenants.IgnoreQueryFilters().SingleAsync()).AllowOverquota);
    }

    // ---- month-end closing

    [Fact]
    public async Task ClosingListsEveryActiveCompanyWithTierCostsAndTheGrandTotal()
    {
        using var db = TestDbContextFactory.Create();
        var big = NewTenant("Zeta Grande"); // 2000 messages: 360.00 + 70.00
        var small = NewTenant("Alfa Pequena"); // 100 messages: 20.00
        var idle = NewTenant("Beta Parada", channel: "evolution"); // no usage
        var suspended = NewTenant("Gama Suspensa", active: false);
        var custom = NewTenant("Delta Custom");
        custom.MessageTier1Limit = 100; custom.MessageTier1Rate = 0.10m; custom.MessageTier2Rate = 0.50m; // 150 messages: 10.00 + 25.00
        db.Tenants.AddRange(big, small, idle, suspended, custom);
        db.TenantMessageUsages.AddRange(Usage(big.Id, 2000), Usage(small.Id, 100), Usage(suspended.Id, 999), Usage(custom.Id, 150), Usage(big.Id, 777, "2020-01"));
        await db.SaveChangesAsync();

        var result = await new GetMessagingBillingSummaryQueryHandler(db).Handle(new GetMessagingBillingSummaryQuery(ThisMonth), CancellationToken.None);

        var summary = result.Value!;
        Assert.Equal(ThisMonth, summary.Period);
        Assert.DoesNotContain(summary.Rows, r => r.Name == "Gama Suspensa");
        Assert.Equal(["Zeta Grande", "Delta Custom", "Alfa Pequena", "Beta Parada"], summary.Rows.Select(r => r.Name)); // biggest bill first, then by name
        var zeta = summary.Rows[0];
        Assert.Equal((2000, 1800, 200, 360.00m, 70.00m, 430.00m), (zeta.Messages, zeta.Tier1Count, zeta.Tier2Count, zeta.Tier1Cost, zeta.Tier2Cost, zeta.Total));
        var delta = summary.Rows[1];
        Assert.Equal((10.00m, 25.00m, 35.00m), (delta.Tier1Cost, delta.Tier2Cost, delta.Total));
        Assert.Equal(0m, summary.Rows[3].Total);
        Assert.Equal(4, summary.Totals.Tenants);
        Assert.Equal(2250, summary.Totals.Messages);
        Assert.Equal(390.00m, summary.Totals.Tier1Cost); // 360 + 10 + 20
        Assert.Equal(95.00m, summary.Totals.Tier2Cost);  // 70 + 25
        Assert.Equal(485.00m, summary.Totals.Total);
    }

    [Fact]
    public async Task ClosingOfAnOldMonthSeesOnlyThatMonth()
    {
        using var db = TestDbContextFactory.Create();
        var tenant = NewTenant("Loja Antiga");
        db.Tenants.Add(tenant);
        db.TenantMessageUsages.AddRange(Usage(tenant.Id, 300, "2026-09"), Usage(tenant.Id, 50));
        await db.SaveChangesAsync();

        var september = (await new GetMessagingBillingSummaryQueryHandler(db).Handle(new GetMessagingBillingSummaryQuery("2026-09"), CancellationToken.None)).Value!;

        Assert.Equal(300, september.Rows.Single().Messages);
        Assert.Equal(60.00m, september.Totals.Total);
    }

    [Theory]
    [InlineData("2026-13")]
    [InlineData("2026-1")]
    [InlineData("novembro")]
    [InlineData("2026-11-01")]
    public async Task ClosingRejectsAMalformedPeriod(string period)
    {
        using var db = TestDbContextFactory.Create();

        var result = await new GetMessagingBillingSummaryQueryHandler(db).Handle(new GetMessagingBillingSummaryQuery(period), CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task ClosingWithoutAPeriodUsesTheCurrentMonth()
    {
        using var db = TestDbContextFactory.Create();

        var result = await new GetMessagingBillingSummaryQueryHandler(db).Handle(new GetMessagingBillingSummaryQuery(null), CancellationToken.None);

        Assert.Equal(ThisMonth, result.Value!.Period);
    }
}
