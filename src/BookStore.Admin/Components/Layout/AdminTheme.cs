using MudBlazor;

namespace BookStore.Admin.Components.Layout;

public static class AdminTheme
{
  private static readonly string[] _fonts = ["Segoe UI", "Tahoma", "Noto Sans Arabic", "system-ui", "sans-serif"];

  public static readonly MudTheme Theme = new()
  {
    PaletteLight = new PaletteLight { Primary = "#17324d", AppbarBackground = "#17324d", Secondary = "#a8551c" },
    Typography = new Typography { Default = new DefaultTypography { FontFamily = _fonts } }
  };
}
