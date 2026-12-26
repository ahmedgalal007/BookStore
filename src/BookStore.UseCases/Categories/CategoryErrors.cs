using BookStore.Core;

namespace BookStore.UseCases.Categories;

internal static class CategoryErrors
{
  public static Result NameTaken() =>
    BusinessRule.Broken("category.name_taken", "Another category has this name.");

  public static Result NotFound() =>
    BusinessRule.Broken("category.not_found", "One of the categories doesn't exist.");
}
