using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Publishers;

public class GetById(IMediator mediator)
  : Endpoint<GetPublisherRequest,
             Results<Ok<PublisherDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Publishers/{Id:int:min(1)}");
    Permissions(StaffPermissions.StoreView);
    Tags("Publishers");
    Summary(s =>
    {
      s.Summary = "Get a publisher";
      s.Description = "Its name.";
    });
  }

  public override async Task<Results<Ok<PublisherDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetPublisherRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetPublisherQuery(PublisherId.From(request.Id)), ct);
    return result.ToOk();
  }
}

public class GetPublisherRequest
{
  public int Id { get; set; }
}
