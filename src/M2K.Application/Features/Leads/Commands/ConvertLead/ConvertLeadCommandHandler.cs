using Foundation.Core.Models;
using Foundation.Domain.Primitives;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Leads.Commands.ConvertLead;

public class ConvertLeadCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<ConvertLeadCommand, OperationResult<ConvertLeadResultDto>>
{
    public async Task<OperationResult<ConvertLeadResultDto>> Handle(ConvertLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == request.LeadId, cancellationToken);
        if (lead is null)
        {
            return OperationResult<ConvertLeadResultDto>.Failure(
                OperationError.NotFound($"Lead with ID '{request.LeadId}' was not found."));
        }

        if (lead.Status == LeadStatus.Converted)
        {
            return OperationResult<ConvertLeadResultDto>.Failure(
                OperationError.Validation("Lead is already converted."));
        }

        // Validate Pipeline and Stage
        var pipelineExists = await db.Pipelines.AnyAsync(p => p.Id == request.PipelineId, cancellationToken);
        if (!pipelineExists)
        {
            return OperationResult<ConvertLeadResultDto>.Failure(
                OperationError.Validation("The specified pipeline does not exist in the current tenant."));
        }

        var stageExists = await db.PipelineStages.AnyAsync(
            s => s.Id == request.PipelineStageId && s.PipelineId == request.PipelineId,
            cancellationToken);

        if (!stageExists)
        {
            return OperationResult<ConvertLeadResultDto>.Failure(
                OperationError.Validation("The specified pipeline stage does not exist or does not belong to the specified pipeline."));
        }

        // Begin atomic transaction
        await using var transaction = await db.BeginTransactionAsync(cancellationToken);

        try
        {
            // 1. Resolve Organization
            Guid? organizationId = null;
            if (request.ExistingOrganizationId.HasValue)
            {
                var orgExists = await db.Organizations.AnyAsync(o => o.Id == request.ExistingOrganizationId.Value, cancellationToken);
                if (!orgExists)
                {
                    return OperationResult<ConvertLeadResultDto>.Failure(
                        OperationError.Validation("The specified existing organization does not exist in the current tenant."));
                }
                organizationId = request.ExistingOrganizationId.Value;
            }
            else
            {
                var targetOrgName = request.OrganizationName?.Trim();

                if (!string.IsNullOrWhiteSpace(targetOrgName))
                {
                    var organization = new Organization(targetOrgName, null, null);
                    db.Organizations.Add(organization);
                    await db.SaveChangesAsync(cancellationToken);
                    organizationId = organization.Id;
                }
            }

            // 2. Resolve Contact
            Guid? contactId = null;
            if (request.ExistingContactId.HasValue)
            {
                var contactExists = await db.Contacts.AnyAsync(c => c.Id == request.ExistingContactId.Value, cancellationToken);
                if (!contactExists)
                {
                    return OperationResult<ConvertLeadResultDto>.Failure(
                        OperationError.Validation("The specified existing contact does not exist in the current tenant."));
                }
                contactId = request.ExistingContactId.Value;
            }
            else if (request.CreateContact)
            {
                var contact = new Contact(lead.Name, lead.Email, lead.Phone, organizationId);
                db.Contacts.Add(contact);
                await db.SaveChangesAsync(cancellationToken);
                contactId = contact.Id;
            }

            // 3. Create Opportunity
            var oppName = !string.IsNullOrWhiteSpace(request.OpportunityName)
                ? request.OpportunityName.Trim()
                : $"{lead.Name} - Opportunity";

            var money = new Money(request.OpportunityAmount, request.OpportunityCurrency);
            var opportunity = new Opportunity(
                oppName,
                money,
                request.PipelineId,
                request.PipelineStageId,
                lead.Id,
                contactId,
                organizationId);

            db.Opportunities.Add(opportunity);

            // 4. Mark Lead as Converted
            lead.Convert();

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            // 5. Record Audit
            await auditService.RecordAsync(
                action: "crm.lead.convert",
                resourceType: "Lead",
                resourceId: lead.Id.ToString(),
                data: new Dictionary<string, object?>
                {
                    ["leadId"] = lead.Id,
                    ["contactId"] = contactId,
                    ["organizationId"] = organizationId,
                    ["opportunityId"] = opportunity.Id,
                    ["pipelineId"] = request.PipelineId,
                    ["stageId"] = request.PipelineStageId
                },
                cancellationToken: cancellationToken);

            var resultDto = new ConvertLeadResultDto(lead.Id, contactId, organizationId, opportunity.Id);
            return OperationResult<ConvertLeadResultDto>.Success(resultDto);
        }
        catch (DomainException dex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<ConvertLeadResultDto>.Failure(OperationError.Validation(dex.Message));
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
