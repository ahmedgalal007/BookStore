using BookStore.Core.Interfaces;
using BookStore.UseCases.Staff;

namespace BookStore.UseCases.Shop.Accounts;

public record ChangeCustomerPasswordCommand(int AccountId, int SessionId, Secret CurrentPassword, Secret NewPassword)
  : ICommand<Result>;

public class ChangeCustomerPasswordHandler(ICustomerAccounts accounts)
  : ICommandHandler<ChangeCustomerPasswordCommand, Result>
{
  public async ValueTask<Result> Handle(ChangeCustomerPasswordCommand command, CancellationToken ct) =>
    await accounts.ChangePasswordAsync(command.AccountId, command.SessionId, command.CurrentPassword,
      command.NewPassword, ct);
}

/// <summary>Emails a link to choose a new password. The answer is the same when there is no such account.</summary>
public record RequestPasswordResetCommand(string Email) : ICommand<Result>;

public class RequestPasswordResetHandler(ICustomerAccounts accounts, IEmailSender email, ShopSettings settings)
  : ICommandHandler<RequestPasswordResetCommand, Result>
{
  public async ValueTask<Result> Handle(RequestPasswordResetCommand command, CancellationToken ct)
  {
    var token = await accounts.CreateResetTokenAsync(command.Email, ct);
    if (token is null) return Result.Success();

    var link = $"{settings.StorefrontUrl.TrimEnd('/')}/account/reset-password?token={token.Reveal()}";
    await email.SendEmailAsync(command.Email.Trim(), settings.EmailFrom,
      "اختيار كلمة مرور جديدة - Choose a new password",
      $"""
      لاختيار كلمة مرور جديدة، افتح هذا الرابط خلال ساعة. إذا لم تطلب ذلك، فتجاهل هذه الرسالة.

      To choose a new password, open this link within an hour. If you didn't ask for it, ignore this message.

      {link}
      """);
    return Result.Success();
  }
}

public record ResetCustomerPasswordCommand(Secret Token, Secret NewPassword) : ICommand<Result>;

public class ResetCustomerPasswordHandler(ICustomerAccounts accounts)
  : ICommandHandler<ResetCustomerPasswordCommand, Result>
{
  public async ValueTask<Result> Handle(ResetCustomerPasswordCommand command, CancellationToken ct) =>
    await accounts.ResetPasswordAsync(command.Token, command.NewPassword, ct);
}
