using Application.Abstractions.Messaging;
using FluentValidation;
using Shouldly;

namespace ArchitectureTests.Validation;

public class CommandValidatorTests : BaseTest
{
    [Fact]
    public void Commands_Should_HaveValidator()
    {
        CommandsWithoutValidator(ApplicationAssembly.GetTypes()).ShouldBeEmpty();
    }

    [Fact]
    public void CommandsWithoutValidator_Should_ReturnOnlyUnvalidatedCommands()
    {
        Type[] types =
        [
            typeof(ValidatedCommand), typeof(ValidatedCommandValidator),
            typeof(ValidatedCommandWithResponse), typeof(ValidatedCommandWithResponseValidator),
            typeof(UnvalidatedCommand), typeof(UnvalidatedCommandWithResponse),
            typeof(AbstractlyValidatedCommand), typeof(AbstractCommandValidator),
            typeof(NotACommand)
        ];

        CommandsWithoutValidator(types).ShouldBe(
            [typeof(UnvalidatedCommand), typeof(UnvalidatedCommandWithResponse), typeof(AbstractlyValidatedCommand)],
            ignoreOrder: true);
    }

    private static List<Type> CommandsWithoutValidator(Type[] types)
    {
        Type[] concreteTypes = [.. types.Where(type => type is { IsAbstract: false, IsInterface: false })];

        var validatedTypes = concreteTypes
            .SelectMany(type => type.GetInterfaces())
            .Where(contract => IsGeneric(contract, typeof(IValidator<>)))
            .Select(contract => contract.GetGenericArguments()[0])
            .ToHashSet();

        return [.. concreteTypes.Where(type => IsCommand(type) && !validatedTypes.Contains(type))];
    }

    private static bool IsCommand(Type type) =>
        type.GetInterfaces().Any(contract =>
            contract == typeof(ICommand) || IsGeneric(contract, typeof(ICommand<>)));

    private static bool IsGeneric(Type type, Type definition) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == definition;

    private sealed record ValidatedCommand : ICommand;

    private sealed class ValidatedCommandValidator : AbstractValidator<ValidatedCommand>;

    private sealed record ValidatedCommandWithResponse : ICommand<int>;

    private sealed class ValidatedCommandWithResponseValidator : AbstractValidator<ValidatedCommandWithResponse>;

    private sealed record UnvalidatedCommand : ICommand;

    private sealed record UnvalidatedCommandWithResponse : ICommand<int>;

    private sealed record AbstractlyValidatedCommand : ICommand;

    private abstract class AbstractCommandValidator : AbstractValidator<AbstractlyValidatedCommand>;

    private sealed record NotACommand;
}
