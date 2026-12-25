using BookStore.UseCases.Staff;
using BookStore.Web.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Auth;

public class ChangePassword(IMediator mediator)
  : Endpoint<ChangePasswordRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Auth/ChangePassword");
    Tags("Auth");
    Summary(s =>
    {
      s.Summary = "Change your password";
      s.Description = "Signs you out everywhere else.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ChangePasswordRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ChangePasswordCommand(User.StaffId, User.SessionId,
      new Secret(request.CurrentPassword), new Secret(request.NewPassword)), ct);
    return result.ToNoContent();
  }
}

public class ChangePasswordRequest
{
  public string CurrentPassword { get; set; } = string.Empty;
  public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordValidator : Validator<ChangePasswordRequest>
{
  public ChangePasswordValidator()
  {
    RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
    RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
  }
}
