using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.Shop.OrderEmails;

namespace BookStore.Infrastructure.Shop;

/// <summary>
/// An email to a customer about their order. It is written when it is sent, so this holds no personal data.
/// </summary>
public class OrderEmail
{
  /// <summary>How long to wait after each attempt. The email is given up after the last one, almost a day later.</summary>
  // The first must be longer than sending can take, or a second server could send the same email meanwhile.
  public static readonly IReadOnlyList<TimeSpan> RetryDelays =
  [
    TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), TimeSpan.FromHours(2), TimeSpan.FromHours(6),
    TimeSpan.FromHours(12)
  ];

  public int Id { get; set; }
  public OrderId OrderId { get; set; }

  /// <summary>The parcel that left. Null when the email says that the order is confirmed.</summary>
  public ShipmentId? ShipmentId { get; set; }
  public DateTime CreatedAtUtc { get; set; }
  public int Attempts { get; set; }

  /// <summary>Null when nothing is left to do: it was sent, given up, or no longer needed.</summary>
  public DateTime? NextAttemptAtUtc { get; set; }
  public DateTime? SentAtUtc { get; set; }
}

public class OrderEmails(AppDbContext db, TimeProvider clock) : IOrderEmails
{
  public void AddConfirmed(OrderId orderId) => Add(orderId, null);

  public void AddShipped(OrderId orderId, ShipmentId shipmentId) => Add(orderId, shipmentId);

  private void Add(OrderId orderId, ShipmentId? shipmentId)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    db.OrderEmails.Add(new OrderEmail
    {
      OrderId = orderId, ShipmentId = shipmentId, CreatedAtUtc = now, NextAttemptAtUtc = now
    });
  }
}
