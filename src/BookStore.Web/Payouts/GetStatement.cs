using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Payouts;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Payouts;

public class GetStatement(IMediator mediator)
  : Endpoint<GetPublisherStatementRequest,
             Results<Ok<PublisherStatementDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Publishers/{Id:int:min(1)}/Statement");
    Permissions(StaffPermissions.PayoutsManage);
    Tags("Payouts");
    Summary(s =>
    {
      s.Summary = "Get a publisher's statement";
      s.Description = "Its share of sales, its returns and its payouts between two days, both included, in EGP.";
    });
  }

  public override async Task<Results<Ok<PublisherStatementDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetPublisherStatementRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new GetPublisherStatementQuery(PublisherId.From(request.Id), request.From, request.To), ct);
    return result.ToOk();
  }
}

public class GetPublisherStatementRequest
{
  public int Id { get; set; }
  public DateOnly From { get; set; }
  public DateOnly To { get; set; }
}

public class GetPublisherStatementValidator : Validator<GetPublisherStatementRequest>
{
  public GetPublisherStatementValidator()
  {
    RuleFor(x => x.From).GreaterThan(new DateOnly(2000, 1, 1));
    RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).LessThan(new DateOnly(2200, 1, 1));
  }
}
