using BookStore.UseCases.Activity;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Activity;

public class List(IMediator mediator)
  : Endpoint<ListActivityRequest,
             Results<Ok<UseCases.PagedResult<ActivityDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Activity");
    Permissions(StaffPermissions.ActivityView);
    Tags("Activity");
    Summary(s =>
    {
      s.Summary = "List what staff did";
      s.Description = "The latest first. Search looks in the number or name of what it was done to, such as ORD-000012.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<ActivityDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListActivityRequest request, CancellationToken ct)
  {
    var filter = new ActivityFilter(request.StaffId, request.Subject, request.Search, request.From, request.To);
    var result = await mediator.Send(new ListActivityQuery(filter, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListActivityRequest : PagedRequest
{
  [BindFrom("staff_id")]
  public int? StaffId { get; set; }

  /// <summary>Order, Invoice, Book, Publisher, Customer, ExchangeRate, TaxSettings or Staff</summary>
  public string? Subject { get; set; }
  public string? Search { get; set; }

  /// <summary>The first day, in Cairo</summary>
  public DateOnly? From { get; set; }

  /// <summary>The last day, in Cairo</summary>
  public DateOnly? To { get; set; }
}

public class ListActivityValidator : PagedRequestValidator<ListActivityRequest>
{
  public ListActivityValidator()
  {
    RuleFor(x => x.Subject).Must(subject => string.IsNullOrEmpty(subject) || ActivitySubjects.All.Contains(subject))
      .WithMessage($"Must be one of: {string.Join(", ", ActivitySubjects.All)}");
    RuleFor(x => x.Search).MaximumLength(100);
    RuleFor(x => x.From).GreaterThan(new DateOnly(2000, 1, 1));
    RuleFor(x => x.To).GreaterThan(new DateOnly(2000, 1, 1)).LessThan(new DateOnly(2200, 1, 1));
  }
}
