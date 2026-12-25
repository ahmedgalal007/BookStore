using Microsoft.Extensions.Localization;
using MudBlazor;

namespace BookStore.Admin;

/// <summary>Translates MudBlazor's own texts, such as button labels for screen readers. English is built in.</summary>
public class ArabicMudLocalizer(IStringLocalizer<SharedResource> texts) : MudLocalizer
{
  public override LocalizedString this[string key] => texts[$"Mud_{key}"];
}
