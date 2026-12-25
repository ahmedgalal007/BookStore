using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Shop.Accounts;
using BookStore.UseCases.Staff;
using BookStore.Web.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop.Accounts;

public class Register(IMediator mediator)
  : Endpoint<RegisterRequest,
             Results<Ok<CustomerSignInResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Auth/Register");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Make a customer account";
      s.Description = "Also signs in. The discount is 0 until staff change it.";
    });
  }

  public override async Task<Results<Ok<CustomerSignInResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(RegisterRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RegisterCustomerCommand(request.Name, CustomerType.FromName(request.Type),
      request.Email, request.Phone, new Secret(request.Password)), ct);
    return result.Map(signedIn => new CustomerSignInResponse(signedIn.Token.Reveal(), signedIn.Name)).ToOk();
  }
}

public class RegisterRequest
{
  public string Name { get; set; } = string.Empty;

  /// <summary>Individual, Bookstore or Library</summary>
  public string Type { get; set; } = CustomerType.Individual.Name;
  public string Email { get; set; } = string.Empty;
  public string? Phone { get; set; }
  public string Password { get; set; } = string.Empty;
}

public class RegisterValidator : Validator<RegisterRequest>
{
  public RegisterValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(Customer.NameMaxLength);
    RuleFor(x => x.Type).NotEmpty().NameOf<RegisterRequest, CustomerType>();
    RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(Customer.EmailMaxLength);
    RuleFor(x => x.Phone).MaximumLength(Customer.PhoneMaxLength);
    RuleFor(x => x.Password).NotEmpty().MaximumLength(StaffRules.PasswordMaxLength);
  }
}
