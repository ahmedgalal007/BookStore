namespace BookStore.Core.CategoryAggregate;

public class CategoriesByIdsSpec : Specification<Category>
{
  public CategoriesByIdsSpec(IEnumerable<CategoryId> categoryIds)
  {
    var ids = categoryIds.Distinct().ToList();
    Query.Where(category => ids.Contains(category.Id));
  }
}

/// <summary>Finds a category whatever the case of the letters, because names that differ only in that look the same.</summary>
public class CategoryByNameSpec : Specification<Category>
{
  public CategoryByNameSpec(string name)
  {
    var text = name.Trim().ToLower();
    Query.Where(category => category.Name.ToLower() == text);
  }
}
