using System.Linq;
using System.Text.RegularExpressions;

static class SettingsThemeTests
{
    [Case("every color the settings window asks for exists in the light, dark and high contrast palettes")]
    static void EveryColor()
    {
        var asked = Regex.Matches(SettingsTheme.Styles, @"\{DynamicResource (\w+)\}").Cast<Match>().Select(match => match.Groups[1].Value)
            .Concat(new[] { SettingsTheme.Page, SettingsTheme.Ink, SettingsTheme.QuietInk, SettingsTheme.Card, SettingsTheme.CardBorder, SettingsTheme.Divider, SettingsTheme.Accent, SettingsTheme.Danger, SettingsTheme.Skyline })
            .Distinct().ToList();
        Check.True(asked.Count > 10, "the styles name their colors");
        foreach (var palette in new[] { SettingsTheme.Palette(true), SettingsTheme.Palette(false), SettingsTheme.SystemPalette() })
            foreach (var name in asked) Check.True(palette.ContainsKey(name), name);
    }
}
