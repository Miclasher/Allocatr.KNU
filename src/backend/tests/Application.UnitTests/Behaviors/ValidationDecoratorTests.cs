using Application.Abstractions.Behaviors;
using Application.Abstractions.Messaging;

namespace Application.UnitTests.Behaviors;

public sealed class ValidationDecoratorTests
{
    private static readonly Error EmptyName = Error.Problem("Name.Empty", "Name is empty");
    private static readonly Error ShortName = Error.Problem("Name.TooShort", "Name is too short");

    private readonly ICommandHandler<TestCommand> _innerHandler =
        Substitute.For<ICommandHandler<TestCommand>>();

    private readonly ICommandHandler<TestCommandWithResponse, int> _innerHandlerWithResponse =
        Substitute.For<ICommandHandler<TestCommandWithResponse, int>>();

    [Fact]
    public async Task Handle_Should_ReturnInnerResult_WhenCommandIsValid()
    {
        // Arrange
        var command = new TestCommand("name");
        _innerHandler.Handle(command, Arg.Any<CancellationToken>()).Returns((Result)new Success());
        var handler = new ValidationDecorator.CommandBaseHandler<TestCommand>(
            _innerHandler, [new TestCommandValidator()]);

        // Act
        Result result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Value.ShouldBe(new Success());
    }

    [Fact]
    public async Task Handle_Should_ReturnInnerResult_WhenThereAreNoValidators()
    {
        // Arrange
        var command = new TestCommand(string.Empty);
        _innerHandler.Handle(command, Arg.Any<CancellationToken>()).Returns((Result)new Success());
        var handler = new ValidationDecorator.CommandBaseHandler<TestCommand>(_innerHandler, []);

        // Act
        Result result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Value.ShouldBe(new Success());
    }

    [Fact]
    public async Task Handle_Should_ReturnAllValidationErrors_WhenSeveralValidatorsFail()
    {
        // Arrange
        var handler = new ValidationDecorator.CommandBaseHandler<TestCommand>(
            _innerHandler, [new TestCommandValidator(), new TestCommandLengthValidator()]);

        // Act
        Result result = await handler.Handle(new TestCommand(string.Empty), CancellationToken.None);

        // Assert
        ValidationErrorOf(result.Value).Errors.ShouldBe([EmptyName, ShortName]);
        await _innerHandler.DidNotReceiveWithAnyArgs().Handle(default!, default);
    }

    [Fact]
    public async Task HandleWithResponse_Should_ReturnInnerValue_WhenCommandIsValid()
    {
        // Arrange
        var command = new TestCommandWithResponse("name");
        _innerHandlerWithResponse.Handle(command, Arg.Any<CancellationToken>()).Returns((Result<int>)42);
        var handler = new ValidationDecorator.CommandHandler<TestCommandWithResponse, int>(
            _innerHandlerWithResponse, [new TestCommandWithResponseValidator()]);

        // Act
        Result<int> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Value.ShouldBe(new Success<int>(42));
    }

    [Fact]
    public async Task HandleWithResponse_Should_ReturnValidationError_WhenCommandIsInvalid()
    {
        // Arrange
        var handler = new ValidationDecorator.CommandHandler<TestCommandWithResponse, int>(
            _innerHandlerWithResponse, [new TestCommandWithResponseValidator()]);

        // Act
        Result<int> result = await handler.Handle(new TestCommandWithResponse(string.Empty), CancellationToken.None);

        // Assert
        ValidationErrorOf(result.Value).Errors.ShouldBe([EmptyName]);
        await _innerHandlerWithResponse.DidNotReceiveWithAnyArgs().Handle(default!, default);
    }

    private static ValidationError ValidationErrorOf(object? resultCase) =>
        resultCase.ShouldBeOfType<Failure>().Error.ShouldBeOfType<ValidationError>();
}
