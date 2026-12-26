using BookStore.Core.BookAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.PurchaseOrderAggregate;

namespace BookStore.Infrastructure.Data.Config;

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
  public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
  {
    builder.Property(order => order.Id).ValueGeneratedOnAdd();
    builder.Property(order => order.Notes).HasMaxLength(PurchaseOrder.NotesMaxLength);
    builder.Property(order => order.Version).IsConcurrencyToken();
    builder.HasIndex(order => order.Status);
    builder.HasOne<Publisher>().WithMany().HasForeignKey(order => order.PublisherId)
      .OnDelete(DeleteBehavior.Restrict);

    builder.OwnsMany(order => order.Lines, line =>
    {
      line.ToTable("PurchaseOrderLines");
      line.WithOwner().HasForeignKey("PurchaseOrderId");
      line.HasKey("PurchaseOrderId", nameof(PurchaseOrderLine.BookId));
      line.HasOne<Book>().WithMany().HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Restrict);
    });
  }
}
