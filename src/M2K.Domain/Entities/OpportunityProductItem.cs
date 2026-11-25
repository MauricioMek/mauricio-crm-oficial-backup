using Foundation.Core.Utilities;
using Foundation.Domain.Primitives;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class OpportunityProductItem : TenantAuditableEntity
{
    public Guid OpportunityId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public string Currency { get; private set; }
    public string? Notes { get; private set; }

    public decimal TotalAmount => Quantity * UnitPrice;
    public Money TotalPrice => new(TotalAmount, Currency);

    #pragma warning disable CS8618
    private OpportunityProductItem() { }
    #pragma warning restore CS8618

    public OpportunityProductItem(
        Guid opportunityId,
        Guid productId,
        decimal quantity,
        decimal unitPrice,
        string currency = "BRL",
        string? notes = null) : base(Guid.NewGuid())
    {
        if (opportunityId == Guid.Empty) throw new ArgumentException("Opportunity ID cannot be empty.", nameof(opportunityId));
        if (productId == Guid.Empty) throw new ArgumentException("Product ID cannot be empty.", nameof(productId));
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        Guard.AgainstNegative(unitPrice, nameof(unitPrice));

        OpportunityId = opportunityId;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Currency = string.IsNullOrWhiteSpace(currency) ? "BRL" : currency.Trim().ToUpperInvariant();
        Notes = notes?.Trim();
    }

    public void Update(decimal quantity, decimal unitPrice, string? notes)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        Guard.AgainstNegative(unitPrice, nameof(unitPrice));

        Quantity = quantity;
        UnitPrice = unitPrice;
        Notes = notes?.Trim();
    }
}
