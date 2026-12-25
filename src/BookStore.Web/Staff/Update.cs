using BookStore.UseCases.Staff;
using BookStore.Infrastructure.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Staff;

public class Update(IMediator mediator)
  : Endpoint<UpdateStaffRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Staff/{Id:int:min(1)}");
    Permissions(StaffPermissions.StaffManage);
    Tags("Staff");
    Summary(s =>
    {
      s.Summary = "Change a member of staff";
      s.Description = "Turning the account off signs the person out at once. You can't turn off your own.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(UpdateStaffRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new UpdateStaffMemberCommand(request.Id, request.Name, request.Email,
      request.Roles, request.IsActive, User.StaffId), ct);
    return result.ToNoContent();
  }
}

public class UpdateStaffRequest
{
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;

  /// <summary>Administrator, Manager, CatalogEditor, Sales, Warehouse or Accountant</summary>
  public List<string> Roles { get; set; } = [];
  public bool IsActive { get; set; } = true;
}

public class UpdateStaffValidator : Validator<UpdateStaffRequest>
{
  public UpdateStaffValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(StaffUser.NameMaxLength);
    RuleFor(x => x.Email).NotEmpty().MaximumLength(StaffRules.EmailMaxLength).EmailAddress();
    RuleFor(x => x.Roles).RoleNames();
  }
}
