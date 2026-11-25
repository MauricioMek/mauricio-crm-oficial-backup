using FluentValidation;

namespace M2K.Application.Features.Activities.Commands.CreateActivity;

public class CreateActivityCommandValidator : AbstractValidator<CreateActivityCommand>
{
    public CreateActivityCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Activity title is required.")
            .MaximumLength(200).WithMessage("Activity title cannot exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Activity description cannot exceed 2000 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));

        RuleFor(x => x)
            .Must(x => x.LeadId.HasValue || x.ContactId.HasValue || x.OpportunityId.HasValue || x.OrganizationId.HasValue)
            .WithMessage("Activity must be associated with at least one CRM entity (Lead, Contact, Opportunity, or Organization).");
    }
}
