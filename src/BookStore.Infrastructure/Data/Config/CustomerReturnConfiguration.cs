using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.Infrastructure.Data.Config;

public class CustomerReturnConfiguration : IEntityTypeConfiguration<CustomerReturn>
{
  public void Configure(EntityTypeBuilder<CustomerReturn> builder)
  {
    builder.Property(r => r.Id).ValueGeneratedOnAdd();
    builder.Property(r => r.Notes).HasMaxLength(CustomerReturn.NotesMaxLength);
    builder.Property(r => r.Status).IsConcurrencyToken();
    builder.HasIndex(r => r.ReceivedAtUtc);
    builder.HasOne<Order>().WithMany().HasForeignKey(r => r.OrderId).OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<Invoice>().WithMany().HasForeignKey(r => r.InvoiceId).OnDelete(DeleteBehavior.Restrict);

    builder.OwnsMany(r => r.Lines, line =>
    {
      line.ToTable("CustomerReturnLines");
      line.WithOwner().HasForeignKey("CustomerReturnId");
      line.HasKey("CustomerReturnId", nameof(CustomerReturnLine.BookId));
      line.HasOne<Book>().WithMany().HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Restrict);
    });
  }
}
