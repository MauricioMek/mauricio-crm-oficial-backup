using Foundation.Core.Models;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Tasks.Commands.UpdateTask;

public record UpdateTaskCommand(
    Guid Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTimeOffset DueAt,
    Guid? AssignedToId = null) : IRequest<OperationResult>;
