using System.Security.Cryptography;
using System.Text;

namespace BookStore.Infrastructure;

/// <summary>Random tokens for sessions and password resets. Only their hashes are stored.</summary>
internal static class SessionToken
{
  /// <summary>The length of a hash.</summary>
  public const int HashLength = 64;

  public static string Create() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

  public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
