using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class CrmForm : TenantAuditableEntity
{
    public string Title { get; private set; }
    public string Slug { get; private set; }
    public string PublicToken { get; private set; }
    public bool IsActive { get; private set; }
    public Guid? TargetPipelineId { get; private set; }
    public Guid? TargetStageId { get; private set; }
    public string FieldsJson { get; private set; }
    public int SubmissionsCount { get; private set; }

    #pragma warning disable CS8618
    private CrmForm() { }
    #pragma warning restore CS8618

    public CrmForm(
        string title,
        string slug,
        string fieldsJson,
        Guid? targetPipelineId = null,
        Guid? targetStageId = null,
        string? publicToken = null) : base(Guid.NewGuid())
    {
        Title = Guard.AgainstNullOrWhiteSpace(title, nameof(title));
        Slug = Guard.AgainstNullOrWhiteSpace(slug, nameof(slug)).ToLowerInvariant().Trim();
        FieldsJson = Guard.AgainstNullOrWhiteSpace(fieldsJson, nameof(fieldsJson));
        PublicToken = string.IsNullOrWhiteSpace(publicToken)
            ? SecureCodeGenerator.GenerateAlphaNumeric(24)
            : publicToken.Trim();
        IsActive = true;
        TargetPipelineId = targetPipelineId;
        TargetStageId = targetStageId;
        SubmissionsCount = 0;
    }

    public void Update(string title, string slug, Guid? targetPipelineId, Guid? targetStageId, string fieldsJson)
    {
        Title = Guard.AgainstNullOrWhiteSpace(title, nameof(title));
        Slug = Guard.AgainstNullOrWhiteSpace(slug, nameof(slug)).ToLowerInvariant().Trim();
        FieldsJson = Guard.AgainstNullOrWhiteSpace(fieldsJson, nameof(fieldsJson));
        TargetPipelineId = targetPipelineId;
        TargetStageId = targetStageId;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void IncrementSubmissionsCount() => SubmissionsCount++;
}
