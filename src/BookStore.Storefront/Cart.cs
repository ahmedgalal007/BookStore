using System.Globalization;

namespace BookStore.Storefront;

public record CartItem(int BookId, int Quantity);

/// <summary>
/// The books that a visitor wants to order, kept in a cookie so that no account is needed until checkout.
/// Titles and prices always come from the API.
/// </summary>
public class Cart
{
  /// <summary>The API accepts no more, and the cookie stays small.</summary>
  public const int MaxBooks = 100;
  public const int MaxQuantity = 9999;
  private const string CookieName = "BookStore.Cart";

  private readonly HttpContext _context;
  private readonly List<CartItem> _items;

  public Cart(IHttpContextAccessor accessor)
  {
    _context = accessor.HttpContext ?? throw new InvalidOperationException("The cart needs a request.");
    _items = Parse(_context.Request.Cookies[CookieName]);
  }

  public IReadOnlyList<CartItem> Items => _items;

  public int CopyCount => _items.Sum(item => item.Quantity);

  /// <summary>False when the cart has too many different books already.</summary>
  public bool Add(int bookId, int quantity)
  {
    var current = _items.Find(item => item.BookId == bookId)?.Quantity ?? 0;
    if (current == 0 && _items.Count >= MaxBooks) return false;

    SetQuantity(bookId, current + Math.Clamp(quantity, 1, MaxQuantity));
    return true;
  }

  /// <summary>Removes the book when the quantity is 0.</summary>
  public void SetQuantity(int bookId, int quantity)
  {
    var index = _items.FindIndex(item => item.BookId == bookId);
    if (quantity <= 0)
    {
      if (index >= 0) _items.RemoveAt(index);
    }
    else
    {
      var item = new CartItem(bookId, Math.Min(quantity, MaxQuantity));
      if (index >= 0) _items[index] = item;
      else _items.Add(item);
    }

    Save();
  }

  public void Clear()
  {
    _items.Clear();
    Save();
  }

  private void Save()
  {
    if (_items.Count == 0)
    {
      _context.Response.Cookies.Delete(CookieName);
      return;
    }

    _context.Response.Cookies.Append(CookieName, Format(_items), new CookieOptions
    {
      MaxAge = TimeSpan.FromDays(30),
      HttpOnly = true,
      Secure = true,
      SameSite = SameSiteMode.Lax,
      IsEssential = true
    });
  }

  // Such as "12x1.40x3": one copy of book 12 and three of book 40.
  private static string Format(IEnumerable<CartItem> items) =>
    string.Join('.', items.Select(item => string.Create(CultureInfo.InvariantCulture, $"{item.BookId}x{item.Quantity}")));

  // People can change their cookies, so anything that isn't a valid line is skipped.
  private static List<CartItem> Parse(string? text) =>
    (text ?? "").Split('.').Take(MaxBooks).Select(part => part.Split('x'))
      .Where(parts => parts.Length == 2)
      .Select(parts => new CartItem(ParseNumber(parts[0]), ParseNumber(parts[1])))
      .Where(item => item is { BookId: > 0, Quantity: > 0 and <= MaxQuantity })
      .DistinctBy(item => item.BookId)
      .ToList();

  private static int ParseNumber(string text) =>
    int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0;
}
