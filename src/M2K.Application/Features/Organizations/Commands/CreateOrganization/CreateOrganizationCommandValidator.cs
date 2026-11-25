using FluentValidation;

namespace M2K.Application.Features.Organizations.Commands.CreateOrganization;

public class CreateOrganizationCommandValidator : AbstractValidator<CreateOrganizationCommand>
{
    public CreateOrganizationCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Organization name is required.")
            .MaximumLength(200).WithMessage("Organization name cannot exceed 200 characters.");

        RuleFor(x => x.Industry)
            .MaximumLength(100).WithMessage("Industry cannot exceed 100 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Industry));

        RuleFor(x => x.Website)
            .MaximumLength(255).WithMessage("Website cannot exceed 255 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Website));
    }
}
