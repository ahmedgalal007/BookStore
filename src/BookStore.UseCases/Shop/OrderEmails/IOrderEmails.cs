using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;

namespace BookStore.UseCases.Shop.OrderEmails;

/// <summary>
/// Notes that a customer has to be emailed. The email is saved together with the caller's own changes and is sent
/// soon after, so a mail server that is down never stops the staff.
/// </summary>
public interface IOrderEmails
{
  void AddConfirmed(OrderId orderId);

  void AddShipped(OrderId orderId, ShipmentId shipmentId);
}
