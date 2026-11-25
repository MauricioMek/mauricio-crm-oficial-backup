using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Exceptions;

namespace M2K.Domain.Entities;

public class Pipeline : TenantAuditableEntity
{
    public string Name { get; private set; }
    public bool IsActive { get; private set; }
    
    private readonly List<PipelineStage> _stages = new();
    public IReadOnlyCollection<PipelineStage> Stages => _stages.AsReadOnly();

    #pragma warning disable CS8618
    private Pipeline() { } // EF Core
    #pragma warning restore CS8618

    public Pipeline(string name) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        IsActive = true;
    }

    public PipelineStage AddStage(string name, int orderIndex)
    {
        if (_stages.Any(s => s.OrderIndex == orderIndex))
        {
            throw new DomainException($"A stage with order {orderIndex} already exists in this pipeline.");
        }

        var stage = new PipelineStage(Id, name, orderIndex);
        _stages.Add(stage);
        return stage;
    }

    public void ReorderStage(Guid stageId, int newOrderIndex)
    {
        var ordered = _stages.OrderBy(s => s.OrderIndex).ToList();
        var stage = ordered.FirstOrDefault(s => s.Id == stageId);
        if (stage == null)
            throw new DomainException("Stage not found.");

        if (newOrderIndex < 0 || newOrderIndex >= ordered.Count)
            throw new DomainException($"Order index must be between 0 and {ordered.Count - 1}.");

        ordered.Remove(stage);
        ordered.Insert(newOrderIndex, stage);
        for (var index = 0; index < ordered.Count; index++)
            ordered[index].Update(ordered[index].Name, index);
    }

    public void ParkStageOrdersForReorder()
    {
        var ordered = _stages.OrderBy(s => s.OrderIndex).ToList();
        for (var index = 0; index < ordered.Count; index++)
            ordered[index].UpdateForReorder(ordered[index].Name, -ordered.Count + index);
    }

    public void RenameStage(Guid stageId, string newName)
    {
        var stage = _stages.FirstOrDefault(s => s.Id == stageId);
        if (stage == null)
            throw new DomainException("Stage not found.");

        stage.Update(newName, stage.OrderIndex);
    }

    public void UpdateName(string name)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
