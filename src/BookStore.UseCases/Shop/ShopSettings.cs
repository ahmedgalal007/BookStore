namespace BookStore.UseCases.Shop;

/// <summary>The "Shop" section of the API's settings.</summary>
public class ShopSettings
{
  /// <summary>In EGP, for each order from the storefront.</summary>
  public decimal ShippingFee { get; set; }

  /// <summary>The storefront's public address, for the links in emails.</summary>
  public string StorefrontUrl { get; set; } = "";

  /// <summary>The sender of emails to customers.</summary>
  public string EmailFrom { get; set; } = "";
}
