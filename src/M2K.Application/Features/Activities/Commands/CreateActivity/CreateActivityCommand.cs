using Foundation.Core.Models;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Activities.Commands.CreateActivity;

public record CreateActivityCommand(
    ActivityType Type,
    string Title,
    string? Description = null,
    DateTimeOffset? OccurredAt = null,
    Guid? LeadId = null,
    Guid? ContactId = null,
    Guid? OpportunityId = null,
    Guid? OrganizationId = null) : IRequest<OperationResult<Guid>>;
