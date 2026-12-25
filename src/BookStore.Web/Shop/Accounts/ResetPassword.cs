using BookStore.UseCases.Shop.Accounts;
using BookStore.UseCases.Staff;
using BookStore.Web.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop.Accounts;

public class ResetPassword(IMediator mediator)
  : Endpoint<ResetCustomerPasswordRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Auth/ResetPassword");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Choose a new password with the token from the email";
      s.Description = "Signs the customer out everywhere.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ResetCustomerPasswordRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new ResetCustomerPasswordCommand(new Secret(request.Token), new Secret(request.NewPassword)), ct);
    return result.ToNoContent();
  }
}

public class ResetCustomerPasswordRequest
{
  public string Token { get; set; } = string.Empty;
  public string NewPassword { get; set; } = string.Empty;
}

public class ResetCustomerPasswordValidator : Validator<ResetCustomerPasswordRequest>
{
  public ResetCustomerPasswordValidator()
  {
    RuleFor(x => x.Token).NotEmpty().MaximumLength(100);
    RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
  }
}
