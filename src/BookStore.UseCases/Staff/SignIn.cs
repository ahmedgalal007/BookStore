namespace BookStore.UseCases.Staff;

public record SignInCommand(string Email, Secret Password) : ICommand<Result<SignedInDto>>;

public class SignInHandler(IStaffSessions sessions) : ICommandHandler<SignInCommand, Result<SignedInDto>>
{
  public async ValueTask<Result<SignedInDto>> Handle(SignInCommand command, CancellationToken ct) =>
    await sessions.SignInAsync(command.Email, command.Password, ct);
}
