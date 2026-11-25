using Foundation.Core.Utilities;
using Foundation.Domain.Primitives;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class CustomFieldValue : TenantAuditableEntity
{
    public Guid DefinitionId { get; private set; }
    public CustomFieldDefinition? Definition { get; private set; }
    public string EntityType { get; private set; }
    public Guid EntityId { get; private set; }
    public string? Value { get; private set; }

    #pragma warning disable CS8618
    private CustomFieldValue() { }
    #pragma warning restore CS8618

    public CustomFieldValue(
        Guid definitionId,
        string entityType,
        Guid entityId,
        string? value) : base(Guid.NewGuid())
    {
        if (definitionId == Guid.Empty)
        {
            throw new ArgumentException("Definition ID cannot be empty.", nameof(definitionId));
        }

        if (entityId == Guid.Empty)
        {
            throw new ArgumentException("Entity ID cannot be empty.", nameof(entityId));
        }

        DefinitionId = definitionId;
        EntityType = Guard.AgainstNullOrWhiteSpace(entityType, nameof(entityType)).Trim();
        EntityId = entityId;
        Value = value?.Trim();
    }

    public void SetValue(string? value)
    {
        Value = value?.Trim();
    }
}
