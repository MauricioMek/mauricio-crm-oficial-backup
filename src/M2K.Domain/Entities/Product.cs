using Foundation.Core.Utilities;
using Foundation.Domain.Primitives;
using M2K.Domain.Common;
using M2K.Domain.Enums;
using M2K.Domain.Exceptions;

namespace M2K.Domain.Entities;

public class Product : TenantAuditableEntity
{
    public string Name { get; private set; }
    public string Sku { get; private set; }
    public string Category { get; private set; }
    public Guid? CategoryId { get; private set; }
    public ProductType Type { get; private set; }
    public decimal UnitPrice { get; private set; }
    public string Currency { get; private set; }
    public string BillingCycle { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Showcase picture: an own upload (/uploads/products/{tenant}/...) or an absolute https URL.</summary>
    public string? ImageUrl { get; private set; }

    /// <summary>Short highlight shown on the card, e.g. "Mais Vendido", "Destaque", "Promoção".</summary>
    public string? AccentLabel { get; private set; }

    /// <summary>Position in the public showcase. Lower comes first; ties fall back to category and name.</summary>
    public int DisplayOrder { get; private set; }

    /// <summary>Expected length of a service in minutes. Only services can have it.</summary>
    public int? EstimatedDurationMinutes { get; private set; }

    /// <summary>Where a service can be delivered. Empty for physical products and subscriptions.</summary>
    public ServiceModality ServiceModalities { get; private set; }

    /// <summary>What the customer must know before a service, e.g. "jejum de 8h".</summary>
    public string? PreparationNotes { get; private set; }

    public const int MaxImageUrlLength = 2048;
    public const int MaxAccentLabelLength = 40;
    public const int MaxDisplayOrder = 100_000;
    public const int MaxDurationMinutes = 1440;
    public const int MaxPreparationNotesLength = 500;

    public Money Price => new(UnitPrice, Currency);

    #pragma warning disable CS8618
    private Product() { }
    #pragma warning restore CS8618

    public Product(
        string name,
        string sku,
        string category,
        ProductType type,
        decimal unitPrice,
        string currency = "BRL",
        string billingCycle = "one-time",
        string? description = null,
        string? imageUrl = null,
        string? accentLabel = null,
        int displayOrder = 0,
        int? estimatedDurationMinutes = null) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        Sku = Guard.AgainstNullOrWhiteSpace(sku, nameof(sku)).Trim().ToUpperInvariant();
        Category = Guard.AgainstNullOrWhiteSpace(category, nameof(category));
        Type = type;
        Guard.AgainstNegative(unitPrice, nameof(unitPrice));
        UnitPrice = unitPrice;
        Currency = string.IsNullOrWhiteSpace(currency) ? "BRL" : currency.Trim().ToUpperInvariant();
        BillingCycle = string.IsNullOrWhiteSpace(billingCycle) ? "one-time" : billingCycle.Trim().ToLowerInvariant();
        Description = description?.Trim();
        IsActive = true;
        ApplyShowcase(imageUrl, accentLabel, displayOrder, estimatedDurationMinutes);
    }

    public void Update(
        string name,
        string sku,
        string category,
        ProductType type,
        decimal unitPrice,
        string currency,
        string billingCycle,
        string? description)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        Sku = Guard.AgainstNullOrWhiteSpace(sku, nameof(sku)).Trim().ToUpperInvariant();
        Category = Guard.AgainstNullOrWhiteSpace(category, nameof(category));
        Type = type;
        Guard.AgainstNegative(unitPrice, nameof(unitPrice));
        UnitPrice = unitPrice;
        Currency = string.IsNullOrWhiteSpace(currency) ? "BRL" : currency.Trim().ToUpperInvariant();
        BillingCycle = string.IsNullOrWhiteSpace(billingCycle) ? "one-time" : billingCycle.Trim().ToLowerInvariant();
        Description = description?.Trim();

        if (Type != ProductType.Service)
        {
            EstimatedDurationMinutes = null;
            ServiceModalities = ServiceModality.None;
            PreparationNotes = null;
        }
    }

    /// <summary>Sets where the service happens and any preparation the customer must follow.</summary>
    public void SetServiceDetails(ServiceModality modalities, string? preparationNotes)
    {
        if (Type != ProductType.Service)
            throw new DomainException("Modalidade e preparo só se aplicam a serviços.");
        if (modalities == ServiceModality.None)
            throw new DomainException("Informe ao menos uma modalidade: presencial, online ou domicílio.");
        var notes = string.IsNullOrWhiteSpace(preparationNotes) ? null : preparationNotes.Trim();
        if (notes is { Length: > MaxPreparationNotesLength })
            throw new DomainException($"As orientações passam de {MaxPreparationNotesLength} caracteres.");
        ServiceModalities = modalities;
        PreparationNotes = notes;
    }

    /// <summary>Replaces the showcase fields as a whole. Empty text clears the field.</summary>
    public void UpdateShowcase(string? imageUrl, string? accentLabel, int displayOrder, int? estimatedDurationMinutes) =>
        ApplyShowcase(imageUrl, accentLabel, displayOrder, estimatedDurationMinutes);

    private void ApplyShowcase(string? imageUrl, string? accentLabel, int displayOrder, int? estimatedDurationMinutes)
    {
        var image = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        if (image is { Length: > MaxImageUrlLength })
            throw new DomainException($"A URL da imagem passa de {MaxImageUrlLength} caracteres.");

        var accent = string.IsNullOrWhiteSpace(accentLabel) ? null : accentLabel.Trim();
        if (accent is { Length: > MaxAccentLabelLength })
            throw new DomainException($"O destaque passa de {MaxAccentLabelLength} caracteres.");

        if (displayOrder is < 0 or > MaxDisplayOrder)
            throw new DomainException($"A ordem de exibição deve ficar entre 0 e {MaxDisplayOrder}.");

        if (estimatedDurationMinutes is { } minutes)
        {
            if (Type != ProductType.Service)
                throw new DomainException("A duração estimada só se aplica a serviços.");
            if (minutes < 1 || minutes > MaxDurationMinutes)
                throw new DomainException($"A duração estimada deve ficar entre 1 e {MaxDurationMinutes} minutos.");
        }

        ImageUrl = image;
        AccentLabel = accent;
        DisplayOrder = displayOrder;
        EstimatedDurationMinutes = estimatedDurationMinutes;
    }

    public void AssignCategory(Guid categoryId, string categoryName)
    {
        CategoryId = categoryId;
        Category = Guard.AgainstNullOrWhiteSpace(categoryName, nameof(categoryName)).Trim();
    }

    public void ClearCategoryLink() => CategoryId = null;

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
