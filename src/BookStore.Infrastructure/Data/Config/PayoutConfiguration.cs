using BookStore.Core.BookAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.PayoutAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.Infrastructure.Data.Config;

public class PublisherEarningConfiguration : IEntityTypeConfiguration<PublisherEarning>
{
  public void Configure(EntityTypeBuilder<PublisherEarning> builder)
  {
    builder.Property(earning => earning.Id).ValueGeneratedOnAdd();
    builder.HasOne(earning => earning.Invoice).WithMany().HasForeignKey(earning => earning.InvoiceId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<Publisher>().WithMany().HasForeignKey(earning => earning.PublisherId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<Book>().WithMany().HasForeignKey(earning => earning.BookId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

public class PayoutConfiguration : IEntityTypeConfiguration<Payout>
{
  public void Configure(EntityTypeBuilder<Payout> builder)
  {
    builder.Property(payout => payout.Id).ValueGeneratedOnAdd();
    builder.Property(payout => payout.Reference).HasMaxLength(Payment.ReferenceMaxLength);
    builder.HasOne<Publisher>().WithMany().HasForeignKey(payout => payout.PublisherId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
