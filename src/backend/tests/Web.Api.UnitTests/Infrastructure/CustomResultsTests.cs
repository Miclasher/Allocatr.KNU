using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Web.Api.Infrastructure;

namespace Web.Api.UnitTests.Infrastructure;

public sealed class CustomResultsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.Problem, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    public void Problem_Should_ExposeError_WhenErrorIsExpected(ErrorType type, int expectedStatus)
    {
        var error = new Error("Tests.Code", "Description", type);

        ProblemHttpResult problem = CustomResults.Problem(error).ShouldBeOfType<ProblemHttpResult>();

        problem.StatusCode.ShouldBe(expectedStatus);
        problem.ProblemDetails.Title.ShouldBe(error.Code);
        problem.ProblemDetails.Detail.ShouldBe(error.Description);
        problem.ProblemDetails.Extensions.ShouldNotContainKey("errors");
    }

    [Fact]
    public void Problem_Should_HideErrorDetails_WhenErrorIsFailure()
    {
        var error = Error.Failure("Tests.Secret", "Internal details");

        ProblemHttpResult problem = CustomResults.Problem(error).ShouldBeOfType<ProblemHttpResult>();

        problem.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        problem.ProblemDetails.Title.ShouldBe("Server failure");
        problem.ProblemDetails.Detail.ShouldBe("An unexpected error occurred");
    }

    [Fact]
    public void Problem_Should_ListErrors_WhenErrorIsValidationError()
    {
        Error[] errors = [Error.Problem("Name.Empty", "Name is empty")];

        ProblemHttpResult problem = CustomResults.Problem(new ValidationError(errors))
            .ShouldBeOfType<ProblemHttpResult>();

        problem.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        problem.ProblemDetails.Extensions["errors"].ShouldBe(errors);
    }
}
