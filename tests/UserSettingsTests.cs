using System;
using File = System.IO.File;

static class UserSettingsTests
{
    static string NewPath()
    {
        return System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-tests-" + Guid.NewGuid().ToString("N"), "sub", "settings.json");
    }

    [Case("defaults: every kind shows; Knock, Chime and Ping; never, never and 15 s")]
    static void Defaults()
    {
        var settings = UserSettings.Defaults();
        Check.True(settings.Permission.Show && settings.Question.Show && settings.Done.Show, "all shown");
        Check.Equal(Sound.Knock, settings.Permission.Sound);
        Check.Equal(Sound.Chime, settings.Question.Sound);
        Check.Equal(Sound.Ping, settings.Done.Sound);
        Check.Null(settings.Permission.Expiry);
        Check.Null(settings.Question.Expiry);
        Check.Equal(TimeSpan.FromSeconds(15), settings.Done.Expiry);
        Check.Equal(Sound.Chime, settings.Of(NoticeKind.Question).Sound);
        Check.True(!settings.Of(NoticeKind.Subagent).Show, "a finished subagent is silent until asked for");
        Check.Equal(Sound.Bubble, settings.Of(NoticeKind.Subagent).Sound);
        Check.Equal(TimeSpan.FromSeconds(15), settings.Of(NoticeKind.Subagent).Expiry);
    }

    [Case("a missing or invalid file gives the defaults")]
    static void MissingOrInvalid()
    {
        var path = NewPath();
        Check.Equal(Sound.Ping, UserSettings.Load(path).Done.Sound);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        File.WriteAllText(path, "{ not json");
        Check.Equal(TimeSpan.FromSeconds(15), UserSettings.Load(path).Done.Expiry);
        File.WriteAllText(path, "[1,2]");
        Check.True(UserSettings.Load(path).Permission.Show, "array gives defaults");
    }

    [Case("a value outside the list falls back to the default for that field only")]
    static void OutsideTheList()
    {
        var path = NewPath();
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        File.WriteAllText(path, "{\"done\":{\"show\":false,\"sound\":\"Trumpet\",\"expirySeconds\":7}}");
        var settings = UserSettings.Load(path);
        Check.True(!settings.Done.Show, "show read");
        Check.Equal(Sound.Ping, settings.Done.Sound);
        Check.Equal(TimeSpan.FromSeconds(15), settings.Done.Expiry);
    }

    [Case("an explicit null expiry means never")]
    static void ExplicitNever()
    {
        var path = NewPath();
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        File.WriteAllText(path, "{\"done\":{\"expirySeconds\":null}}");
        Check.Null(UserSettings.Load(path).Done.Expiry);
    }

    [Case("save then load returns the same, and the folder is created")]
    static void RoundTrip()
    {
        var path = NewPath();
        var settings = UserSettings.Defaults();
        settings.Permission.Sound = Sound.Alarm;
        settings.Question.Show = false;
        settings.Done.Expiry = null;
        settings.Save(path);
        settings.Permission.Expiry = TimeSpan.FromMinutes(2);
        settings.Save(path);
        var loaded = UserSettings.Load(path);
        Check.Equal(Sound.Alarm, loaded.Permission.Sound);
        Check.Equal(TimeSpan.FromMinutes(2), loaded.Permission.Expiry);
        Check.True(!loaded.Question.Show, "question hidden");
        Check.Null(loaded.Done.Expiry);
        Check.True(!File.Exists(path + ".tmp"), "no temporary file left");
    }

    [Case("the volume starts at 75%, survives save and load, and falls back when out of range")]
    static void Volume()
    {
        var path = NewPath();
        Check.Equal(75, UserSettings.Load(path).Volume);
        var settings = UserSettings.Defaults();
        foreach (var volume in new[] { 0, 35, 100 })
        {
            settings.Volume = volume;
            settings.Save(path);
            Check.Equal(volume, UserSettings.Load(path).Volume);
        }
        foreach (var wrong in new[] { "-5", "101", "\"loud\"", "null" })
        {
            File.WriteAllText(path, "{\"volume\":" + wrong + "}");
            Check.Equal(75, UserSettings.Load(path).Volume);
        }
    }

