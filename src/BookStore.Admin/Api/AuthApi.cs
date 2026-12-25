namespace BookStore.Admin.Api;

/// <summary>Signing in and out. The token is passed in, because these calls run before a page knows who is signed in.</summary>
public class AuthApi(HttpClient http) : ApiClient(http)
{
  public Task<SignedIn> SignInAsync(string email, string password) =>
    SendAsync<SignedIn>(HttpMethod.Post, "/Auth/SignIn", new { email, password }, null);

  public Task<CurrentStaff> GetSessionAsync(string token, CancellationToken ct) =>
    SendAsync<CurrentStaff>(HttpMethod.Get, "/Auth/Session", null, token, ct);

  public Task ChangePasswordAsync(string token, string currentPassword, string newPassword) =>
    SendAsync(HttpMethod.Post, "/Auth/ChangePassword", new { currentPassword, newPassword }, token);

  public Task SignOutAsync(string token) => SendAsync(HttpMethod.Post, "/Auth/SignOut", null, token);
}
