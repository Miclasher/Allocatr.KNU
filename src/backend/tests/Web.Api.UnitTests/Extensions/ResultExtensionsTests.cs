using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.UnitTests.Extensions;

public sealed class ResultExtensionsTests
{
    private static readonly Error TestError = Error.NotFound("Tests.NotFound", "Not found");

    [Fact]
    public void Match_Should_CallOnSuccess_WhenResultIsSuccess()
    {
        Result result = new Success();

        result.Match(() => "success", error => error.Code).ShouldBe("success");
    }

    [Fact]
    public void Match_Should_PassErrorToOnFailure_WhenResultIsFailure()
    {
        Result result = TestError;

        result.Match(() => "success", error => error.Code).ShouldBe(TestError.Code);
    }

    [Fact]
    public void GenericMatch_Should_PassValueToOnSuccess_WhenResultIsSuccess()
    {
        Result<int> result = 42;

        result.Match(value => value, _ => -1).ShouldBe(42);
    }

    [Fact]
    public void GenericMatch_Should_PassErrorToOnFailure_WhenResultIsFailure()
    {
        Result<int> result = TestError;

        result.Match(_ => "success", error => error.Code).ShouldBe(TestError.Code);
    }

    [Fact]
    public void Match_Should_ProduceHttpResults_WhenUsedWithMethodGroups()
    {
        Result success = new Success();
        Result<int> successWithValue = 42;
        Result<int> failure = TestError;

        success.Match(Results.NoContent, CustomResults.Problem).ShouldBeOfType<NoContent>();
        successWithValue.Match(Results.Ok, CustomResults.Problem)
            .ShouldBeAssignableTo<IValueHttpResult>().Value.ShouldBe(42);
        failure.Match(Results.Ok, CustomResults.Problem)
            .ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }
}
