using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.Infrastructure.Data;

/// <summary>Made-up publishers, books and customers for trying the system in Development.</summary>
public static class SampleStoreData
{
  public static async Task InitializeAsync(AppDbContext db)
  {
    if (await db.Publishers.AnyAsync()) return;

    var publishers = new[] { new Publisher("دار المثال للنشر"), new Publisher("مكتبة التجربة") };
    db.Publishers.AddRange(publishers);
    await db.SaveChangesAsync();

    Category children = new("كتب الأطفال"), novels = new("روايات وقصص"), press = new("صحافة وإعلام"), cookery = new("طبخ");
    db.Categories.AddRange(children, novels, press, cookery);
    await db.SaveChangesAsync();

    var series = new BookSeries(publishers[0].Id, "سلسلة حكايات النهر");
    series.SetCategories([children, novels]);
    db.BookSeries.Add(series);
    await db.SaveChangesAsync();

    Book[] books =
    [
      CreateBook("حكايات النهر: المنبع", "مؤلف تجريبي", publishers[0], 150, 40, series, 1),
      CreateBook("حكايات النهر: المصب", "مؤلف تجريبي", publishers[0], 165, 25, series, 2),
      CreateBook("مدخل إلى الصحافة", "كاتبة تجريبية", publishers[1], 220, 12),
      CreateBook("مطبخ البيت المصري", "كاتبة تجريبية", publishers[1], 95.50m, 60)
    ];
    books[0].SetDescription("""
      <p>رحلة مصورة مع النهر من منبعه، يحكيها صياد عجوز لحفيدته.</p>
      <h3>في هذا الكتاب</h3>
      <ul><li><p>حكايات قصيرة تناسب القراءة قبل النوم</p></li><li><p>رسوم <strong>ملونة</strong> في كل فصل</p></li></ul>
      """);
    books[2].SetCategories([press]);
    books[3].SetCategories([cookery]);
    books[1].ReportPublisherStock(300, DateTime.UtcNow, null);
    books[2].ReportPublisherStock(80, DateTime.UtcNow, null);
    db.Books.AddRange(books);

    var bookstore = new Customer("مكتبة الميدان", CustomerType.Bookstore);
    bookstore.Update(bookstore.Name, bookstore.Type, "01000000001", "orders@example.com", "ميدان التحرير، القاهرة", 25);
    var library = new Customer("مكتبة المدرسة", CustomerType.Library);
    library.Update(library.Name, library.Type, "01000000002", null, "شارع الجامعة، الجيزة", 10);
    db.Customers.AddRange(bookstore, library);
    await db.SaveChangesAsync();
  }

  private static Book CreateBook(string title, string author, Publisher publisher, decimal price, int stock,
    BookSeries? series = null, int? numberInSeries = null)
  {
    var book = new Book(title, publisher.Id, price, Currency.EGP);
    book.SetDetails(author, null);
    book.SetSeries(series, numberInSeries);
    book.MoveStock(stock, StockReason.Opening, DateTime.UtcNow);
    book.SetLowStockLevel(15);
    return book;
  }
}
