using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Shop.Accounts;
using BookStore.UseCases.Staff;
using BookStore.Web.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop.Accounts;

public class SignIn(IMediator mediator)
  : Endpoint<CustomerSignInRequest,
             Results<Ok<CustomerSignInResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Auth/SignIn");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Sign in as a customer";
      s.Description = "Returns the token to send as 'Authorization: Bearer'. Five wrong passwords lock the account for 15 minutes.";
    });
  }

  public override async Task<Results<Ok<CustomerSignInResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CustomerSignInRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SignInCustomerCommand(request.Email, new Secret(request.Password)), ct);
    return result.Map(signedIn => new CustomerSignInResponse(signedIn.Token.Reveal(), signedIn.Name)).ToOk();
  }
}

public class CustomerSignInRequest
{
  public string Email { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;
}

public record CustomerSignInResponse(string Token, string Name);

public class CustomerSignInValidator : Validator<CustomerSignInRequest>
{
  public CustomerSignInValidator()
  {
    RuleFor(x => x.Email).NotEmpty().MaximumLength(Customer.EmailMaxLength);
    RuleFor(x => x.Password).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
  }
}
