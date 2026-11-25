using FluentValidation;

namespace M2K.Application.Features.Calendar.Commands.UpdateCalendarEvent;

public class UpdateCalendarEventCommandValidator : AbstractValidator<UpdateCalendarEventCommand>
{
    public UpdateCalendarEventCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.EndAt).GreaterThan(x => x.StartAt).WithMessage("End time must be strictly after start time.");
    }
}
