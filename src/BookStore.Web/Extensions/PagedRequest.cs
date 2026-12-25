using FluentValidation;

namespace BookStore.Web.Extensions;

public abstract class PagedRequest
{
  /// <summary>1-based page index</summary>
  [BindFrom("page")]
  public int Page { get; set; } = 1;

  /// <summary>Page size</summary>
  [BindFrom("per_page")]
  public int PerPage { get; set; } = UseCases.Constants.DEFAULT_PAGE_SIZE;
}

public abstract class PagedRequestValidator<TRequest> : Validator<TRequest> where TRequest : PagedRequest
{
  // Keeps (page - 1) * per_page inside an int.
  private const int MaxPage = 1_000_000;

  protected PagedRequestValidator()
  {
    RuleFor(x => x.Page).InclusiveBetween(1, MaxPage);
    RuleFor(x => x.PerPage).InclusiveBetween(1, UseCases.Constants.MAX_PAGE_SIZE);
  }
}
