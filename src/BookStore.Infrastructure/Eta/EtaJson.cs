using System.Text.Json;

namespace BookStore.Infrastructure.Eta;

/// <summary>Reads the tax authority's answers.</summary>
internal static class EtaJson
{
  /// <summary>The message, and those of its details, of an answer that is or has an "error".</summary>
  public static string ErrorOf(JsonElement element)
  {
    var error = Has(element, "error", JsonValueKind.Object) ? Property(element, "error") : element;
    var messages = new List<string>();
    Collect(error);
    return messages.Count > 0 ? string.Join("; ", messages.Distinct()) : "The tax authority gave no reason.";

    void Collect(JsonElement e)
    {
      var message = Text(e, "message") ?? Text(e, "error") ?? Text(e, "code");
      if (!string.IsNullOrWhiteSpace(message))
      {
        messages.Add(Text(e, "target") is { Length: > 0 } target ? $"{message} ({target})" : message);
      }

      foreach (var name in new[] { "details", "innerError" })
      {
        if (Has(e, name, JsonValueKind.Object)) Collect(Property(e, name));
        else foreach (var detail in Items(e, name)) Collect(detail);
      }
    }
  }

  public static bool Has(JsonElement element, string name, JsonValueKind kind) =>
    Property(element, name).ValueKind == kind;

  // The published pages and the real answers don't always agree on capitals, as in internalId and internalID.
  public static JsonElement Property(JsonElement element, string name) =>
    element.ValueKind == JsonValueKind.Object
      ? element.EnumerateObject().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value
      : default;

  public static string? Text(JsonElement element, string name) =>
    Property(element, name) is { ValueKind: JsonValueKind.String or JsonValueKind.Number } value
      ? value.ToString()
      : null;

  public static IEnumerable<JsonElement> Items(JsonElement element, string name) =>
    Property(element, name) is { ValueKind: JsonValueKind.Array } items ? items.EnumerateArray() : [];
}
