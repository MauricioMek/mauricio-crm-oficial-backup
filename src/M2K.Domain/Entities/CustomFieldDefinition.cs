using Foundation.Core.Utilities;
using Foundation.Domain.Primitives;
using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

public class CustomFieldDefinition : TenantAuditableEntity
{
    public string EntityType { get; private set; }
    public string FieldKey { get; private set; }
    public string Label { get; private set; }
    public CustomFieldType DataType { get; private set; }
    public bool IsRequired { get; private set; }
    public string? OptionsJson { get; private set; }
    public string? DefaultValue { get; private set; }

    #pragma warning disable CS8618
    private CustomFieldDefinition() { }
    #pragma warning restore CS8618

    public CustomFieldDefinition(
        string entityType,
        string fieldKey,
        string label,
        CustomFieldType dataType,
        bool isRequired = false,
        string? optionsJson = null,
        string? defaultValue = null) : base(Guid.NewGuid())
    {
        EntityType = Guard.AgainstNullOrWhiteSpace(entityType, nameof(entityType)).Trim();
        FieldKey = Guard.AgainstNullOrWhiteSpace(fieldKey, nameof(fieldKey)).Trim().ToLowerInvariant();
        Label = Guard.AgainstNullOrWhiteSpace(label, nameof(label)).Trim();
        DataType = dataType;
        IsRequired = isRequired;
        OptionsJson = string.IsNullOrWhiteSpace(optionsJson) ? null : optionsJson.Trim();
        DefaultValue = string.IsNullOrWhiteSpace(defaultValue) ? null : defaultValue.Trim();
    }

    public void Update(string label, bool isRequired, string? optionsJson, string? defaultValue)
    {
        Label = Guard.AgainstNullOrWhiteSpace(label, nameof(label)).Trim();
        IsRequired = isRequired;
        OptionsJson = string.IsNullOrWhiteSpace(optionsJson) ? null : optionsJson.Trim();
        DefaultValue = string.IsNullOrWhiteSpace(defaultValue) ? null : defaultValue.Trim();
    }
}
