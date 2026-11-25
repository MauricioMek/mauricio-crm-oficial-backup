using M2K.Domain.Enums;

namespace M2K.Domain.Common;

/// <summary>
/// Domain catalog defining the commercial tiers and their default module allocations.
/// Pure domain logic with zero external dependencies.
/// </summary>
public static class PlanCatalog
{
    /// <summary>
    /// The three commercial plans are Start (Basic), Pro (Professional) and Enterprise (Master). The enum names stay
    /// because they are stored in the database; Custom only exists for legacy rows and is not sold.
    /// </summary>
    public static string DisplayName(PlanTier tier) => tier switch
    {
        PlanTier.Basic => "Start",
        PlanTier.Professional => "Pro",
        PlanTier.Master => "Enterprise",
        _ => "Personalizado"
    };

    /// <summary>The plans a SuperAdmin can sell.</summary>
    public static readonly PlanTier[] SellableTiers = [PlanTier.Basic, PlanTier.Professional, PlanTier.Master];

    /// <summary>
    /// Resolves the default active modules included in a given commercial tier.
    /// </summary>
    public static PlanModule GetDefaultModulesForTier(PlanTier tier) => tier switch
    {
        PlanTier.Basic =>
            PlanModule.CoreCrm |
            PlanModule.Scheduling |
            PlanModule.Ai |
            PlanModule.Catalog,

        PlanTier.Professional =>
            PlanModule.CoreCrm |
            PlanModule.Scheduling |
            PlanModule.Communication |
            PlanModule.Forms |
            PlanModule.Catalog |
            PlanModule.Storage |
            PlanModule.Customization |
            PlanModule.Ai |
            PlanModule.Alerts |
            PlanModule.Pipeline |
            PlanModule.BrandColors |
            PlanModule.AiTone,

        PlanTier.Master =>
            PlanModule.All,

        PlanTier.Custom =>
            PlanModule.CoreCrm |
            PlanModule.Ai |
            PlanModule.Catalog,

        _ => PlanModule.CoreCrm | PlanModule.Ai | PlanModule.Catalog
    };

    /// <summary>Every commercial plan includes 24h AI and the public catalog. These bits cannot be sold separately or removed.</summary>
    public static PlanModule EnsureCoreProduct(PlanModule modules) => modules | PlanModule.Ai | PlanModule.Catalog;

    /// <summary>Custom welcome message, tone and exception rules. Basic keeps the standard prompt.</summary>
    public static bool AllowsAdvancedAi(PlanTier tier) => tier is PlanTier.Professional or PlanTier.Master or PlanTier.Custom;

    /// <summary>Owner WhatsApp alerts for human handoff and completed orders.</summary>
    public static bool AllowsOwnerAlerts(PlanTier tier) => AllowsAdvancedAi(tier);

    /// <summary>
    /// Checks if a module is nominally included in the default distribution of a tier.
    /// </summary>
    public static bool IsModuleIncluded(PlanTier tier, PlanModule module)
    {
        var defaults = GetDefaultModulesForTier(tier);
        return defaults.HasFlag(module);
    }
}
