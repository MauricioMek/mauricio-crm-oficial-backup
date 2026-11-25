using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Leads.Commands.ConvertLead;

public record ConvertLeadCommand(
    Guid LeadId,
    Guid PipelineId,
    Guid PipelineStageId,
    bool CreateContact = true,
    Guid? ExistingContactId = null,
    Guid? ExistingOrganizationId = null,
    string? OrganizationName = null,
    string? OpportunityName = null,
    decimal OpportunityAmount = 0m,
    string OpportunityCurrency = "USD") : IRequest<OperationResult<ConvertLeadResultDto>>;
