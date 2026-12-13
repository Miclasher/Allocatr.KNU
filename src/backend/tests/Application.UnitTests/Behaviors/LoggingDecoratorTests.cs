using Application.Abstractions.Behaviors;
using Application.Abstractions.Messaging;
using Microsoft.Extensions.Logging;

namespace Application.UnitTests.Behaviors;

public sealed class LoggingDecoratorTests
{
    private static readonly Error TestError = Error.NotFound("Tests.NotFound", "Not found");

    public static TheoryData<Result, LogLevel> Results => new()
    {
        { new Success(), LogLevel.Information },
        { TestError, LogLevel.Error }
    };

    public static TheoryData<Result<int>, LogLevel> ResultsWithValue => new()
    {
        { 42, LogLevel.Information },
        { TestError, LogLevel.Error }
    };

    [Theory]
    [MemberData(nameof(Results))]
    public async Task HandleCommand_Should_ReturnInnerResultAndLogOutcome(Result innerResult, LogLevel expectedLevel)
    {
        // Arrange
        var command = new TestCommand("name");
        ICommandHandler<TestCommand> innerHandler = Substitute.For<ICommandHandler<TestCommand>>();
        innerHandler.Handle(command, Arg.Any<CancellationToken>()).Returns(innerResult);
        var logger = new RecordingLogger<LoggingDecorator.CommandBaseHandler<TestCommand>>();
        var handler = new LoggingDecorator.CommandBaseHandler<TestCommand>(innerHandler, logger);

        // Act
        Result result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(innerResult);
        logger.Levels.ShouldBe([LogLevel.Information, expectedLevel]);
    }

    [Theory]
    [MemberData(nameof(ResultsWithValue))]
    public async Task HandleCommandWithResponse_Should_ReturnInnerResultAndLogOutcome(
        Result<int> innerResult,
        LogLevel expectedLevel)
    {
        // Arrange
        var command = new TestCommandWithResponse("name");
        ICommandHandler<TestCommandWithResponse, int> innerHandler =
            Substitute.For<ICommandHandler<TestCommandWithResponse, int>>();
        innerHandler.Handle(command, Arg.Any<CancellationToken>()).Returns(innerResult);
        var logger = new RecordingLogger<LoggingDecorator.CommandHandler<TestCommandWithResponse, int>>();
        var handler = new LoggingDecorator.CommandHandler<TestCommandWithResponse, int>(innerHandler, logger);

        // Act
        Result<int> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(innerResult);
        logger.Levels.ShouldBe([LogLevel.Information, expectedLevel]);
    }

    [Theory]
    [MemberData(nameof(ResultsWithValue))]
    public async Task HandleQuery_Should_ReturnInnerResultAndLogOutcome(
        Result<int> innerResult,
        LogLevel expectedLevel)
    {
        // Arrange
        var query = new TestQuery();
        IQueryHandler<TestQuery, int> innerHandler = Substitute.For<IQueryHandler<TestQuery, int>>();
        innerHandler.Handle(query, Arg.Any<CancellationToken>()).Returns(innerResult);
        var logger = new RecordingLogger<LoggingDecorator.QueryHandler<TestQuery, int>>();
        var handler = new LoggingDecorator.QueryHandler<TestQuery, int>(innerHandler, logger);

        // Act
        Result<int> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldBe(innerResult);
        logger.Levels.ShouldBe([LogLevel.Information, expectedLevel]);
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) => Levels.Add(logLevel);
    }
}
