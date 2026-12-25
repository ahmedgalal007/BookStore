using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Customers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Customers;

public class Create(IMediator mediator)
  : Endpoint<CreateCustomerRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Customers");
    Permissions(StaffPermissions.CustomersManage);
    Tags("Customers");
    Summary(s =>
    {
      s.Summary = "Add a customer";
      s.Description = "The discount is the default for the customer's new orders.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreateCustomerRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CreateCustomerCommand(request.Name, CustomerType.FromName(request.Type),
      request.Phone, request.Email, request.Address, request.DiscountPercent), ct);
    return result.ToCreated("/Customers", id => id.Value);
  }
}

public class CreateCustomerRequest
{
  public string Name { get; set; } = string.Empty;

  /// <summary>Bookstore, Library or Individual</summary>
  public string Type { get; set; } = CustomerType.Bookstore.Name;
  public string? Phone { get; set; }
  public string? Email { get; set; }
  public string? Address { get; set; }
  public decimal DiscountPercent { get; set; }
}

public class CreateCustomerValidator : Validator<CreateCustomerRequest>
{
  public CreateCustomerValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(Customer.NameMaxLength);
    RuleFor(x => x.Type).NotEmpty().NameOf<CreateCustomerRequest, CustomerType>();
    RuleFor(x => x.Phone).MaximumLength(Customer.PhoneMaxLength);
    RuleFor(x => x.Email).MaximumLength(Customer.EmailMaxLength).EmailAddress().When(x => !string.IsNullOrEmpty(x.Email));
    RuleFor(x => x.Address).MaximumLength(Customer.AddressMaxLength);
    RuleFor(x => x.DiscountPercent).InclusiveBetween(0, 100).PrecisionScale(5, 2, true);
  }
}
