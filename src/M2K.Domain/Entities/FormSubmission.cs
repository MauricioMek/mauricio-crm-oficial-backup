using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class FormSubmission : TenantAuditableEntity
{
    public Guid FormId { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public string PayloadJson { get; private set; }
    public Guid? CreatedLeadId { get; private set; }

    #pragma warning disable CS8618
    private FormSubmission() { }
    #pragma warning restore CS8618

    public FormSubmission(
        Guid formId,
        DateTimeOffset submittedAtUtc,
        string payloadJson,
        Guid? createdLeadId = null) : base(Guid.NewGuid())
    {
        if (formId == Guid.Empty) throw new ArgumentException("Form ID cannot be empty.", nameof(formId));
        FormId = formId;
        SubmittedAtUtc = submittedAtUtc;
        PayloadJson = Guard.AgainstNullOrWhiteSpace(payloadJson, nameof(payloadJson));
        CreatedLeadId = createdLeadId;
    }

    public void AssociateLead(Guid leadId)
    {
        if (leadId == Guid.Empty) throw new ArgumentException("Lead ID cannot be empty.", nameof(leadId));
        CreatedLeadId = leadId;
    }
}
