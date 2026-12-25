using BookStore.Admin.Api;
using Microsoft.AspNetCore.Components.Authorization;

namespace BookStore.Admin;

// Sample of calling the API; remove it with the template's Contributor sample.
public class ContributorsClient(HttpClient http, AuthenticationStateProvider authentication)
  : StaffApiClient(http, authentication)
{
  public Task<ContributorsPage> ListAsync(CancellationToken cancellationToken = default) =>
    GetAsync<ContributorsPage>("/Contributors", cancellationToken);
}

public record ContributorsPage(IReadOnlyList<ContributorItem> Items, int TotalCount);

public record ContributorItem(int Id, string Name, string? PhoneNumber);
