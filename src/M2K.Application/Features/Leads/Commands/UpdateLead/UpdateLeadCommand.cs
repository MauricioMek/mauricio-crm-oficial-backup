using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Leads.Commands.UpdateLead;

public record UpdateLeadCommand(
    Guid Id,
    string Name,
    string? Email,
    string? Phone,
    string? CompanyName,
    string? Notes = null) : IRequest<OperationResult<Unit>>;
