using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class AiInteractionLog : TenantAuditableEntity
{
    public string Feature { get; private set; }
    public string Prompt { get; private set; }
    public string Response { get; private set; }
    public int TokensUsed { get; private set; }
    public long LatencyMs { get; private set; }
    public Guid? LeadId { get; private set; }
    public Guid? ContactId { get; private set; }

    #pragma warning disable CS8618
    private AiInteractionLog() { }
    #pragma warning restore CS8618

    public AiInteractionLog(
        string feature,
        string prompt,
        string response,
        int tokensUsed,
        long latencyMs,
        Guid? leadId = null,
        Guid? contactId = null) : base(Guid.NewGuid())
    {
        Feature = Guard.AgainstNullOrWhiteSpace(feature, nameof(feature)).Trim();
        Prompt = Guard.AgainstNullOrWhiteSpace(prompt, nameof(prompt)).Trim();
        Response = Guard.AgainstNullOrWhiteSpace(response, nameof(response)).Trim();
        TokensUsed = Math.Max(0, tokensUsed);
        LatencyMs = Math.Max(0, latencyMs);
        LeadId = leadId;
        ContactId = contactId;
    }
}
