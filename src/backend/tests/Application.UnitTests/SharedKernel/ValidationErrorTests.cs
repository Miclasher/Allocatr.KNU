namespace Application.UnitTests.SharedKernel;

public sealed class ValidationErrorTests
{
    [Fact]
    public void FromResults_Should_CollectOnlyErrorsOfFailuresInOrder()
    {
        var first = Error.Problem("Tests.First", "First");
        var second = Error.Problem("Tests.Second", "Second");
        Result[] results = [first, new Success(), second];

        var validationError = ValidationError.FromResults(results);

        validationError.Errors.ShouldBe([first, second]);
        validationError.Type.ShouldBe(ErrorType.Validation);
        validationError.Code.ShouldBe("Validation.General");
    }

    [Fact]
    public void FromResults_Should_HaveNoErrors_WhenEveryResultIsSuccess()
    {
        Result[] results = [new Success()];

        ValidationError.FromResults(results).Errors.ShouldBeEmpty();
    }

    [Fact]
    public void FromResults_Should_HaveNoErrors_WhenThereAreNoResults()
    {
        ValidationError.FromResults([]).Errors.ShouldBeEmpty();
    }
}