    [Case("the pinned panel starts off and unplaced, and its switch, state and place survive save and load")]
    static void PinnedPanelRoundTrip()
    {
        var path = NewPath();
        var fresh = UserSettings.Load(path).Pinned;
        Check.True(!fresh.On && !fresh.Closed && !fresh.OnTop, "off");
        Check.Equal(0, fresh.Width);
        var settings = UserSettings.Defaults();
        settings.Pinned = new PinnedPanel { On = true, Closed = true, OnTop = true, State = System.Windows.WindowState.Minimized, Left = -1920, Top = 40, Width = 480, Height = 900 };
        settings.Save(path);
        var pinned = UserSettings.Load(path).Pinned;
        Check.True(pinned.On && pinned.Closed && pinned.OnTop, "on, closed, on top");
        Check.Equal(System.Windows.WindowState.Minimized, pinned.State);
        Check.Equal("-1920,40,480,900", pinned.Left + "," + pinned.Top + "," + pinned.Width + "," + pinned.Height);
        File.WriteAllText(path, "{\"pinnedPanel\":{\"on\":\"yes\",\"state\":\"Sideways\",\"width\":-3}}");
        pinned = UserSettings.Load(path).Pinned;
        Check.True(!pinned.On, "a wrong switch stays off");
        Check.Equal(System.Windows.WindowState.Normal, pinned.State);
        Check.Equal(0, pinned.Width);
    }
    [Case("the panel's own place starts unset and survives save and load")]
    static void PanelPlaceRoundTrip()
    {
        var path = NewPath();
        Check.Equal(0, UserSettings.Load(path).PanelPlace.Width);
        var settings = UserSettings.Defaults();
        settings.PanelPlace = new WindowPlace { Left = 2400, Top = -300, Width = 420, Height = 610 };
        settings.Pinned.Left = 10;
        settings.Save(path);
        var loaded = UserSettings.Load(path);
        Check.Equal("2400,-300,420,610", loaded.PanelPlace.Left + "," + loaded.PanelPlace.Top + "," + loaded.PanelPlace.Width + "," + loaded.PanelPlace.Height);
        Check.Equal(10, loaded.Pinned.Left);
    }

    [Case("the pinned panel takes the cards' text size until it is given its own, for its rows and, if asked, its history cards")]
    static void PinnedPanelTextSize()
    {
        var cards = new Look { TextPercent = 130, Font = "Arial" };
        var pinned = UserSettings.Load(NewPath()).Pinned;
        Check.Equal(130, pinned.TextPercentFor(cards));
        Check.Equal(130, pinned.HistoryLook(cards).TextPercent);
        pinned.TextPercent = 170;
        Check.Equal(130, pinned.TextPercentFor(cards));
        pinned.OwnText = true;
        Check.Equal(170, pinned.TextPercentFor(cards));
        Check.Equal(130, pinned.HistoryLook(cards).TextPercent);
        pinned.HistoryToo = true;
        Check.Equal(170, pinned.HistoryLook(cards).TextPercent);
        Check.Equal("Arial", pinned.HistoryLook(cards).Font);
        Check.Equal(130, cards.TextPercent);
        pinned.OwnText = false;
        Check.Equal(130, pinned.HistoryLook(cards).TextPercent);
    }

    [Case("the pinned panel's own text size survives save and load, and falls back when out of range")]
    static void PinnedPanelTextSizeRoundTrip()
    {
        var path = NewPath();
        var settings = UserSettings.Defaults();
        settings.Pinned.OwnText = true;
        settings.Pinned.HistoryToo = true;
        settings.Pinned.TextPercent = 160;
        settings.Save(path);
        var pinned = UserSettings.Load(path).Pinned;
        Check.True(pinned.OwnText && pinned.HistoryToo, "own size, history too");
        Check.Equal(160, pinned.TextPercent);
        File.WriteAllText(path, "{\"pinnedPanel\":{\"textPercent\":900}}");
        Check.Equal(Look.NormalText, UserSettings.Load(path).Pinned.TextPercent);
    }

    [Case("the look starts as the original card: dark, border, glow, large icon, 3 lines, 384 wide")]
    static void DefaultLook()
    {
        var look = UserSettings.Load(NewPath()).Look;
        Check.Equal(Theme.Dark, look.Theme);
        Check.Equal(Highlight.Border, look.Highlight);
        Check.True(look.Glow, "glow");
        Check.Equal(IconSize.Large, look.Icon);
        Check.Equal("Segoe UI", look.Font);
        Check.Equal(3, look.Lines);
        Check.Equal(384, look.Width);
        Check.Equal(Look.AutomaticHeight, look.MinimumHeight);
    }

