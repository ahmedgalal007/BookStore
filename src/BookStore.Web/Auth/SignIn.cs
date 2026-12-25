using BookStore.UseCases.Staff;
using BookStore.Web.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Auth;

public class SignIn(IMediator mediator)
  : Endpoint<SignInRequest,
             Results<Ok<SignInResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Auth/SignIn");
    AllowAnonymous();
    Tags("Auth");
    Summary(s =>
    {
      s.Summary = "Sign in";
      s.Description = "Returns the token to send as 'Authorization: Bearer'. Five wrong passwords lock the account for 15 minutes.";
    });
  }

  public override async Task<Results<Ok<SignInResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(SignInRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SignInCommand(request.Email, new Secret(request.Password)), ct);
    return result.Map(signedIn => new SignInResponse(signedIn.Token.Reveal(), signedIn.Staff)).ToOk();
  }
}

public class SignInRequest
{
  public string Email { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;
}

public record SignInResponse(string Token, CurrentStaffDto Staff);

public class SignInValidator : Validator<SignInRequest>
{
  public SignInValidator()
  {
    RuleFor(x => x.Email).NotEmpty().MaximumLength(StaffRules.EmailMaxLength);
    RuleFor(x => x.Password).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
  }
}
