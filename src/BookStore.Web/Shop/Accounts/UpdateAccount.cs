using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Shop.Accounts;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop.Accounts;

public class UpdateAccount(IMediator mediator)
  : Endpoint<UpdateAccountRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Shop/Account");
    AuthSchemes(CustomerSessionAuthentication.SchemeName);
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Change your name, phone and address";
      s.Description = "Orders that were already placed keep their address.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(UpdateAccountRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new UpdateCustomerContactCommand(User.CustomerId, request.Name, request.Phone, request.Address), ct);
    return result.ToNoContent();
  }
}

public class UpdateAccountRequest
{
  public string Name { get; set; } = string.Empty;
  public string? Phone { get; set; }
  public string? Address { get; set; }
}

public class UpdateAccountValidator : Validator<UpdateAccountRequest>
{
  public UpdateAccountValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(Customer.NameMaxLength);
    RuleFor(x => x.Phone).MaximumLength(Customer.PhoneMaxLength);
    RuleFor(x => x.Address).MaximumLength(Customer.AddressMaxLength);
  }
}
