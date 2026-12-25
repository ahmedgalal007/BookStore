using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Extensions;

/// <summary>
/// Maps use case results to HTTP. A broken business rule becomes a 400 problem whose "code" clients can translate.
/// </summary>
public static class ApiResultExtensions
{
  public static Results<Ok<T>, NotFound, ProblemHttpResult> ToOk<T>(this Result<T> result) =>
    result.Status switch
    {
      ResultStatus.Ok => TypedResults.Ok(result.Value),
      ResultStatus.NotFound => TypedResults.NotFound(),
      _ => ToProblem(result)
    };

  public static Results<Created<CreatedResponse>, NotFound, ProblemHttpResult> ToCreated<T>(this Result<T> result,
    string route, Func<T, int> getId) =>
    result.Status switch
    {
      ResultStatus.Ok => TypedResults.Created($"{route}/{getId(result.Value)}",
        new CreatedResponse(getId(result.Value))),
      ResultStatus.NotFound => TypedResults.NotFound(),
      _ => ToProblem(result)
    };

  public static Results<NoContent, NotFound, ProblemHttpResult> ToNoContent(this Result result) =>
    result.Status switch
    {
      ResultStatus.Ok => TypedResults.NoContent(),
      ResultStatus.NotFound => TypedResults.NotFound(),
      _ => ToProblem(result)
    };

  private static ProblemHttpResult ToProblem(Ardalis.Result.IResult result)
  {
    var error = result.ValidationErrors.FirstOrDefault()
      ?? throw new InvalidOperationException($"Unexpected result: {result.Status} {string.Join("; ", result.Errors)}");

    return ApiProblem.Create(StatusCodes.Status400BadRequest, error.ErrorCode, error.ErrorMessage);
  }
}

public record CreatedResponse(int Id);

public static class ApiProblem
{
  public static ProblemHttpResult Create(int status, string code, string detail) =>
    TypedResults.Problem(detail, statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });
}
