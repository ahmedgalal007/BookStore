using System.Text;
using BookStore.Core.Interfaces;
using MailKit.Security;

namespace BookStore.Infrastructure.Email;

public class MimeKitEmailSender(ILogger<MimeKitEmailSender> logger,
  IOptions<MailserverConfiguration> mailserverOptions) : IEmailSender
{
  private const int ImplicitTlsPort = 465;
  private static readonly TimeSpan _timeout = TimeSpan.FromMinutes(1);

  private readonly MailserverConfiguration _mailserver = mailserverOptions.Value;

  public async Task SendEmailAsync(string to, string from, string subject, string body, string? htmlBody = null)
  {
    using var message = new MimeMessage();
    message.From.Add(MailboxAddress.Parse(from));
    message.To.Add(new MailboxAddress("", to));
    message.Subject = subject;
    message.Body = new BodyBuilder { TextBody = body, HtmlBody = htmlBody }.ToMessageBody();

    using var timeout = new CancellationTokenSource(_timeout);
    using var client = new MailKit.Net.Smtp.SmtpClient();
    var signsIn = !string.IsNullOrEmpty(_mailserver.Username);

    // StartTls fails when the server doesn't offer encryption, so the password never travels in the open.
    var security = _mailserver.Port == ImplicitTlsPort ? SecureSocketOptions.SslOnConnect
      : signsIn ? SecureSocketOptions.StartTls
      : SecureSocketOptions.StartTlsWhenAvailable;
    await client.ConnectAsync(_mailserver.Hostname, _mailserver.Port, security, timeout.Token);
    if (signsIn)
    {
      await client.AuthenticateAsync(Encoding.UTF8,
        new System.Net.NetworkCredential(_mailserver.Username, _mailserver.Password), timeout.Token);
    }

    await client.SendAsync(new MailKit.SendRequest(message), timeout.Token);
    logger.LogInformation("The mail server {Hostname} took an email", _mailserver.Hostname);

    // The server has the message, so there is no need to wait for its goodbye.
    await client.DisconnectAsync(true, new CancellationToken(canceled: true));
  }
}
