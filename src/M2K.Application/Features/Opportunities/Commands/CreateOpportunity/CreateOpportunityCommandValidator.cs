using FluentValidation;

namespace M2K.Application.Features.Opportunities.Commands.CreateOpportunity;

public class CreateOpportunityCommandValidator : AbstractValidator<CreateOpportunityCommand>
{
    public CreateOpportunityCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Opportunity name is required.")
            .MaximumLength(200).WithMessage("Opportunity name cannot exceed 200 characters.");

        RuleFor(x => x.Amount)
            .GreaterThanOrEqualTo(0).WithMessage("Amount cannot be negative.");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required.")
            .Length(3).WithMessage("Currency must be a 3-letter ISO code.");

        RuleFor(x => x.PipelineId)
            .NotEmpty().WithMessage("Pipeline ID is required.");

        RuleFor(x => x.PipelineStageId)
            .NotEmpty().WithMessage("Pipeline stage ID is required.");
    }
}
