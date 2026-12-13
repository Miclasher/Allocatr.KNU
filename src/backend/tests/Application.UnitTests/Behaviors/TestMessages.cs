using Application.Abstractions.Messaging;
using FluentValidation;

namespace Application.UnitTests.Behaviors;

// Public so NSubstitute can proxy handlers and loggers closed over these types.
public sealed record TestCommand(string Name) : ICommand;

public sealed record TestCommandWithResponse(string Name) : ICommand<int>;

public sealed record TestQuery : IQuery<int>;

internal sealed class TestCommandValidator : AbstractValidator<TestCommand>
{
    public TestCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().WithErrorCode("Name.Empty").WithMessage("Name is empty");
    }
}

internal sealed class TestCommandWithResponseValidator : AbstractValidator<TestCommandWithResponse>
{
    public TestCommandWithResponseValidator()
    {
        RuleFor(c => c.Name).NotEmpty().WithErrorCode("Name.Empty").WithMessage("Name is empty");
    }
}

internal sealed class TestCommandLengthValidator : AbstractValidator<TestCommand>
{
    public TestCommandLengthValidator()
    {
        RuleFor(c => c.Name).MinimumLength(3).WithErrorCode("Name.TooShort").WithMessage("Name is too short");
    }
}
