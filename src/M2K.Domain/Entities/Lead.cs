using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;
using M2K.Domain.Events;
using M2K.Domain.Exceptions;

namespace M2K.Domain.Entities;

public class Lead : TenantAuditableEntity
{
    public string Name { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? CompanyName { get; private set; }
    public string? Source { get; private set; }
    public LeadStatus Status { get; private set; }
    public string? Notes { get; private set; }

    #pragma warning disable CS8618
    private Lead() { } // EF Core
    #pragma warning restore CS8618

    public Lead(string name, string? email, string? phone, string? companyName = null, string? source = null) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        Email = email?.Trim();
        Phone = phone?.Trim();
        CompanyName = companyName?.Trim();
        Source = string.IsNullOrWhiteSpace(source) ? null : source.Trim();
        Status = LeadStatus.New;
        
        Raise(new LeadCreated(Id));
    }

    public void Qualify()
    {
        if (Status == LeadStatus.Converted)
            throw new DomainException("Cannot qualify a lead that is already converted.");
            
        if (Status == LeadStatus.Lost)
            throw new DomainException("Cannot qualify a lost lead.");

        if (Status != LeadStatus.Qualified)
        {
            Status = LeadStatus.Qualified;
            Raise(new LeadQualified(Id));
        }
    }

    public void Convert()
    {
        if (Status == LeadStatus.Converted)
            throw new DomainException("Lead is already converted.");

        Status = LeadStatus.Converted;
        Raise(new LeadConverted(Id, Name, Email, Phone, CompanyName));
    }

    public void MarkAsLost(string? reason)
    {
        if (Status == LeadStatus.Converted)
            throw new DomainException("Cannot mark a converted lead as lost.");

        Status = LeadStatus.Lost;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Notes = string.IsNullOrWhiteSpace(Notes) ? reason : $"{Notes}\nLost Reason: {reason}";
        }
    }

    public void UpdateContactInfo(string? email, string? phone, string? companyName)
    {
        Email = email?.Trim();
        Phone = phone?.Trim();
        CompanyName = companyName?.Trim();
    }

    public void UpdateName(string name)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
    }

    public void UpdateDetails(string name, string? email, string? phone, string? companyName, string? notes = null)
    {
        UpdateName(name);
        UpdateContactInfo(email, phone, companyName);
        if (notes != null)
        {
            Notes = notes.Trim();
        }
    }

    public void MarkAsContacted()
    {
        if (Status == LeadStatus.Converted)
            throw new DomainException("Cannot contact a lead that is already converted.");

        if (Status == LeadStatus.Lost)
            throw new DomainException("Cannot contact a lost lead.");

        Status = LeadStatus.Contacted;
    }

    public void Disqualify(string? reason = null)
    {
        MarkAsLost(reason);
    }
}
