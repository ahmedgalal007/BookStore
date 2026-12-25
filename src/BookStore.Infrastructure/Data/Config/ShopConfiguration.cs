using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;
using BookStore.Infrastructure.Shop;

namespace BookStore.Infrastructure.Data.Config;

public class CustomerAccountConfiguration : IEntityTypeConfiguration<CustomerAccount>
{
  public void Configure(EntityTypeBuilder<CustomerAccount> builder)
  {
    builder.Property(account => account.Email).HasMaxLength(Customer.EmailMaxLength);
    builder.Property(account => account.NormalizedEmail).HasMaxLength(Customer.EmailMaxLength);
    builder.Property(account => account.PasswordHash).HasMaxLength(200);
    builder.Property(account => account.ResetTokenHash).HasMaxLength(SessionToken.HashLength);
    builder.HasIndex(account => account.NormalizedEmail).IsUnique();
    builder.HasIndex(account => account.ResetTokenHash).IsUnique();
    builder.HasIndex(account => account.CustomerId).IsUnique();
    builder.HasOne<Customer>().WithMany().HasForeignKey(account => account.CustomerId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}

public class CustomerSessionConfiguration : IEntityTypeConfiguration<CustomerSession>
{
  public void Configure(EntityTypeBuilder<CustomerSession> builder)
  {
    builder.Property(session => session.TokenHash).HasMaxLength(SessionToken.HashLength);
    builder.HasIndex(session => session.TokenHash).IsUnique();
    builder.HasOne<CustomerAccount>().WithMany().HasForeignKey(session => session.AccountId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}

public class OrderEmailConfiguration : IEntityTypeConfiguration<OrderEmail>
{
  public void Configure(EntityTypeBuilder<OrderEmail> builder)
  {
    builder.HasIndex(email => email.NextAttemptAtUtc);
    builder.HasOne<Order>().WithMany().HasForeignKey(email => email.OrderId).OnDelete(DeleteBehavior.Restrict);
    builder.HasOne<Shipment>().WithMany().HasForeignKey(email => email.ShipmentId).OnDelete(DeleteBehavior.Restrict);
  }
}
