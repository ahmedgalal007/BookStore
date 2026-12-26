using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using BookStore.Storefront.Auth;

namespace BookStore.Storefront.Api;

/// <summary>
/// Sends requests to the BookStore API, as the signed-in customer if there is one.
/// Every failure is an <see cref="ApiException"/>.
/// </summary>
public class ShopApi(HttpClient http, IHttpContextAccessor context)
{
  public Task<List<string>> ListCurrenciesAsync() => GetAsync<List<string>>("/Shop/Currencies");

  /// <summary>The categories that have books for sale.</summary>
  public Task<List<Category>> ListCategoriesAsync() => GetAsync<List<Category>>("/Shop/Categories");

  public Task<PagedList<Book>> ListBooksAsync(string? search, int? categoryId, int? publisherId, int? seriesId,
    string currency, int page, int perPage)
  {
    var url = $"/Shop/Books?currency={currency}&page={page}&per_page={perPage}";
    if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";
    if (categoryId is not null) url += $"&categoryId={categoryId}";
    if (publisherId is not null) url += $"&publisherId={publisherId}";
    if (seriesId is not null) url += $"&seriesId={seriesId}";
    return GetAsync<PagedList<Book>>(url);
  }

  public Task<Book> GetBookAsync(int id, string currency) => GetAsync<Book>($"/Shop/Books/{id}?currency={currency}");

  public Task<Quote> GetQuoteAsync(string currency, IEnumerable<CartItem> items) =>
    SendAsync<Quote>(HttpMethod.Post, "/Shop/Quote", new { currency, items });

  public Task<CreatedItem> PlaceOrderAsync(NewOrder order) =>
    SendAsync<CreatedItem>(HttpMethod.Post, "/Shop/Orders", order);

  public Task<PagedList<OrderSummary>> ListOrdersAsync(int page, int perPage) =>
    GetAsync<PagedList<OrderSummary>>($"/Shop/Orders?page={page}&per_page={perPage}");

  public Task<Order> GetOrderAsync(int id) => GetAsync<Order>($"/Shop/Orders/{id}");

  public Task CancelOrderAsync(int id) => SendAsync(HttpMethod.Post, $"/Shop/Orders/{id}/Cancel");

  public Task<SignedIn> RegisterAsync(string name, string type, string email, string phone, string password) =>
    SendAsync<SignedIn>(HttpMethod.Post, "/Shop/Auth/Register", new { name, type, email, phone, password });

  public Task<SignedIn> SignInAsync(string email, string password) =>
    SendAsync<SignedIn>(HttpMethod.Post, "/Shop/Auth/SignIn", new { email, password });

  public Task SignOutAsync() => SendAsync(HttpMethod.Post, "/Shop/Auth/SignOut");

  public Task ChangePasswordAsync(string currentPassword, string newPassword) =>
    SendAsync(HttpMethod.Post, "/Shop/Auth/ChangePassword", new { currentPassword, newPassword });

  public Task ForgotPasswordAsync(string email) =>
    SendAsync(HttpMethod.Post, "/Shop/Auth/ForgotPassword", new { email });

  public Task ResetPasswordAsync(string token, string newPassword) =>
    SendAsync(HttpMethod.Post, "/Shop/Auth/ResetPassword", new { token, newPassword });

  public Task<Account> GetAccountAsync() => GetAsync<Account>("/Shop/Account");

  public Task UpdateAccountAsync(string name, string? phone, string? address) =>
    SendAsync(HttpMethod.Put, "/Shop/Account", new { name, phone, address });

  private Task<T> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

  private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body)
  {
    using var response = await SendRequestAsync(method, url, body);
    return await response.Content.ReadFromJsonAsync<T>() ?? throw new ApiException(ApiException.Unavailable);
  }

  private async Task SendAsync(HttpMethod method, string url, object? body = null)
  {
    using var response = await SendRequestAsync(method, url, body);
  }

  private async Task<HttpResponseMessage> SendRequestAsync(HttpMethod method, string url, object? body)
  {
    using var request = new HttpRequestMessage(method, url);
    if (context.HttpContext?.User.SessionToken is { } token)
    {
      request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    if (body is not null) request.Content = JsonContent.Create(body, body.GetType());

    HttpResponseMessage response;
    try
    {
      response = await http.SendAsync(request);
    }
    catch (Exception ex)
    {
      throw new ApiException(ApiException.Unavailable, ex);
    }

    if (response.IsSuccessStatusCode) return response;

    using (response)
    {
      throw new ApiException(await ReadErrorCodeAsync(response));
    }
  }

  private static async Task<string> ReadErrorCodeAsync(HttpResponseMessage response)
  {
    if (response.StatusCode == HttpStatusCode.Unauthorized) return ApiException.SignedOut;
    if (response.StatusCode == HttpStatusCode.NotFound) return ApiException.NotFound;
    if ((int)response.StatusCode >= 500) return ApiException.Unavailable;

    try
    {
      var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
      if (problem.TryGetProperty("code", out var code)) return code.GetString() ?? ApiException.InvalidInput;
    }
    catch (JsonException)
    {
      // Not a problem document, so there is no code to translate.
    }

    return ApiException.InvalidInput;
  }
}

/// <summary>The code has a translation in the resources, as "Error_" and the code.</summary>
public class ApiException(string code, Exception? inner = null) : Exception($"The API call failed: {code}", inner)
{
  public const string Unavailable = "unavailable";
  public const string NotFound = "not_found";
  public const string SignedOut = "signed_out";
  public const string InvalidInput = "invalid_input";

  public string Code { get; } = code;
}
