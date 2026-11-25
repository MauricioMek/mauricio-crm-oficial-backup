using M2K.Domain.Common;
using M2K.Domain.Exceptions;

namespace M2K.Domain.Entities;

public class ProductCategory : TenantAuditableEntity
{
    public const int MaxNameLength = 100;
    public const int MaxImageUrlLength = 2048;
    public const int MaxDisplayOrder = 100_000;

    public string Name { get; private set; } = string.Empty;
    public string? ImageUrl { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    private ProductCategory() { }

    public ProductCategory(string name, string? imageUrl = null, int displayOrder = 0)
        : base(Guid.NewGuid())
    {
        Update(name, imageUrl, displayOrder);
        IsActive = true;
    }

    public void Update(string name, string? imageUrl, int displayOrder)
    {
        var value = (name ?? string.Empty).Trim();
        if (value.Length is < 1 or > MaxNameLength)
            throw new DomainException($"O nome da categoria deve ter entre 1 e {MaxNameLength} caracteres.");
        if (displayOrder is < 0 or > MaxDisplayOrder)
            throw new DomainException($"A ordem de exibição deve ficar entre 0 e {MaxDisplayOrder}.");
        if (imageUrl is { Length: > MaxImageUrlLength })
            throw new DomainException("A URL da imagem da categoria é longa demais.");

        Name = value;
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        DisplayOrder = displayOrder;
    }

    public void SetActive(bool isActive) => IsActive = isActive;
}
