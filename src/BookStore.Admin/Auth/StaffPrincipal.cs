using System.Security.Claims;
using BookStore.Admin.Api;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BookStore.Admin.Auth;

/// <summary>The signed-in person as claims. They are kept in an encrypted cookie, with the API's session token.</summary>
public static class StaffPrincipal
{
  public const string PermissionClaim = "permission";
  private const string TokenClaim = "session_token";
  private const string MustChangePasswordClaim = "must_change_password";

  public static ClaimsPrincipal Create(string token, CurrentStaff staff) =>
    new(new ClaimsIdentity(
    [
      new Claim(ClaimTypes.NameIdentifier, staff.Id.ToString()),
      new Claim(ClaimTypes.Name, staff.Name),
      new Claim(TokenClaim, token),
      new Claim(MustChangePasswordClaim, staff.MustChangePassword.ToString()),
      .. staff.Permissions.Select(permission => new Claim(PermissionClaim, permission))
    ], CookieAuthenticationDefaults.AuthenticationScheme));

  extension(ClaimsPrincipal user)
  {
    public string? SessionToken => user.FindFirstValue(TokenClaim);

    public string? StaffId => user.FindFirstValue(ClaimTypes.NameIdentifier);

    public bool MustChangePassword => user.HasClaim(MustChangePasswordClaim, bool.TrueString);
  }
}
