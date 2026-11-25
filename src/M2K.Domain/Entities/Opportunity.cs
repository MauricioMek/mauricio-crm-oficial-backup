using Foundation.Core.Utilities;
using Foundation.Domain.Primitives;
using M2K.Domain.Common;
using M2K.Domain.Enums;
using M2K.Domain.Events;
using M2K.Domain.Exceptions;

namespace M2K.Domain.Entities;

public class Opportunity : TenantAuditableEntity
{
    public string Name { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "USD";
    public Money Value => new(Amount, Currency);
    public OpportunityStatus Status { get; private set; }
    public Guid PipelineId { get; private set; }
    public Guid PipelineStageId { get; private set; }
    
    // Optional links to other aggregates
    public Guid? LeadId { get; private set; }
    public Guid? ContactId { get; private set; }
    public Guid? OrganizationId { get; private set; }

    #pragma warning disable CS8618
    private Opportunity() { } // EF Core
    #pragma warning restore CS8618

    public Opportunity(
        string name, 
        Money value, 
        Guid pipelineId, 
        Guid pipelineStageId,
        Guid? leadId = null,
        Guid? contactId = null,
        Guid? organizationId = null) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        Guard.AgainstNegative(value.Amount, nameof(value));
        Amount = value.Amount;
        Currency = value.Currency;
        PipelineId = pipelineId;
        PipelineStageId = pipelineStageId;
        LeadId = leadId;
        ContactId = contactId;
        OrganizationId = organizationId;
        Status = OpportunityStatus.Open;

        Raise(new OpportunityCreated(Id));
    }

    public Opportunity(
        string name,
        decimal amount,
        Guid pipelineId,
        Guid pipelineStageId,
        Guid? leadId = null,
        Guid? contactId = null,
        Guid? organizationId = null,
        string currency = "USD")
        : this(name, new Money(amount, currency), pipelineId, pipelineStageId, leadId, contactId, organizationId)
    {
    }

    public void Reopen()
    {
        if (Status == OpportunityStatus.Open)
            return;

        Status = OpportunityStatus.Open;
        Raise(new OpportunityReopened(Id));
    }

    public void ChangeStage(Guid newStageId)
    {
        if (Status != OpportunityStatus.Open)
        {
            Reopen();
        }

        if (PipelineStageId == newStageId)
            return;

        var oldStageId = PipelineStageId;
        PipelineStageId = newStageId;
        Raise(new OpportunityStageChanged(Id, oldStageId, newStageId));
    }

    public void MarkAsWon()
    {
        if (Status == OpportunityStatus.Won)
            throw new DomainException("Opportunity is already won.");

        Status = OpportunityStatus.Won;
        Raise(new OpportunityWon(Id));
    }

    public void MarkAsLost(string reason)
    {
        if (Status == OpportunityStatus.Lost)
            throw new DomainException("Opportunity is already lost.");

        Guard.AgainstNullOrWhiteSpace(reason, nameof(reason));

        Status = OpportunityStatus.Lost;
        Raise(new OpportunityLost(Id, reason));
    }

    public void UpdateValue(Money newValue)
    {
        Guard.AgainstNegative(newValue.Amount, nameof(newValue));
        Amount = newValue.Amount;
        Currency = newValue.Currency;
    }

    public void UpdateDetails(string name, Money value)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        UpdateValue(value);
    }

    public void UpdateAssociations(Guid? contactId, Guid? organizationId)
    {
        ContactId = contactId;
        OrganizationId = organizationId;
    }
}
