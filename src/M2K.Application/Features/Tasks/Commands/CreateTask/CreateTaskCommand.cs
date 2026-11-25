using Foundation.Core.Models;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Tasks.Commands.CreateTask;

public record CreateTaskCommand(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTimeOffset DueAt,
    Guid? AssignedToId = null,
    Guid? LeadId = null,
    Guid? ContactId = null,
    Guid? OpportunityId = null,
    Guid? OrganizationId = null) : IRequest<OperationResult<Guid>>;
