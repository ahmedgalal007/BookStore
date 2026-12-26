using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.Infrastructure.Data.Config;

public class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
  public void Configure(EntityTypeBuilder<ExchangeRate> builder)
  {
    builder.Property(rate => rate.Id).ValueGeneratedOnAdd();
    builder.Property(rate => rate.RateToBase).HasPrecision(18, ExchangeRate.RateDecimalPlaces);
    builder.HasIndex(rate => rate.Currency).IsUnique();
  }
}

public class PublisherConfiguration : IEntityTypeConfiguration<Publisher>
{
  public void Configure(EntityTypeBuilder<Publisher> builder)
  {
    builder.Property(publisher => publisher.Id).ValueGeneratedOnAdd();
    builder.Property(publisher => publisher.Name).HasMaxLength(Publisher.NameMaxLength);
    builder.Property(publisher => publisher.SharePercent).HasPrecision(5, 2);
    builder.Property(publisher => publisher.PayoutVersion).IsConcurrencyToken();
  }
}

public class BookSeriesConfiguration : IEntityTypeConfiguration<BookSeries>
{
  public void Configure(EntityTypeBuilder<BookSeries> builder)
  {
    builder.Property(series => series.Id).ValueGeneratedOnAdd();
    builder.Property(series => series.Name).HasMaxLength(BookSeries.NameMaxLength);
    builder.HasOne<Publisher>().WithMany().HasForeignKey(series => series.PublisherId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
  public void Configure(EntityTypeBuilder<Book> builder)
  {
    builder.Property(book => book.Id).ValueGeneratedOnAdd();
    builder.Property(book => book.Title).HasMaxLength(Book.TitleMaxLength);
    builder.Property(book => book.Author).HasMaxLength(Book.AuthorMaxLength);
    builder.Property(book => book.Isbn).HasMaxLength(Book.IsbnMaxLength);
    builder.Property(book => book.Description).HasMaxLength(Book.DescriptionMaxLength);
    builder.Property(book => book.ItemCode).HasMaxLength(ItemCode.MaxLength);

    // Two orders confirmed at the same moment can't both take the last copies.
    builder.Property(book => book.StockQuantity).IsConcurrencyToken();

    builder.HasOne<Publisher>().WithMany().HasForeignKey(book => book.PublisherId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<BookSeries>().WithMany().HasForeignKey(book => book.SeriesId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<BookCover>().WithOne().HasForeignKey<Book>(book => book.CoverId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

public class BookCoverConfiguration : IEntityTypeConfiguration<BookCover>
{
  public void Configure(EntityTypeBuilder<BookCover> builder) =>
    builder.Property(cover => cover.Id).ValueGeneratedNever();
}
