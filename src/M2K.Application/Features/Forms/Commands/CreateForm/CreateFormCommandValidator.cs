using FluentValidation;

namespace M2K.Application.Features.Forms.Commands.CreateForm;

public class CreateFormCommandValidator : AbstractValidator<CreateFormCommand>
{
    public CreateFormCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(150);
        RuleFor(x => x.FieldsJson).NotEmpty();
    }
}
