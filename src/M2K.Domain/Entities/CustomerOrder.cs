using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;
using M2K.Domain.Exceptions;

namespace M2K.Domain.Entities;

/// <summary>
/// One order or appointment request that came from the public catalog. It lives on the operational belt
/// (Recebido → Em preparo → Pronto → Concluído) and never enters the sales pipeline.
/// </summary>
public class CustomerOrder : TenantAuditableEntity
{
    public const int MaxTextLength = 2000;

    public Guid? LeadId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerPhone { get; private set; } = string.Empty;

    /// <summary>"pickup", "delivery" or "service".</summary>
    public string Kind { get; private set; } = "pickup";

    public OrderStatus Status { get; private set; }
    public decimal Total { get; private set; }
    public string Currency { get; private set; } = "BRL";

    /// <summary>One line per item, as shown to the customer: "2x Pizza — R$ 80,00 (sem cebola)".</summary>
    public string ItemsText { get; private set; } = string.Empty;
    public int ItemCount { get; private set; }

    /// <summary>Delivery address, pickup point or the service place, in plain text.</summary>
    public string? FulfillmentText { get; private set; }
    public string? PaymentLabel { get; private set; }
    public string PaymentStatus { get; private set; } = "Pending";
    public string? PaymentMethod { get; private set; }
    public decimal? PaidAmount { get; private set; }
    public DateTimeOffset? PaidAtUtc { get; private set; }
    public decimal DeliveryFreightAmount { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset? ScheduledAt { get; private set; }
    public string? ServiceModality { get; private set; }
    public DateTimeOffset StatusChangedAtUtc { get; private set; }

    private CustomerOrder() { }

    public CustomerOrder(
        Guid tenantId,
        Guid? leadId,
        string customerName,
        string customerPhone,
        string kind,
        decimal total,
        string currency,
        string itemsText,
        int itemCount,
        string? fulfillmentText,
        string? paymentLabel,
        string? notes,
        DateTimeOffset? scheduledAt,
        string? serviceModality,
        decimal deliveryFreightAmount = 0m) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        LeadId = leadId;
        CustomerName = Guard.AgainstNullOrWhiteSpace(customerName, nameof(customerName)).Trim();
        CustomerPhone = (customerPhone ?? string.Empty).Trim();
        Kind = kind is "delivery" or "service" ? kind : "pickup";
        Guard.AgainstNegative(total, nameof(total));
        Total = total;
        Currency = string.IsNullOrWhiteSpace(currency) ? "BRL" : currency.Trim().ToUpperInvariant();
        ItemsText = Cut(itemsText) ?? string.Empty;
        ItemCount = itemCount;
        FulfillmentText = Cut(fulfillmentText);
        PaymentLabel = Cut(paymentLabel, 120);
        PaymentMethod = !string.IsNullOrWhiteSpace(paymentLabel) ? NormalizePaymentMethod(paymentLabel) : null;
        PaymentStatus = "Pending";
        DeliveryFreightAmount = deliveryFreightAmount > 0m ? deliveryFreightAmount : ParseFreightFromText(fulfillmentText);
        Notes = Cut(notes);
        ScheduledAt = scheduledAt;
        ServiceModality = Cut(serviceModality, 30);
        Status = OrderStatus.Received;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        StatusChangedAtUtc = DateTimeOffset.UtcNow;
    }

    /// <summary>Moves one step along the belt (forward or back), cancels, or brings a cancelled order back to "Recebido".</summary>
    public void MoveTo(OrderStatus target, DateTimeOffset now)
    {
        if (target == Status) return;

        var allowed = target switch
        {
            OrderStatus.Cancelled => Status != OrderStatus.Completed,
            OrderStatus.Received => Status is OrderStatus.Preparing or OrderStatus.Cancelled,
            OrderStatus.Preparing => Status is OrderStatus.Received or OrderStatus.Ready,
            OrderStatus.Ready => Status is OrderStatus.Preparing or OrderStatus.Completed,
            OrderStatus.Completed => Status == OrderStatus.Ready,
            _ => false
        };
        if (!allowed)
            throw new DomainException($"Não é possível mover o pedido de {Status} para {target}.");

        Status = target;
        StatusChangedAtUtc = now;
    }

