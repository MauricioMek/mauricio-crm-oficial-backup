using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

public class AutomationRule : TenantAuditableEntity
{
    public string Name { get; private set; }
    public string TriggerEvent { get; private set; }
    public string? ConditionJson { get; private set; }
    public AutomationActionType ActionType { get; private set; }
    public string ActionConfigJson { get; private set; }
    public bool IsEnabled { get; private set; }

    #pragma warning disable CS8618
    private AutomationRule() { }
    #pragma warning restore CS8618

    public AutomationRule(
        string name,
        string triggerEvent,
        AutomationActionType actionType,
        string actionConfigJson,
        string? conditionJson = null) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name)).Trim();
        TriggerEvent = Guard.AgainstNullOrWhiteSpace(triggerEvent, nameof(triggerEvent)).Trim();
        ActionType = actionType;
        ActionConfigJson = Guard.AgainstNullOrWhiteSpace(actionConfigJson, nameof(actionConfigJson)).Trim();
        ConditionJson = conditionJson?.Trim();
        IsEnabled = true;
    }

    public void Update(
        string name,
        string triggerEvent,
        AutomationActionType actionType,
        string actionConfigJson,
        string? conditionJson = null)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name)).Trim();
        TriggerEvent = Guard.AgainstNullOrWhiteSpace(triggerEvent, nameof(triggerEvent)).Trim();
        ActionType = actionType;
        ActionConfigJson = Guard.AgainstNullOrWhiteSpace(actionConfigJson, nameof(actionConfigJson)).Trim();
        ConditionJson = conditionJson?.Trim();
    }

    public void Enable()
    {
        IsEnabled = true;
    }

    public void Disable()
    {
        IsEnabled = false;
    }
}
