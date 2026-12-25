namespace BookStore.UseCases.Activity;

public interface ICurrentStaff
{
  /// <summary>Who is behind the current work. Null for customers, visitors and background work.</summary>
  ActivityPersonDto? Find();
}