    /// <summary>Marks this order as paid in the daily cash register.</summary>
    public void MarkAsPaid(string paymentMethod, decimal? paidAmount = null, DateTimeOffset? now = null)
    {
        var normalized = NormalizePaymentMethod(paymentMethod);
        PaymentStatus = "Paid";
        PaymentMethod = normalized;
        PaidAmount = paidAmount.HasValue && paidAmount.Value >= 0 ? paidAmount.Value : Total;
        PaidAtUtc = now ?? DateTimeOffset.UtcNow;
        PaymentLabel = FormatPaymentLabel(normalized);
    }

    /// <summary>Changes the payment method recorded for this order (e.g. customer changed mind at counter).</summary>
    public void ChangePaymentMethod(string paymentMethod)
    {
        var normalized = NormalizePaymentMethod(paymentMethod);
        PaymentMethod = normalized;
        PaymentLabel = FormatPaymentLabel(normalized);
    }

    /// <summary>Adjusts the order value with a mandatory reason note.</summary>
    public void AdjustValue(decimal newTotal, string reason, DateTimeOffset? now = null)
    {
        Guard.AgainstNegative(newTotal, nameof(newTotal));
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("O motivo do ajuste é obrigatório.");

        var oldTotal = Total;
        Total = newTotal;
        if (PaymentStatus == "Paid")
        {
            PaidAmount = newTotal;
        }

        var entry = $"[Ajuste de R$ {oldTotal:F2} para R$ {newTotal:F2}: {reason.Trim()}]";
        Notes = string.IsNullOrWhiteSpace(Notes) ? entry : $"{Notes}\n{entry}";
    }

    public static string NormalizePaymentMethod(string? method)
    {
        var m = (method ?? string.Empty).Trim().ToLowerInvariant();
        return m switch
        {
            "pix" => "pix",
            "money" or "cash" or "dinheiro" => "money",
            "debit_card" or "debit" or "debito" or "cartao_debito" => "debit_card",
            "credit_card" or "credit" or "credito" or "cartao_credito" => "credit_card",
            _ => string.IsNullOrWhiteSpace(method) ? "money" : method.Trim().ToLowerInvariant()
        };
    }

    public static string FormatPaymentLabel(string? method)
    {
        return NormalizePaymentMethod(method) switch
        {
            "pix" => "Pix",
            "money" => "Dinheiro",
            "debit_card" => "Cartão Débito",
            "credit_card" => "Cartão Crédito",
            _ => method ?? "Outro"
        };
    }

    public decimal GetEffectiveFreight()
    {
        if (DeliveryFreightAmount > 0m) return DeliveryFreightAmount;
        return ParseFreightFromText(FulfillmentText);
    }

    public void SetDeliveryFreight(decimal freightAmount)
    {
        Guard.AgainstNegative(freightAmount, nameof(freightAmount));
        DeliveryFreightAmount = freightAmount;
    }

    public static decimal ParseFreightFromText(string? fulfillmentText)
    {
        if (string.IsNullOrWhiteSpace(fulfillmentText)) return 0m;
        var idx = fulfillmentText.IndexOf("(frete ", StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return 0m;
        var rest = fulfillmentText[(idx + 7)..].TrimStart();
        var token = new string(rest.TakeWhile(c => char.IsDigit(c) || c is '.' or ',').ToArray());
        if (string.IsNullOrWhiteSpace(token)) return 0m;
        var normalized = token.Replace(',', '.');
        return decimal.TryParse(normalized, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var val) && val >= 0m
            ? val
            : 0m;
    }

    private static string? Cut(string? value, int max = MaxTextLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = value.Trim();
        return text.Length > max ? text[..max] : text;
    }
}
