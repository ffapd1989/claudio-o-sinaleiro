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
}
