namespace BookStore.Core.CategoryAggregate;

/// <summary>Puts a book or a series in a category.</summary>
public class CategoryLink
{
  public CategoryId CategoryId { get; private set; }

  private CategoryLink() { }

  private CategoryLink(CategoryId categoryId) => CategoryId = categoryId;

  /// <summary>Keeps the links that are still right, so that saving the same categories again changes nothing.</summary>
  internal static void Replace(List<CategoryLink> links, IEnumerable<Category> categories)
  {
    var ids = categories.Select(category => category.Id).ToHashSet();
    links.RemoveAll(link => !ids.Contains(link.CategoryId));
    ids.ExceptWith(links.Select(link => link.CategoryId));
    links.AddRange(ids.Select(id => new CategoryLink(id)));
  }
}
