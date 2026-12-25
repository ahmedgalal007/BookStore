using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Staff;

public class ResetPassword(IMediator mediator)
  : Endpoint<ResetPasswordRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Staff/{Id:int:min(1)}/ResetPassword");
    Permissions(StaffPermissions.StaffManage);
    Tags("Staff");
    Summary(s =>
    {
      s.Summary = "Give a new temporary password";
      s.Description = "Signs the person out everywhere. They must replace the password when they next sign in.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ResetPasswordRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new ResetStaffPasswordCommand(request.Id, new Secret(request.TemporaryPassword)), ct);
    return result.ToNoContent();
  }
}

public class ResetPasswordRequest
{
  public int Id { get; set; }
  public string TemporaryPassword { get; set; } = string.Empty;
}

public class ResetPasswordValidator : Validator<ResetPasswordRequest>
{
  public ResetPasswordValidator()
  {
    RuleFor(x => x.TemporaryPassword).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
  }
}
