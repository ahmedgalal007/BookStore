using BookStore.UseCases.Staff;
using BookStore.Infrastructure.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Staff;

public class Create(IMediator mediator)
  : Endpoint<CreateStaffRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Staff");
    Permissions(StaffPermissions.StaffManage);
    Tags("Staff");
    Summary(s =>
    {
      s.Summary = "Add a member of staff";
      s.Description = "They must replace the temporary password when they first sign in.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreateStaffRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CreateStaffMemberCommand(request.Name, request.Email, request.Roles,
      new Secret(request.TemporaryPassword)), ct);
    return result.ToCreated("/Staff", id => id);
  }
}

public class CreateStaffRequest
{
  public string Name { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;

  /// <summary>Administrator, Manager, CatalogEditor, Sales, Warehouse or Accountant</summary>
  public List<string> Roles { get; set; } = [];
  public string TemporaryPassword { get; set; } = string.Empty;
}

public class CreateStaffValidator : Validator<CreateStaffRequest>
{
  public CreateStaffValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(StaffUser.NameMaxLength);
    RuleFor(x => x.Email).NotEmpty().MaximumLength(StaffRules.EmailMaxLength).EmailAddress();
    RuleFor(x => x.Roles).RoleNames();
    RuleFor(x => x.TemporaryPassword).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
  }
}
