using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Organizations.Commands.UpdateOrganization;

public record UpdateOrganizationCommand(
    Guid Id,
    string Name,
    string? Industry = null,
    string? Website = null) : IRequest<OperationResult<Unit>>;
