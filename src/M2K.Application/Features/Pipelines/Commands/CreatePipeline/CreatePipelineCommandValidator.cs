using FluentValidation;

namespace M2K.Application.Features.Pipelines.Commands.CreatePipeline;

public class CreatePipelineCommandValidator : AbstractValidator<CreatePipelineCommand>
{
    public CreatePipelineCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Pipeline name is required.")
            .MaximumLength(150).WithMessage("Pipeline name cannot exceed 150 characters.");
    }
}
