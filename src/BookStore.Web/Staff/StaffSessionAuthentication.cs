using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BookStore.Web.Staff;

/// <summary>
/// Reads the session token from the "Authorization: Bearer" header. The session, account and roles are looked up
/// on every request, so a change to them works at once.
/// </summary>
public class StaffSessionAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options,
  Microsoft.Extensions.Logging.ILoggerFactory logger, UrlEncoder encoder, IStaffSessions sessions)
  : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
  public const string SchemeName = "StaffSession";

  protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
      || !header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase)
      || string.IsNullOrEmpty(header.Parameter))
    {
      return AuthenticateResult.NoResult();
    }

    var session = await sessions.FindAsync(new Secret(header.Parameter), Context.RequestAborted);
    return session is null
      ? AuthenticateResult.Fail("The session has ended.")
      : AuthenticateResult.Success(new AuthenticationTicket(StaffPrincipal.Create(session, SchemeName), SchemeName));
  }
}

/// <summary>The signed-in person as claims. FastEndpoints checks the "permissions" claims.</summary>
public static class StaffPrincipal
{
  private const string PermissionClaim = "permissions";
  private const string SessionClaim = "session_id";
  private const string MustChangePasswordClaim = "must_change_password";

  public static ClaimsPrincipal Create(StaffSessionDto session, string scheme)
  {
    var staff = session.Staff;
    return new ClaimsPrincipal(new ClaimsIdentity(
    [
      new Claim(ClaimTypes.NameIdentifier, staff.Id.ToString()),
      new Claim(ClaimTypes.Name, staff.Name),
      new Claim(ClaimTypes.Email, staff.Email),
      new Claim(SessionClaim, session.Id.ToString()),
      new Claim(MustChangePasswordClaim, staff.MustChangePassword.ToString()),
      .. staff.Roles.Select(role => new Claim(ClaimTypes.Role, role)),
      .. staff.Permissions.Select(permission => new Claim(PermissionClaim, permission))
    ], scheme));
  }

  extension(ClaimsPrincipal user)
  {
    public int StaffId => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public int SessionId => int.Parse(user.FindFirstValue(SessionClaim)!);

    public CurrentStaffDto ToCurrentStaff() => new(
      user.StaffId,
      user.FindFirstValue(ClaimTypes.Name)!,
      user.FindFirstValue(ClaimTypes.Email)!,
      bool.Parse(user.FindFirstValue(MustChangePasswordClaim)!),
      user.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList(),
      user.FindAll(PermissionClaim).Select(claim => claim.Value).ToList());
  }
}
