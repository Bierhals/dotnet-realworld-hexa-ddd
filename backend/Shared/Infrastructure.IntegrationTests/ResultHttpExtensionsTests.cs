using System.Threading.Tasks;
using Conduit.Shared.Domain;
using Conduit.Shared.Infrastructure.ErrorHandling;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Shouldly;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

public class ResultHttpExtensionsTests
{
    [Theory]
    [InlineData("NotFound", StatusCodes.Status404NotFound)]
    [InlineData("Conflict", StatusCodes.Status409Conflict)]
    [InlineData("Unauthorized", StatusCodes.Status401Unauthorized)]
    [InlineData("Forbidden", StatusCodes.Status403Forbidden)]
    public void An_error_becomes_a_problem_with_its_status_code_and_its_code_as_type(string kind, int statusCode)
    {
        var error = kind switch
        {
            "NotFound" => Error.NotFound("Article.NotFound", "The article does not exist."),
            "Conflict" => Error.Conflict("Article.Conflict", "The article was changed meanwhile."),
            "Unauthorized" => Error.Unauthorized("User.InvalidCredentials", "The provided credentials are invalid."),
            _ => Error.Forbidden("Article.NotAuthor", "Only the author can change the article."),
        };

        var problem = error.ToProblemResult();

        problem.StatusCode.ShouldBe(statusCode);
        problem.ProblemDetails.Type.ShouldBe(error.Code);
        problem.ProblemDetails.Detail.ShouldBe(error.Description);
    }

    [Fact]
    public void A_validation_error_becomes_a_422_with_one_entry_keyed_by_its_code()
    {
        var problem = Error.Validation("User.InvalidEmail", "The user must have a valid email address.").ToProblemResult();

        problem.StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        var details = problem.ProblemDetails.ShouldBeOfType<HttpValidationProblemDetails>();
        details.Errors.ShouldHaveSingleItem().Key.ShouldBe("User.InvalidEmail");
        details.Errors["User.InvalidEmail"].ShouldBe(["The user must have a valid email address."]);
    }

    [Fact]
    public async Task A_succeeded_result_becomes_200_with_its_value()
    {
        var result = await Task.FromResult<Result<string>>("dragons").ToOkResult();

        result.Result.ShouldBeOfType<Ok<string>>().Value.ShouldBe("dragons");
    }

    [Fact]
    public async Task A_failed_result_becomes_a_problem_instead_of_200()
    {
        var result = await Task.FromResult<Result<string>>(Error.NotFound("Article.NotFound", "The article does not exist.")).ToOkResult();

        result.Result.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void A_succeeded_result_becomes_201_with_its_location()
    {
        Result<string> created = "how-to-train-your-dragon";

        var result = created.ToCreatedResult(slug => $"/articles/{slug}");

        var response = result.Result.ShouldBeOfType<Created<string>>();
        response.Location.ShouldBe("/articles/how-to-train-your-dragon");
        response.Value.ShouldBe("how-to-train-your-dragon");
    }

    [Fact]
    public async Task A_succeeded_result_without_a_value_becomes_204()
    {
        var result = await Task.FromResult(Result.Success).ToNoContentResult();

        result.Result.ShouldBeOfType<NoContent>();
    }
}
