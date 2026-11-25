using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class CrmAttachment : TenantAuditableEntity
{
    public string FileName { get; private set; }
    public string ContentType { get; private set; }
    public long FileSizeBytes { get; private set; }
    public string StorageKey { get; private set; }
    public string Sha256Hash { get; private set; }
    public string? TargetEntityType { get; private set; }
    public Guid? TargetEntityId { get; private set; }
    public string? Description { get; private set; }

    #pragma warning disable CS8618
    private CrmAttachment() { }
    #pragma warning restore CS8618

    public CrmAttachment(
        string fileName,
        string contentType,
        long fileSizeBytes,
        string storageKey,
        string sha256Hash,
        string? targetEntityType = null,
        Guid? targetEntityId = null,
        string? description = null) : base(Guid.NewGuid())
    {
        FileName = Guard.AgainstNullOrWhiteSpace(fileName, nameof(fileName)).Trim();
        ContentType = Guard.AgainstNullOrWhiteSpace(contentType, nameof(contentType)).Trim().ToLowerInvariant();
        StorageKey = Guard.AgainstNullOrWhiteSpace(storageKey, nameof(storageKey)).Trim();
        Sha256Hash = Guard.AgainstNullOrWhiteSpace(sha256Hash, nameof(sha256Hash)).Trim();

        if (fileSizeBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fileSizeBytes), "File size cannot be negative.");
        }

        FileSizeBytes = fileSizeBytes;
        TargetEntityType = string.IsNullOrWhiteSpace(targetEntityType) ? null : targetEntityType.Trim();
        TargetEntityId = targetEntityId;
        Description = description?.Trim();
    }

    public void UpdateDescription(string? description)
    {
        Description = description?.Trim();
    }

    public void AttachTo(string entityType, Guid entityId)
    {
        if (entityId == Guid.Empty)
        {
            throw new ArgumentException("Entity ID cannot be empty.", nameof(entityId));
        }

        TargetEntityType = Guard.AgainstNullOrWhiteSpace(entityType, nameof(entityType)).Trim();
        TargetEntityId = entityId;
    }

    public void Detach()
    {
        TargetEntityType = null;
        TargetEntityId = null;
    }
}
