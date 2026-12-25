using System.Security.Claims;
using BookStore.UseCases.Activity;

namespace BookStore.Web.Staff;

/// <summary>The member of staff who sent the current request. Customers of the storefront are not staff.</summary>
public class CurrentStaff(IHttpContextAccessor accessor) : ICurrentStaff
{
  public ActivityPersonDto? Find() =>
    accessor.HttpContext?.User is { Identity.AuthenticationType: StaffSessionAuthentication.SchemeName } user
      ? new ActivityPersonDto(user.StaffId, user.FindFirstValue(ClaimTypes.Name)!)
      : null;
}
