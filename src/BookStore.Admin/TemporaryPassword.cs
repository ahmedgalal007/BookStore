using System.Security.Cryptography;

namespace BookStore.Admin;

public static class TemporaryPassword
{
  // Without letters and digits that look alike, because people read these out and type them over.
  private const string Characters = "abcdefghjkmnpqrstuvwxyz23456789";

  public static string Create() =>
    string.Join('-', Enumerable.Range(0, 3).Select(_ => RandomNumberGenerator.GetString(Characters, 4)));
}
