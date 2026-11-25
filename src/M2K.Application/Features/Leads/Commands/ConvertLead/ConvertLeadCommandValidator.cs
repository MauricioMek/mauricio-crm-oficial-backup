using FluentValidation;

namespace M2K.Application.Features.Leads.Commands.ConvertLead;

public class ConvertLeadCommandValidator : AbstractValidator<ConvertLeadCommand>
{
    public ConvertLeadCommandValidator()
    {
        RuleFor(x => x.LeadId)
            .NotEmpty().WithMessage("Lead ID is required.");

        RuleFor(x => x.PipelineId)
            .NotEmpty().WithMessage("Pipeline ID is required.");

        RuleFor(x => x.PipelineStageId)
            .NotEmpty().WithMessage("Pipeline stage ID is required.");

        RuleFor(x => x.OpportunityAmount)
            .GreaterThanOrEqualTo(0).WithMessage("Opportunity amount cannot be negative.");

        RuleFor(x => x.OpportunityCurrency)
            .NotEmpty().WithMessage("Opportunity currency is required.")
            .Length(3).WithMessage("Opportunity currency must be a 3-letter ISO code.");
    }
}
