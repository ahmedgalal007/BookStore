using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;

namespace BookStore.Infrastructure.Data.Config;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
  public void Configure(EntityTypeBuilder<Customer> builder)
  {
    builder.Property(customer => customer.Id).ValueGeneratedOnAdd();
    builder.Property(customer => customer.Name).HasMaxLength(Customer.NameMaxLength);
    builder.Property(customer => customer.Phone).HasMaxLength(Customer.PhoneMaxLength);
    builder.Property(customer => customer.Email).HasMaxLength(Customer.EmailMaxLength);
    builder.Property(customer => customer.Address).HasMaxLength(Customer.AddressMaxLength);
    builder.Property(customer => customer.DiscountPercent).HasPrecision(5, 2);
    builder.OwnsOne(customer => customer.TaxDetails, details =>
    {
      details.Property(d => d.TaxId).HasMaxLength(CustomerTaxDetails.TaxIdMaxLength);
      details.Property(d => d.Country).HasMaxLength(2);
      details.OwnsOne(d => d.Address, address => address.HasPostalAddressColumns());
      details.Navigation(d => d.Address).IsRequired();
    });
  }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
  public void Configure(EntityTypeBuilder<Order> builder)
  {
    builder.Property(order => order.Id).ValueGeneratedOnAdd();
    builder.Property(order => order.ExchangeRate).HasPrecision(18, ExchangeRate.RateDecimalPlaces);
    builder.Property(order => order.DiscountPercent).HasPrecision(5, 2);
    builder.Property(order => order.ShippingVatRate).HasPrecision(5, 2);
    builder.Property(order => order.ShippingAddress).HasMaxLength(Customer.AddressMaxLength);
    builder.Property(order => order.Notes).HasMaxLength(Order.NotesMaxLength);
    builder.Property(order => order.Version).IsConcurrencyToken();
    builder.HasIndex(order => order.Status);
    builder.HasIndex(order => order.CustomerId);
    builder.HasIndex(order => new { order.CustomerId, order.CheckoutId }).IsUnique();
    builder.HasOne<Customer>().WithMany().HasForeignKey(order => order.CustomerId)
      .OnDelete(DeleteBehavior.Restrict);

    builder.OwnsMany(order => order.Lines, line =>
    {
      line.ToTable("OrderLines");
      line.WithOwner().HasForeignKey("OrderId");
      line.HasKey("OrderId", nameof(OrderLine.BookId));
      line.Property(l => l.Title).HasMaxLength(Book.TitleMaxLength);
      line.Property(l => l.VatRate).HasPrecision(5, 2);
      line.HasOne<Book>().WithMany().HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Restrict);
    });
  }
}

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
  public void Configure(EntityTypeBuilder<Invoice> builder)
  {
    builder.Property(invoice => invoice.Id).ValueGeneratedOnAdd();
    builder.Property(invoice => invoice.ExchangeRate).HasPrecision(18, ExchangeRate.RateDecimalPlaces);
    builder.Property(invoice => invoice.DiscountPercent).HasPrecision(5, 2);
    builder.Property(invoice => invoice.ShippingVatRate).HasPrecision(5, 2);
    builder.Property(invoice => invoice.Version).IsConcurrencyToken();
    builder.HasIndex(invoice => invoice.IssuedAtUtc);
    builder.HasIndex(invoice => invoice.OrderId).IsUnique();
    builder.HasOne<Order>().WithMany().HasForeignKey(invoice => invoice.OrderId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<Customer>().WithMany().HasForeignKey(invoice => invoice.CustomerId)
      .OnDelete(DeleteBehavior.Restrict);

    builder.OwnsMany(invoice => invoice.Lines, line =>
    {
      line.ToTable("InvoiceLines");
      line.WithOwner().HasForeignKey("InvoiceId");
      line.HasKey("InvoiceId", nameof(InvoiceLine.BookId));
      line.Property(l => l.Title).HasMaxLength(Book.TitleMaxLength);
      line.Property(l => l.VatRate).HasPrecision(5, 2);
      line.HasOne<Book>().WithMany().HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Restrict);
    });

    builder.OwnsMany(invoice => invoice.Payments, payment =>
    {
      payment.ToTable("Payments");
      payment.WithOwner().HasForeignKey("InvoiceId");
      payment.Property<int>("Id").ValueGeneratedOnAdd();
      payment.HasKey("Id");
      payment.Property(p => p.Reference).HasMaxLength(Payment.ReferenceMaxLength);
      payment.HasIndex(p => p.PaidAtUtc);
    });
  }
}

public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
  public void Configure(EntityTypeBuilder<Shipment> builder)
  {
    builder.Property(shipment => shipment.Id).ValueGeneratedOnAdd();
    builder.Property(shipment => shipment.Carrier).HasMaxLength(Shipment.CarrierMaxLength);
    builder.Property(shipment => shipment.TrackingNumber).HasMaxLength(Shipment.TrackingNumberMaxLength);
    builder.Property(shipment => shipment.Status).IsConcurrencyToken();
    builder.HasOne<Order>().WithMany().HasForeignKey(shipment => shipment.OrderId)
      .OnDelete(DeleteBehavior.Restrict);

    builder.OwnsMany(shipment => shipment.Lines, line =>
    {
      line.ToTable("ShipmentLines");
      line.WithOwner().HasForeignKey("ShipmentId");
      line.HasKey("ShipmentId", nameof(ShipmentLine.BookId));
      line.HasOne<Book>().WithMany().HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Restrict);
    });
  }
}
