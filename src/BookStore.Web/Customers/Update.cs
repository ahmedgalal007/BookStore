using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Customers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Customers;

public class Update(IMediator mediator)
  : Endpoint<UpdateCustomerRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Customers/{Id:int:min(1)}");
    Permissions(StaffPermissions.CustomersManage);
    Tags("Customers");
    Summary(s =>
    {
      s.Summary = "Change a customer";
      s.Description = "Existing orders keep their address and discount.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(UpdateCustomerRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new UpdateCustomerCommand(CustomerId.From(request.Id), request.Name,
      CustomerType.FromName(request.Type), request.Phone, request.Email, request.Address, request.DiscountPercent), ct);
    return result.ToNoContent();
  }
}

public class UpdateCustomerRequest
{
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;

  /// <summary>Bookstore, Library or Individual</summary>
  public string Type { get; set; } = CustomerType.Bookstore.Name;
  public string? Phone { get; set; }
  public string? Email { get; set; }
  public string? Address { get; set; }
  public decimal DiscountPercent { get; set; }
}

public class UpdateCustomerValidator : Validator<UpdateCustomerRequest>
{
  public UpdateCustomerValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(Customer.NameMaxLength);
    RuleFor(x => x.Type).NotEmpty().NameOf<UpdateCustomerRequest, CustomerType>();
    RuleFor(x => x.Phone).MaximumLength(Customer.PhoneMaxLength);
    RuleFor(x => x.Email).MaximumLength(Customer.EmailMaxLength).EmailAddress().When(x => !string.IsNullOrEmpty(x.Email));
    RuleFor(x => x.Address).MaximumLength(Customer.AddressMaxLength);
    RuleFor(x => x.DiscountPercent).InclusiveBetween(0, 100).PrecisionScale(5, 2, true);
  }
}
