using BookStore.UseCases.Shop.Accounts;
using BookStore.UseCases.Staff;
using BookStore.Web.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop.Accounts;

public class ChangePassword(IMediator mediator)
  : Endpoint<ChangeCustomerPasswordRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Auth/ChangePassword");
    AuthSchemes(CustomerSessionAuthentication.SchemeName);
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Change your password as a customer";
      s.Description = "Signs you out everywhere else.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ChangeCustomerPasswordRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ChangeCustomerPasswordCommand(User.CustomerAccountId, User.CustomerSessionId,
      new Secret(request.CurrentPassword), new Secret(request.NewPassword)), ct);
    return result.ToNoContent();
  }
}

public class ChangeCustomerPasswordRequest
{
  public string CurrentPassword { get; set; } = string.Empty;
  public string NewPassword { get; set; } = string.Empty;
}

public class ChangeCustomerPasswordValidator : Validator<ChangeCustomerPasswordRequest>
{
  public ChangeCustomerPasswordValidator()
  {
    RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
    RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
  }
}
