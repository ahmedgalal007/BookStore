using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Payouts;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Payouts;

public class SetTerms(IMediator mediator)
  : Endpoint<SetPayoutTermsRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Publishers/{Id:int:min(1)}/PayoutTerms");
    Permissions(StaffPermissions.PayoutsManage);
    Tags("Payouts");
    Summary(s =>
    {
      s.Summary = "Set a publisher's share";
      s.Description = "For orders confirmed from now on. Earlier sales keep the share they were made with.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SetPayoutTermsRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SetPayoutTermsCommand(PublisherId.From(request.Id), request.SharePercent!.Value,
      ShareBasis.FromName(request.ShareBasis), request.PaymentDays!.Value), ct);
    return result.ToNoContent();
  }
}

public class SetPayoutTermsRequest
{
  public int Id { get; set; }

  /// <summary>From 0 to 100, with at most two decimals</summary>
  public decimal? SharePercent { get; set; }

  /// <summary>SalePrice (after the customer's discount) or CoverPrice (before it)</summary>
  public string ShareBasis { get; set; } = string.Empty;

  /// <summary>Days from the invoice until the share is due</summary>
  public int? PaymentDays { get; set; }
}

public class SetPayoutTermsValidator : Validator<SetPayoutTermsRequest>
{
  public SetPayoutTermsValidator()
  {
    RuleFor(x => x.SharePercent).NotNull().InclusiveBetween(0, 100).PrecisionScale(5, 2, true);
    RuleFor(x => x.ShareBasis).NotEmpty().NameOf<SetPayoutTermsRequest, ShareBasis>();
    RuleFor(x => x.PaymentDays).NotNull().InclusiveBetween(0, Publisher.PaymentDaysMax);
  }
}
