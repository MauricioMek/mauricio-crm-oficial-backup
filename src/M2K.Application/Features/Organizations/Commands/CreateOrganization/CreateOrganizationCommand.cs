using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Organizations.Commands.CreateOrganization;

public record CreateOrganizationCommand(
    string Name,
    string? Industry = null,
    string? Website = null) : IRequest<OperationResult<Guid>>;
