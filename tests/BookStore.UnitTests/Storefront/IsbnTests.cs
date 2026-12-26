using BookStore.Storefront;

namespace BookStore.UnitTests.Storefront;

public class IsbnTests
{
  [Theory]
  [InlineData("9780306406157", "9780306406157")]
  [InlineData("978-0-306-40615-7", "9780306406157")]
  [InlineData("ISBN 978 0 306 40615 7", "9780306406157")]
  [InlineData("٩٧٨٠٣٠٦٤٠٦١٥٧", "9780306406157")]
  [InlineData("0-306-40615-2", "9780306406157")]
  [InlineData("0-8044-2957-x", "9780804429573")]
  public void WritesAValidIsbnAs13Digits(string isbn, string expected) => Isbn.ToIsbn13(isbn).ShouldBe(expected);

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("9780306406158")]
  [InlineData("0-306-40615-3")]
  [InlineData("4006381333931")]
  [InlineData("978030640615X")]
  [InlineData("12345")]
  public void LeavesOutWhatIsNoIsbn(string? isbn) => Isbn.ToIsbn13(isbn).ShouldBeNull();
}
