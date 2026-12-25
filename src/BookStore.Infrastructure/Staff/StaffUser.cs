using Microsoft.AspNetCore.Identity;

namespace BookStore.Infrastructure.Staff;

/// <summary>A staff account. ASP.NET Core Identity handles its password and lockout. The user name is the email.</summary>
public class StaffUser : IdentityUser<int>
{
  public const int NameMaxLength = 200;

  public string Name { get; set; } = null!;
  public bool IsActive { get; set; } = true;
  public bool MustChangePassword { get; set; }
}
