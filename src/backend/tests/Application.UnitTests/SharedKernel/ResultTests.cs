namespace Application.UnitTests.SharedKernel;

public sealed class ResultTests
{
    private static readonly Error TestError = Error.Conflict("Tests.Conflict", "Conflict");

    [Fact]
    public void Result_Should_BeSuccess_WhenCreatedFromSuccess()
    {
        Result result = new Success();

        (result is Success).ShouldBeTrue();
        (result is Failure).ShouldBeFalse();
    }

    [Fact]
    public void Result_Should_BeFailure_WhenCreatedFromError()
    {
        Result result = TestError;

        result.Value.ShouldBe(new Failure(TestError));
    }

    [Fact]
    public void GenericResult_Should_BeSuccess_WhenCreatedFromValue()
    {
        Result<int> result = 42;

        result.Value.ShouldBe(new Success<int>(42));
    }

    [Fact]
    public void GenericResult_Should_BeSuccess_WhenValueIsDefaultOfValueType()
    {
        Result<int> result = 0;

        result.Value.ShouldBe(new Success<int>(0));
    }

    [Fact]
    public void GenericResult_Should_BeNullValueFailure_WhenCreatedFromNull()
    {
        Result<string> result = (string?)null;

        result.Value.ShouldBe(new Failure(Error.NullValue));
    }

    [Fact]
    public void GenericResult_Should_BeFailure_WhenCreatedFromError()
    {
        Result<int> result = TestError;

        result.Value.ShouldBe(new Failure(TestError));
    }

    [Fact]
    public void GenericResult_Should_KeepValidationError_WhenCreatedFromDerivedError()
    {
        var validationError = new ValidationError([TestError]);

        Result<int> result = validationError;

        result.Value.ShouldBe(new Failure(validationError));
    }
}
