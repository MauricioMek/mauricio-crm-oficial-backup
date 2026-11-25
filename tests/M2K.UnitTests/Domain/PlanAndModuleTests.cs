using M2K.Domain.Common;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.UnitTests.Domain;

public class PlanAndModuleTests
{
    [Fact]
    public void PlanCatalog_BasicTier_ShouldIncludeOnlyBasicModules()
    {
        var modules = PlanCatalog.GetDefaultModulesForTier(PlanTier.Basic);

        Assert.True(modules.HasFlag(PlanModule.CoreCrm));
        Assert.True(modules.HasFlag(PlanModule.Scheduling));

        // Advanced modules should not be in Basic
        Assert.True(modules.HasFlag(PlanModule.Ai));
        Assert.True(modules.HasFlag(PlanModule.Catalog));
        Assert.False(modules.HasFlag(PlanModule.Forms));
        Assert.False(modules.HasFlag(PlanModule.Reports));
    }

    [Fact]
    public void PlanCatalog_ProfessionalTier_ShouldIncludeCommunicationAndCatalog()
    {
        var modules = PlanCatalog.GetDefaultModulesForTier(PlanTier.Professional);

        Assert.True(modules.HasFlag(PlanModule.CoreCrm));
        Assert.True(modules.HasFlag(PlanModule.Scheduling));
        Assert.True(modules.HasFlag(PlanModule.Communication));
        Assert.True(modules.HasFlag(PlanModule.Forms));
        Assert.True(modules.HasFlag(PlanModule.Catalog));
        Assert.True(modules.HasFlag(PlanModule.Storage));
        Assert.True(modules.HasFlag(PlanModule.Customization));
        Assert.True(modules.HasFlag(PlanModule.Ai));
        Assert.False(modules.HasFlag(PlanModule.Automation));
    }

    [Fact]
    public void PlanCatalog_MasterTier_ShouldIncludeAllOperationalModules()
    {
        var modules = PlanCatalog.GetDefaultModulesForTier(PlanTier.Master);

        Assert.True(modules.HasFlag(PlanModule.CoreCrm));
        Assert.True(modules.HasFlag(PlanModule.Automation));
        Assert.True(modules.HasFlag(PlanModule.Ai));
        Assert.True(modules.HasFlag(PlanModule.Integrations));
    }

    [Fact]
    public void ThreePlans_StartProAndEnterprise_HaveTheAgreedFeatureGates()
    {
        var start = PlanCatalog.GetDefaultModulesForTier(PlanTier.Basic);
        var pro = PlanCatalog.GetDefaultModulesForTier(PlanTier.Professional);
        var enterprise = PlanCatalog.GetDefaultModulesForTier(PlanTier.Master);

        // Start: storefront, clients, schedule and the standard AI. No alerts, brand colors, funnel, tone or reports.
        Assert.True(start.HasFlag(PlanModule.Catalog) && start.HasFlag(PlanModule.CoreCrm) && start.HasFlag(PlanModule.Scheduling) && start.HasFlag(PlanModule.Ai));
        foreach (var locked in new[] { PlanModule.Alerts, PlanModule.BrandColors, PlanModule.Pipeline, PlanModule.AiTone, PlanModule.Reports, PlanModule.Team, PlanModule.Automation })
            Assert.False(start.HasFlag(locked), locked.ToString());

        // Pro: Start plus the four sellable features, still without reports, team or advanced automation.
        Assert.True(pro.HasFlag(start));
        foreach (var included in new[] { PlanModule.Alerts, PlanModule.BrandColors, PlanModule.Pipeline, PlanModule.AiTone })
            Assert.True(pro.HasFlag(included), included.ToString());
        foreach (var locked in new[] { PlanModule.Reports, PlanModule.Team, PlanModule.Automation, PlanModule.Integrations })
            Assert.False(pro.HasFlag(locked), locked.ToString());

        // Enterprise: everything.
        Assert.Equal(PlanModule.All, enterprise);
    }

    [Fact]
    public void ThereAreExactlyThreeSellablePlansWithCommercialNames()
    {
        Assert.Equal([PlanTier.Basic, PlanTier.Professional, PlanTier.Master], PlanCatalog.SellableTiers);
        Assert.Equal(["Start", "Pro", "Enterprise"], PlanCatalog.SellableTiers.Select(PlanCatalog.DisplayName));
    }

    [Fact]
    public void Tenant_ChangePlanToStart_DropsTheProFeatures()
    {
        var tenant = new Tenant { Name = "Empresa Gama", Slug = "gama" };
        tenant.ChangePlan(PlanTier.Professional);
        Assert.True(tenant.HasModuleAccess(PlanModule.Alerts) && tenant.HasModuleAccess(PlanModule.Pipeline));

        tenant.ChangePlan(PlanTier.Basic);

        Assert.False(tenant.HasModuleAccess(PlanModule.Alerts));
        Assert.False(tenant.HasModuleAccess(PlanModule.Pipeline));
        Assert.True(tenant.HasModuleAccess(PlanModule.Ai) && tenant.HasModuleAccess(PlanModule.Catalog));
    }

    [Fact]
    public void Tenant_DefaultPlan_ShouldBeBasicWithBasicModules()
    {
        var tenant = new Tenant { Name = "Empresa Alpha", Slug = "alpha" };

        Assert.Equal(PlanTier.Basic, tenant.Plan);
        Assert.True(tenant.HasModuleAccess(PlanModule.CoreCrm));
        Assert.True(tenant.HasModuleAccess(PlanModule.Scheduling));
        Assert.True(tenant.HasModuleAccess(PlanModule.Ai));
        Assert.True(tenant.HasModuleAccess(PlanModule.Catalog));
    }

    [Fact]
    public void Tenant_ChangePlan_ShouldUpdateModulesAccordingly()
    {
        var tenant = new Tenant { Name = "Empresa Beta", Slug = "beta" };

        tenant.ChangePlan(PlanTier.Master);

        Assert.Equal(PlanTier.Master, tenant.Plan);
        Assert.True(tenant.HasModuleAccess(PlanModule.Ai));
        Assert.True(tenant.HasModuleAccess(PlanModule.Automation));
    }

    [Fact]
    public void Tenant_CustomModules_CanEnableAndDisableIndividually()
    {
        var tenant = new Tenant { Name = "Empresa Custom", Slug = "custom" };

        tenant.DisableModule(PlanModule.Ai);
        tenant.DisableModule(PlanModule.Catalog);
        Assert.True(tenant.HasModuleAccess(PlanModule.Ai));
        Assert.True(tenant.HasModuleAccess(PlanModule.Catalog));

        tenant.ChangePlan(PlanTier.Custom, PlanModule.CoreCrm);
        Assert.True(tenant.HasModuleAccess(PlanModule.Ai));
        Assert.True(tenant.HasModuleAccess(PlanModule.Catalog));
        Assert.False(PlanCatalog.AllowsOwnerAlerts(PlanTier.Basic));
        Assert.True(PlanCatalog.AllowsAdvancedAi(PlanTier.Professional));
        Assert.True(PlanCatalog.AllowsOwnerAlerts(PlanTier.Master));
    }
}