    [Case("a chosen look survives save and load")]
    static void LookRoundTrip()
    {
        var path = NewPath();
        var settings = UserSettings.Defaults();
        settings.Look = new Look { Theme = Theme.Light, Highlight = Highlight.Tint, Glow = false, Icon = IconSize.Small, Font = "Arial", TextPercent = 150, Lines = 8, Width = 640, MinimumHeight = 160 };
        settings.Save(path);
        var look = UserSettings.Load(path).Look;
        Check.Equal(Theme.Light, look.Theme);
        Check.Equal(Highlight.Tint, look.Highlight);
        Check.True(!look.Glow, "no glow");
        Check.Equal(IconSize.Small, look.Icon);
        Check.Equal("Arial", look.Font);
        Check.Equal(150, look.TextPercent);
        Check.Equal(8, look.Lines);
        Check.Equal(640, look.Width);
        Check.Equal(160, look.MinimumHeight);
    }

    [Case("a look value out of range falls back to the default for that field only")]
    static void LookOutOfRange()
    {
        var path = NewPath();
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        File.WriteAllText(path, "{\"look\":{\"theme\":\"1\",\"highlight\":\"Sparkles\",\"icon\":2,\"font\":\"Wingdings\",\"textPercent\":40,\"lines\":0,\"width\":5000,\"minimumHeight\":200}}");
        var look = UserSettings.Load(path).Look;
        Check.Equal(Theme.Dark, look.Theme);
        Check.Equal(Highlight.Border, look.Highlight);
        Check.Equal(IconSize.Large, look.Icon);
        Check.Equal(3, look.Lines);
        Check.Equal(384, look.Width);
        Check.Equal("Segoe UI", look.Font);
        Check.Equal(100, look.TextPercent);
        Check.Equal(200, look.MinimumHeight);
    }

    [Case("a larger text keeps the proportion between title, text and command")]
    static void LargerText()
    {
        Check.Equal(16.0, new Look().Scaled(16));
        var larger = new Look { TextPercent = 150 };
        Check.Equal(24.0, larger.Scaled(16));
        Check.Equal(19.5, larger.Scaled(13));
        Check.Equal(18.0, larger.Scaled(12));
    }

    [Case("the automatic theme follows Windows, and a fixed one does not")]
    static void AutomaticTheme()
    {
        Check.True(new Look { Theme = Theme.Automatic }.IsLight(true), "light with Windows light");
        Check.True(!new Look { Theme = Theme.Automatic }.IsLight(false), "dark with Windows dark");
        Check.True(!new Look { Theme = Theme.Dark }.IsLight(true), "always dark");
        Check.True(new Look { Theme = Theme.Light }.IsLight(false), "always light");
    }

    [Case("the language is automatic by default, and a chosen one survives save and load")]
    static void Language()
    {
        var path = NewPath();
        Check.Null(UserSettings.Load(path).Language);
        var settings = UserSettings.Defaults();
        settings.Language = Locale.Es;
        settings.Save(path);
        Check.Equal(Locale.Es, UserSettings.Load(path).Language);
        Check.True(File.ReadAllText(path).Contains("\"language\":\"es\""), "stored as es");
        File.WriteAllText(path, "{\"language\":\"klingon\"}");
        Check.Null(UserSettings.Load(path).Language);
        File.WriteAllText(path, "{\"language\":\"7\"}");
        Check.Null(UserSettings.Load(path).Language);
    }

    [Case("the panel groups by project by default, and a chosen layout survives save and load")]
    static void Panel()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-panel-" + Guid.NewGuid().ToString("N") + ".json");
        var settings = UserSettings.Defaults();
        Check.Equal(PanelLayout.ByProject, settings.Panel);
        Check.True(!settings.IconOpensHistory, "the icon opens the sessions by default");
        settings.Panel = PanelLayout.Together;
        settings.IconOpensHistory = true;
        settings.Save(path);
        Check.Equal(PanelLayout.Together, UserSettings.Load(path).Panel);
        Check.True(UserSettings.Load(path).IconOpensHistory, "the click choice survives");
        File.WriteAllText(path, "{\"panel\":\"Sideways\"}");
        Check.Equal(PanelLayout.ByProject, UserSettings.Load(path).Panel);
    }
}
