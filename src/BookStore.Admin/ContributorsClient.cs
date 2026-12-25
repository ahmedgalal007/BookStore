namespace BookStore.Admin;

// Sample of calling the API; remove it with the template's Contributor sample.
public class ContributorsClient(HttpClient http)
{
  public async Task<ContributorsPage> ListAsync(CancellationToken cancellationToken = default) =>
    await http.GetFromJsonAsync<ContributorsPage>("/Contributors", cancellationToken)
      ?? throw new InvalidOperationException("The API returned an empty response.");
}

public record ContributorsPage(IReadOnlyList<ContributorItem> Items, int TotalCount);

public record ContributorItem(int Id, string Name, string? PhoneNumber);
