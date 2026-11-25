using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Leads.Commands.QualifyLead;

public record QualifyLeadCommand(Guid Id) : IRequest<OperationResult<bool>>;
