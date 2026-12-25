using System.Globalization;
using System.Net;
using System.Text;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Shipments;

namespace BookStore.UseCases.Shop.OrderEmails;

public record EmailContent(string Subject, string Text, string Html);

/// <summary>
/// Writes the emails to customers. Each is in Arabic and then English, because an order doesn't say which language
/// its customer reads.
/// </summary>
public static class OrderEmailText
{
  /// <param name="order">The order, already confirmed.</param>
  /// <param name="invoiceNumber">The invoice that confirming the order issued.</param>
  /// <param name="link">The order's page on the storefront. Null when the customer can't open it.</param>
  public static EmailContent Confirmed(OrderDto order, string? invoiceNumber, string? link)
  {
    var amounts = new List<Row>();
    if (invoiceNumber is not null) amounts.Add(new("الفاتورة", "Invoice", invoiceNumber));
    if (order.ShippingFee > 0) amounts.Add(new("الشحن", "Shipping", Money(order.ShippingFee, order.Currency)));
    if (order.Vat > 0) amounts.Add(new("ضريبة القيمة المضافة", "VAT", Money(order.Vat, order.Currency)));
    amounts.Add(new("الإجمالي", "Total", Money(order.Total, order.Currency)));
    amounts.Add(new("العنوان", "Address", order.ShippingAddress));

    return Write(
      $"تم تأكيد طلبك {order.Number} - Your order is confirmed",
      order.CustomerName,
      $"تم تأكيد طلبك {order.Number}، ونجهز كتبك للشحن. سنرسل إليك رسالة أخرى عند شحنها.",
      $"Your order {order.Number} is confirmed and we are preparing your books. We will email you again when they ship.",
      order.Lines.Select(line => new Book(line.Title, line.Quantity, Money(line.Total, order.Currency))),
      amounts,
      link);
  }

  /// <param name="order">The order that the parcel belongs to.</param>
  /// <param name="shipment">The parcel, already with its carrier.</param>
  /// <param name="link">The order's page on the storefront. Null when the customer can't open it.</param>
  public static EmailContent Shipped(OrderDto order, ShipmentDto shipment, string? link)
  {
    var details = new List<Row>();
    if (shipment.Carrier is not null) details.Add(new("شركة الشحن", "Carrier", shipment.Carrier));
    if (shipment.TrackingNumber is not null)
      details.Add(new("رقم التتبع", "Tracking number", shipment.TrackingNumber));
    details.Add(new("العنوان", "Address", order.ShippingAddress));

    var isMoreToCome = order.Lines.Any(line => line.ShippedQuantity < line.Quantity);
    return Write(
      $"تم شحن طلبك {order.Number} - Your order has shipped",
      order.CustomerName,
      $"هذه الكتب من طلبك {order.Number} في الطريق إليك."
        + (isMoreToCome ? " سنرسل باقي الكتب في شحنة أخرى." : ""),
      $"These books from your order {order.Number} are on their way."
        + (isMoreToCome ? " The rest will follow in another shipment." : ""),
      shipment.Lines.Select(line => new Book(line.Title, line.Quantity, null)),
      details,
      link);
  }

  private record Book(string Title, int Quantity, string? Total);

  private record Row(string Arabic, string English, string Value);

  private static EmailContent Write(string subject, string customerName, string arabic, string english,
    IEnumerable<Book> books, IReadOnlyList<Row> rows, string? link)
  {
    var bookList = books.ToList();
    return new EmailContent(subject,
      WriteText(customerName, arabic, english, bookList, rows, link),
      WriteHtml(customerName, arabic, english, bookList, rows, link));
  }

  private static string WriteText(string customerName, string arabic, string english, IEnumerable<Book> books,
    IEnumerable<Row> rows, string? link)
  {
    var text = new StringBuilder();
    text.AppendLine($"مرحبًا {customerName}،").AppendLine(arabic).AppendLine();
    text.AppendLine($"Hello {customerName},").AppendLine(english).AppendLine();
    foreach (var book in books)
      text.AppendLine($"- {book.Title} × {book.Quantity}{(book.Total is null ? "" : $": {book.Total}")}");
    text.AppendLine();
    foreach (var row in rows) text.AppendLine($"{row.Arabic} - {row.English}: {row.Value}");
    if (link is not null) text.AppendLine().AppendLine($"عرض الطلب - View your order: {link}");
    return text.ToString();
  }

  // Mail programs ignore style sheets and modern layout, hence the tables and the styles on each element.
  private static string WriteHtml(string customerName, string arabic, string english, IEnumerable<Book> books,
    IEnumerable<Row> rows, string? link)
  {
    const string Cell = "padding:8px 0;border-top:1px solid #dfe3e8;vertical-align:top";
    var html = new StringBuilder();
    html.Append($"""
      <!DOCTYPE html>
      <html lang="ar" dir="rtl">
      <head><meta charset="utf-8"><meta name="viewport" content="width=device-width"></head>
      <body style="margin:0;padding:16px;background:#f5f6f8;color:#1d2733;font-family:'Segoe UI',Tahoma,Arial,sans-serif;font-size:16px;line-height:1.6">
      <table role="presentation" dir="rtl" align="center" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;margin:0 auto;background:#ffffff;border:1px solid #dfe3e8;border-radius:8px">
      <tr><td style="padding:24px">
      <p dir="rtl" style="margin:0 0 16px;text-align:right">مرحبًا <bdi>{Encode(customerName)}</bdi>،<br>{Encode(arabic)}</p>
      <p dir="ltr" lang="en" style="margin:0 0 16px;text-align:left">Hello <bdi>{Encode(customerName)}</bdi>,<br>{Encode(english)}</p>
      <table role="presentation" dir="rtl" width="100%" cellpadding="0" cellspacing="0" style="border-collapse:collapse">

      """);

    foreach (var book in books)
    {
      html.AppendLine($"""<tr><td style="{Cell};text-align:right"><bdi>{Encode(book.Title)}</bdi>&nbsp;×&nbsp;{book.Quantity}</td><td style="{Cell};text-align:left"><bdi>{Encode(book.Total ?? "")}</bdi></td></tr>""");
    }

    foreach (var row in rows)
    {
      html.AppendLine($"""<tr><td style="{Cell};text-align:right;color:#5a6675">{Encode(row.Arabic)} <span lang="en">{Encode(row.English)}</span></td><td style="{Cell};text-align:left;font-weight:600"><bdi>{Encode(row.Value)}</bdi></td></tr>""");
    }

    html.AppendLine("</table>");
    if (link is not null)
    {
      html.AppendLine($"""<p style="margin:24px 0 0;text-align:center"><a href="{Encode(link)}" style="display:inline-block;padding:10px 24px;background:#17324d;color:#ffffff;text-decoration:none;border-radius:6px">عرض الطلب <span lang="en">View your order</span></a></p>""");
    }

    return html.Append("</td></tr></table></body></html>").ToString();
  }

  private static string Encode(string text) => WebUtility.HtmlEncode(text);

  private static string Money(decimal amount, string currency) =>
    $"{amount.ToString("#,##0.00#", CultureInfo.InvariantCulture)} {currency}";
}
