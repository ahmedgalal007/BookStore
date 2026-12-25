using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Shop.Accounts;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BookStore.Web.Shop;

/// <summary>
/// Reads a customer's session token from the "Authorization: Bearer" header. Endpoints for customers ask for this
/// scheme by name. All others use the default scheme, which only knows staff.
/// </summary>
public class CustomerSessionAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options,
  Microsoft.Extensions.Logging.ILoggerFactory logger, UrlEncoder encoder, ICustomerSessions sessions)
  : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
  public const string SchemeName = "CustomerSession";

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
      : AuthenticateResult.Success(new AuthenticationTicket(CustomerPrincipal.Create(session, SchemeName), SchemeName));
  }
}

/// <summary>The signed-in customer as claims.</summary>
public static class CustomerPrincipal
{
  private const string CustomerClaim = "customer_id";
  private const string AccountClaim = "customer_account_id";
  private const string SessionClaim = "customer_session_id";

  public static ClaimsPrincipal Create(CustomerSessionDto session, string scheme) => new(new ClaimsIdentity(
  [
    new Claim(CustomerClaim, session.CustomerId.Value.ToString()),
    new Claim(AccountClaim, session.AccountId.ToString()),
    new Claim(SessionClaim, session.Id.ToString())
  ], scheme));

  extension(ClaimsPrincipal user)
  {
    public CustomerId CustomerId => CustomerId.From(int.Parse(user.FindFirstValue(CustomerClaim)!));

    public int CustomerAccountId => int.Parse(user.FindFirstValue(AccountClaim)!);

    public int CustomerSessionId => int.Parse(user.FindFirstValue(SessionClaim)!);
  }
}
