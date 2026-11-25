using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Leads.Commands.CreateLead;

public record CreateLeadCommand(
    string Name,
    string? Email = null,
    string? Phone = null,
    string? CompanyName = null,
    string? Source = null) : IRequest<OperationResult<Guid>>;
