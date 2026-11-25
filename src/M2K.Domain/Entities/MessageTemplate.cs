using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

public class MessageTemplate : TenantAuditableEntity
{
    public string Name { get; private set; }
    public CommunicationChannel Channel { get; private set; }
    public string? Subject { get; private set; }
    public string Content { get; private set; }
    public string? Category { get; private set; }
    public bool IsActive { get; private set; }

    #pragma warning disable CS8618
    private MessageTemplate() { }
    #pragma warning restore CS8618

    public MessageTemplate(
        string name,
        CommunicationChannel channel,
        string content,
        string? subject = null,
        string? category = null) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name)).Trim();
        Channel = channel;
        Content = Guard.AgainstNullOrWhiteSpace(content, nameof(content)).Trim();
        Subject = subject?.Trim();
        Category = category?.Trim();
        IsActive = true;
    }

    public void Update(string name, string content, string? subject, string? category)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name)).Trim();
        Content = Guard.AgainstNullOrWhiteSpace(content, nameof(content)).Trim();
        Subject = subject?.Trim();
        Category = category?.Trim();
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
