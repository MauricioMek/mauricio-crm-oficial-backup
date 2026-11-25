using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

/// <summary>
/// Represents a customer company (empresa) in the multi-tenant SaaS.
/// This is the root of tenant isolation; it is not itself tenant-scoped.
/// Business modules (CRM, leads, etc.) will reference tenants via ITenantEntity.
/// </summary>
public class Tenant : AuditableEntity
{
    public Tenant(Guid id) : base(id) { }
    public Tenant() : base() { }

    /// <summary>Display name of the company.</summary>
    public required string Name { get; set; }

    /// <summary>Unique, URL-friendly identifier used for routing/subdomains.</summary>
    public required string Slug { get; set; }

    /// <summary>Primary contact email for the organization.</summary>
    public string? PrimaryEmail { get; set; }

    /// <summary>Official WhatsApp used by the public catalog (digits, with country code).</summary>
    public string? WhatsappNumber { get; set; }

    /// <summary>Whether the tenant is active. Inactive tenants are blocked from access.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>White-label primary brand color (#RRGGBB).</summary>
    public string PrimaryColorHex { get; set; } = "#10b981";

    /// <summary>Accent color of the public catalog. Null means the catalog follows <see cref="PrimaryColorHex"/>.</summary>
    public string? CatalogPrimaryColorHex { get; set; }

    /// <summary>Theme (dark/light) of the public catalog only. Null means the catalog follows <see cref="ThemeMode"/>.</summary>
    public string? CatalogThemeMode { get; set; }

    /// <summary>When false, no inbound WhatsApp message gets an automatic AI reply.</summary>
    public bool WhatsappAiEnabled { get; set; } = true;

    /// <summary>Company instructions appended to the WhatsApp assistant prompt. Empty uses the CRM default.</summary>
    public string? WhatsappAiInstructions { get; set; }

    /// <summary>Comma-separated days 0 (Sunday) to 6. Null means every day.</summary>
    public string? WhatsappServiceDays { get; set; }

    /// <summary>Local opening time HH:mm in America/Sao_Paulo. Null with end null means always open.</summary>
    public string? WhatsappServiceStart { get; set; }

    /// <summary>Local closing time HH:mm in America/Sao_Paulo.</summary>
    public string? WhatsappServiceEnd { get; set; }

    /// <summary>Where customers collect pickup orders. Shown in the public catalog and on the order.</summary>
    public string? PickupAddress { get; set; }

    /// <summary>Quoted only when the customer asks about wait time. Null means not informed.</summary>
    public int? PickupEstimateMinutes { get; set; }

    /// <summary>Quoted only when the customer asks about wait time. Null means not informed.</summary>
    public int? DeliveryEstimateMinutes { get; set; }

    /// <summary>8-digit origin ZIP used to quote delivery. Empty disables freight.</summary>
    public string? DeliveryOriginZipCode { get; set; }

    /// <summary>Flat fee included before extra kilometers.</summary>
    public decimal DeliveryBaseFee { get; set; }

    /// <summary>Kilometers already covered by the base fee.</summary>
    public decimal DeliveryFranchiseKm { get; set; }

    /// <summary>Price charged for each kilometer above the franchise. Zero disables freight.</summary>
    public decimal DeliveryPricePerKm { get; set; }

    /// <summary>Opening line the owner writes for the assistant. Empty uses the default greeting.</summary>
    public string? AiWelcomeMessage { get; set; }

    /// <summary>Owner or manager WhatsApp that receives human-handoff alerts. Digits only.</summary>
    public string? OwnerAlertPhone { get; set; }

    /// <summary>When false, a handoff still mutes the AI but does not message the owner.</summary>
    public bool EnableHumanHandoffAlerts { get; set; } = true;

    /// <summary>Comma-separated national WhatsApp numbers that never receive automatic AI replies.</summary>
    public string? WhatsappIgnoredNumbers { get; set; }

    /// <summary>Active WhatsApp channel: evolution (QR code through n8n) or meta (official Cloud API).</summary>
    public string WhatsappChannel { get; set; } = "evolution";

    /// <summary>Meta Cloud API phone number id; also how an incoming webhook finds its tenant.</summary>
    public string? MetaPhoneNumberId { get; set; }

    /// <summary>Messaging price policy: the first MessageTier1Limit messages of the month cost MessageTier1Rate each, the rest MessageTier2Rate.</summary>
    public int MessageTier1Limit { get; set; } = MessageQuota.DefaultTier1Limit;
    public decimal MessageTier1Rate { get; set; } = MessageQuota.DefaultTier1Rate;
    public decimal MessageTier2Rate { get; set; } = MessageQuota.DefaultTier2Rate;

    /// <summary>When false, automatic Meta sending stops at the end of the first band (quota_exceeded) and only manual service continues.</summary>
    public bool AllowOverquota { get; set; } = true;

    /// <summary>Homologation switch: while true the AI answers only the numbers in <see cref="WhatsappAiTestNumbers"/>.</summary>
    public bool WhatsappAiTestMode { get; set; }

    /// <summary>Comma-separated national WhatsApp numbers allowed to talk to the AI while the test mode is on.</summary>
    public string? WhatsappAiTestNumbers { get; set; }

    /// <summary>Optional white-label secondary brand color (#RRGGBB).</summary>
    public string? SecondaryColorHex { get; set; }

    /// <summary>Optional white-label logo (absolute http(s) URL).</summary>
    public string? LogoUrl { get; set; }

    /// <summary>White-label interface theme (dark or light).</summary>
    public string ThemeMode { get; set; } = "dark";

    /// <summary>Commercial subscription tier.</summary>
    public PlanTier Plan { get; set; } = PlanTier.Basic;

    /// <summary>Active module allocation bitmask.</summary>
    public PlanModule EnabledModules { get; set; } = PlanCatalog.GetDefaultModulesForTier(PlanTier.Basic);

    /// <summary>Memberships linked to this company.</summary>
    public ICollection<TenantMembership> Memberships { get; set; } = new List<TenantMembership>();

    /// <summary>Verifies whether this tenant has operational access to a specific module.</summary>
    public bool HasModuleAccess(PlanModule module) => EnabledModules.HasFlag(module);

    /// <summary>Updates commercial plan and synchronizes active modules.</summary>
    public void ChangePlan(PlanTier newPlan, PlanModule? customModules = null)
    {
        Plan = newPlan;
        EnabledModules = PlanCatalog.EnsureCoreProduct(newPlan == PlanTier.Custom && customModules.HasValue
            ? customModules.Value
            : PlanCatalog.GetDefaultModulesForTier(newPlan));
    }

    /// <summary>Enables an individual add-on module.</summary>
    public void EnableModule(PlanModule module) => EnabledModules |= module;

    /// <summary>Disables an individual module.</summary>
    public void DisableModule(PlanModule module)
    {
        if (module is PlanModule.Ai or PlanModule.Catalog) return;
        EnabledModules &= ~module;
    }
}
