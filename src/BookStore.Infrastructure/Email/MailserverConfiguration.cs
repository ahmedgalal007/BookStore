namespace BookStore.Infrastructure.Email;

/// <summary>The "Mailserver" section of the API's settings.</summary>
public class MailserverConfiguration
{
  public string Hostname { get; set; } = "localhost";
  public int Port { get; set; } = 25;

  /// <summary>Empty for a server that takes mail without signing in. Otherwise the connection must be encrypted.</summary>
  public string? Username { get; set; }
  public string? Password { get; set; }
}
