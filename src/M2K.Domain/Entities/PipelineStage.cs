using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class PipelineStage : TenantChildEntity
{
    public Guid PipelineId { get; private set; }
    public string Name { get; private set; }
    public int OrderIndex { get; private set; }

    #pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
    private PipelineStage() { } // EF Core
    #pragma warning restore CS8618

    internal PipelineStage(Guid pipelineId, string name, int orderIndex) : base(Guid.NewGuid())
    {
        PipelineId = pipelineId;
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        if (orderIndex < 0) throw new ArgumentOutOfRangeException(nameof(orderIndex));
        OrderIndex = orderIndex;
    }

    internal void Update(string name, int orderIndex)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        if (orderIndex < 0) throw new ArgumentOutOfRangeException(nameof(orderIndex));
        OrderIndex = orderIndex;
    }

    internal void UpdateForReorder(string name, int orderIndex)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        OrderIndex = orderIndex;
    }
}
