using BookStore.Core.CustomerAggregate;

namespace BookStore.UseCases.Shop.Accounts;

public record GetCustomerAccountQuery(int AccountId) : IQuery<Result<CustomerAccountDto>>;

public class GetCustomerAccountHandler(ICustomerAccounts accounts)
  : IQueryHandler<GetCustomerAccountQuery, Result<CustomerAccountDto>>
{
  public async ValueTask<Result<CustomerAccountDto>> Handle(GetCustomerAccountQuery query, CancellationToken ct) =>
    await accounts.GetAsync(query.AccountId, ct) is { } account ? account : Result.NotFound();
}

public record UpdateCustomerContactCommand(CustomerId CustomerId, string Name, string? Phone, string? Address)
  : ICommand<Result>;

public class UpdateCustomerContactHandler(IRepository<Customer> customers)
  : ICommandHandler<UpdateCustomerContactCommand, Result>
{
  public async ValueTask<Result> Handle(UpdateCustomerContactCommand command, CancellationToken ct)
  {
    var customer = await customers.GetByIdAsync(command.CustomerId, ct);
    if (customer is null) return Result.NotFound();

    customer.UpdateContact(command.Name, command.Phone, command.Address);
    await customers.SaveChangesAsync(ct);
    return Result.Success();
  }
}
