namespace BookStore.UseCases.Shop;

/// <summary>The "Shop" section of the API's settings.</summary>
public class ShopSettings
{
  /// <summary>In EGP, for each order from the storefront.</summary>
  public decimal ShippingFee { get; set; }

  /// <summary>The storefront's public address, for the links in emails.</summary>
  public string StorefrontUrl { get; set; } = "";

  /// <summary>The sender of emails to customers: an address, or a name and address like "Name &lt;address&gt;".</summary>
  public string EmailFrom { get; set; } = "";

  /// <summary>How often to look for emails about orders to send.</summary>
  public TimeSpan OrderEmailInterval { get; set; } = TimeSpan.FromSeconds(10);
}
