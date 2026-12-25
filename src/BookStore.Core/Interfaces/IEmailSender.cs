namespace BookStore.Core.Interfaces;

public interface IEmailSender
{
  /// <param name="to">The address of the recipient.</param>
  /// <param name="from">An address, or a name and address like "Name &lt;address&gt;".</param>
  /// <param name="subject">The subject.</param>
  /// <param name="body">The message as plain text.</param>
  /// <param name="htmlBody">The same message with formatting, for the mail programs that show it.</param>
  Task SendEmailAsync(string to, string from, string subject, string body, string? htmlBody = null);
}
