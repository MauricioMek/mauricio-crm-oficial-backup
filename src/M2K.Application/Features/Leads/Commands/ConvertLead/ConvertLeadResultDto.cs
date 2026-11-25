namespace M2K.Application.Features.Leads.Commands.ConvertLead;

public record ConvertLeadResultDto(
    Guid LeadId,
    Guid? ContactId,
    Guid? OrganizationId,
    Guid OpportunityId);
