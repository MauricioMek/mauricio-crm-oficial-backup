using M2K.Domain.Common;
using M2K.Domain.Exceptions;

namespace M2K.Domain.Entities;

/// <summary>
/// What the team knows about one customer of a tenant, anchored by the customer key (the WhatsApp match key,
/// or "lead-{id}" for a lead without a valid phone). Orders and leads stay where they are; this only holds the
/// attendant's preference notes ("prefere manhã", "sem cebola").
/// </summary>
public class CustomerProfile : TenantAuditableEntity
{
    public const int MaxNotesLength = 1000;
    public const int MaxKeyLength = 40;

    public string CustomerKey { get; private set; } = string.Empty;
    public string? PreferenceNotes { get; private set; }

    private CustomerProfile() { }

    public CustomerProfile(Guid tenantId, string customerKey) : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(customerKey) || customerKey.Length > MaxKeyLength)
            throw new DomainException("Chave de cliente inválida.");

        TenantId = tenantId;
        CustomerKey = customerKey;
    }

    public void SetNotes(string? notes)
    {
        var value = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (value is { Length: > MaxNotesLength })
            throw new DomainException($"As anotações passam de {MaxNotesLength} caracteres.");

        PreferenceNotes = value;
    }
}
