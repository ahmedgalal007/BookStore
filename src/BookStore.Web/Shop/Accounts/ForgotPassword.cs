using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Shop.Accounts;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop.Accounts;

public class ForgotPassword(IMediator mediator)
  : Endpoint<ForgotPasswordRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Auth/ForgotPassword");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Email a link to choose a new password";
      s.Description = "The answer is the same when there is no such account. The link works once, for an hour.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ForgotPasswordRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RequestPasswordResetCommand(request.Email), ct);
    return result.ToNoContent();
  }
}

public class ForgotPasswordRequest
{
  public string Email { get; set; } = string.Empty;
}

public class ForgotPasswordValidator : Validator<ForgotPasswordRequest>
{
  public ForgotPasswordValidator()
  {
    RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(Customer.EmailMaxLength);
  }
}
