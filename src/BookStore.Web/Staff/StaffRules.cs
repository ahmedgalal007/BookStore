using BookStore.UseCases.Staff;
using FluentValidation;

namespace BookStore.Web.Staff;

public static class StaffRules
{
  public const int EmailMaxLength = 254;

  /// <summary>Hashing a huge text would keep the server busy.</summary>
  public const int PasswordMaxLength = 128;

  public static IRuleBuilderOptions<T, List<string>> RoleNames<T>(this IRuleBuilder<T, List<string>> rule) =>
    rule.NotEmpty()
      .Must(names => names.All(name => StaffRole.All.Any(role => role.Name == name)))
      .WithMessage($"Must be one or more of: {string.Join(", ", StaffRole.All.Select(role => role.Name))}");
}
