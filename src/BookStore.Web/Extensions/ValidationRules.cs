using Ardalis.SmartEnum;
using BookStore.Core.CategoryAggregate;
using FluentValidation;

namespace BookStore.Web.Extensions;

public static class ValidationRules
{
  public const decimal MaxAmount = 1_000_000_000;
  public const int MaxQuantity = 1_000_000;

  /// <summary>The text must be the name of one of the enum's values. Empty text passes.</summary>
  public static IRuleBuilderOptions<T, string?> NameOf<T, TEnum>(this IRuleBuilder<T, string?> rule)
    where TEnum : SmartEnum<TEnum> =>
    rule.Must(name => string.IsNullOrEmpty(name) || SmartEnum<TEnum>.TryFromName(name, out _))
      .WithMessage($"Must be one of: {string.Join(", ", SmartEnum<TEnum>.List.Select(value => value.Name))}");

  /// <summary>The IDs of a book's or series' categories. The list can be empty.</summary>
  public static IRuleBuilderOptions<T, IReadOnlyList<int>> CategoryIds<T>(
    this IRuleBuilder<T, IReadOnlyList<int>> rule) =>
    rule.Must(ids => ids is { Count: <= Category.MaxPerItem } && ids.All(id => id > 0))
      .WithMessage($"Must be a list of at most {Category.MaxPerItem} category IDs.");

  /// <summary>The enum value, or null for empty text. Call it after <see cref="NameOf{T, TEnum}"/> passed.</summary>
  public static TEnum? Parse<TEnum>(string? name) where TEnum : SmartEnum<TEnum> =>
    string.IsNullOrEmpty(name) ? null : SmartEnum<TEnum>.FromName(name);
}
