using FluentValidation;

namespace M2K.Application.Features.Leads.Commands.QualifyLead;

public class QualifyLeadCommandValidator : AbstractValidator<QualifyLeadCommand>
{
    public QualifyLeadCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Lead ID is required.");
    }
}
