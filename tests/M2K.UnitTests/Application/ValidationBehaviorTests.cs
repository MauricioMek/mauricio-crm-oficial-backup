using FluentValidation;
using M2K.Application.Common.Behaviors;
using MediatR;
using ValidationException = M2K.Application.Common.Exceptions.ValidationException;

namespace M2K.UnitTests.Application;

public class ValidationBehaviorTests
{
    public record SampleCommand(string Name, int Quantity) : IRequest<string>;

    public class SampleCommandValidator : AbstractValidator<SampleCommand>
    {
        public SampleCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.");
            RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than zero.");
        }
    }

    [Fact]
    public async Task Handle_WithValidRequest_CallsNext()
    {
        var validator = new SampleCommandValidator();
        var behavior = new ValidationBehavior<SampleCommand, string>([validator]);

        var command = new SampleCommand("Lead 1", 5);
        var result = await behavior.Handle(command, (ct) => Task.FromResult("Success"), CancellationToken.None);

        Assert.Equal("Success", result);
    }

    [Fact]
    public async Task Handle_WithInvalidRequest_ThrowsValidationExceptionWithErrors()
    {
        var validator = new SampleCommandValidator();
        var behavior = new ValidationBehavior<SampleCommand, string>([validator]);

        var command = new SampleCommand("", 0);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            behavior.Handle(command, (ct) => Task.FromResult("Success"), CancellationToken.None));

        Assert.Contains("Name", ex.Errors.Keys);
        Assert.Contains("Quantity", ex.Errors.Keys);
    }
}
