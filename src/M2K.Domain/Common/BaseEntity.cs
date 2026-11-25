using Foundation.Domain.Primitives;

namespace M2K.Domain.Common;

/// <summary>
/// Base type for all domain entities. Inherits from Foundation's AggregateRoot,
/// providing identity equality, immutable ID semantics, and built-in domain events
/// (Raise / DrainDomainEvents) for event-driven automations and webhooks (e.g. n8n).
/// </summary>
public abstract class BaseEntity : AggregateRoot<Guid>
{
    protected BaseEntity(Guid id) : base(id)
    {
    }

    protected BaseEntity() : base(Guid.NewGuid())
    {
    }
}
