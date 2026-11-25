using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Opportunities.Commands.CreateOpportunity;

public record CreateOpportunityCommand(
    string Name,
    decimal Amount,
    string Currency,
    Guid PipelineId,
    Guid PipelineStageId,
    Guid? LeadId = null,
    Guid? ContactId = null,
    Guid? OrganizationId = null) : IRequest<OperationResult<Guid>>;
