using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BookStore.Infrastructure.Eta;

internal static class EtaSerializer
{
  private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web)
  {
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    Converters = { new PlainDecimalConverter() }
  };

  public static string ToJson(EtaDocument document) => JsonSerializer.Serialize(document, _options);

  /// <summary>Reads a document that <see cref="ToJson"/> wrote. Its signature is left out.</summary>
  public static EtaDocument FromJson(string json) => JsonSerializer.Deserialize<EtaDocument>(json, _options)!;

  /// <summary>
  /// The text that is signed: names in capitals and values as they are, all in quotes with nothing between them.
  /// https://sdk.invoicing.eta.gov.eg/document-serialization-approach/
  /// </summary>
  public static string ToCanonicalText(string json)
  {
    using var document = JsonDocument.Parse(json);
    var text = new StringBuilder();
    Append(text, document.RootElement);
    return text.ToString();
  }

  /// <summary>Adds the signature without touching the text that was signed.</summary>
  public static string AddSignature(string json, string signature) =>
    $$"""{{json[..^1]}},"signatures":[{"signatureType":"I","value":"{{signature}}"}]}""";

  private static void Append(StringBuilder text, JsonElement element)
  {
    switch (element.ValueKind)
    {
      case JsonValueKind.Object:
        foreach (var property in element.EnumerateObject())
        {
          var name = $"\"{property.Name.ToUpperInvariant()}\"";
          text.Append(name);
          if (property.Value.ValueKind == JsonValueKind.Array)
          {
            // Items of a list have no name of their own, so each repeats the list's name.
            foreach (var item in property.Value.EnumerateArray())
            {
              text.Append(name);
              Append(text, item);
            }
          }
          else
          {
            Append(text, property.Value);
          }
        }

        break;

      case JsonValueKind.String:
        text.Append('"').Append(element.GetString()).Append('"');
        break;

      default:
        text.Append('"').Append(element.GetRawText()).Append('"');
        break;
    }
  }

  /// <summary>Writes 10 and not 10.00, so that every reader sees the same text when it checks the signature.</summary>
  private class PlainDecimalConverter : JsonConverter<decimal>
  {
    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
      reader.GetDecimal();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
      writer.WriteRawValue(value.ToString("0.#####", CultureInfo.InvariantCulture));
  }
}
