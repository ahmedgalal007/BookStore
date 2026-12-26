using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Books;

public class SetCover(IMediator mediator)
  : Endpoint<SetBookCoverRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Books/{Id:int:min(1)}/Cover");
    Permissions(StaffPermissions.CatalogManage);
    AllowFileUploads();
    Tags("Books");
    Summary(s =>
    {
      s.Summary = "Set a book's main picture";
      s.Description = "A JPEG, PNG or WebP file of up to 10 MB. It replaces the picture that the book had.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SetBookCoverRequest request, CancellationToken ct)
  {
    if (request.File.Length > SetBookCoverCommand.MaxFileSize)
    {
      return BusinessRule.Broken("book.cover_too_large", "The picture is larger than 10 MB.").ToNoContent();
    }

    using var file = new MemoryStream((int)request.File.Length);
    await request.File.CopyToAsync(file, ct);
    var result = await mediator.Send(new SetBookCoverCommand(BookId.From(request.Id), file.ToArray()), ct);
    return result.ToNoContent();
  }
}

public class SetBookCoverRequest
{
  public int Id { get; set; }
  public IFormFile File { get; set; } = null!;
}

public class SetBookCoverValidator : Validator<SetBookCoverRequest>
{
  public SetBookCoverValidator()
  {
    FluentValidation.DefaultValidatorExtensions.NotNull(RuleFor(x => x.File));
  }
}
