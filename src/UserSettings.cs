using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using Directory = System.IO.Directory;
using File = System.IO.File;

public sealed class KindSettings
{
    public bool Show;
    public Sound Sound;
    public TimeSpan? Expiry;
}

public class WindowPlace
{
    public int Left;
    public int Top;
    public int Width;
    public int Height;
}

public sealed class PinnedPanel : WindowPlace
{
    public bool On;
    public bool Closed;
    public bool OnTop;
    public bool OwnText;
    public bool HistoryToo;
    public int TextPercent = Look.NormalText;
    public System.Windows.WindowState State;

    public int TextPercentFor(Look cards)
    {
        return OwnText ? TextPercent : cards.TextPercent;
    }

    public Look HistoryLook(Look cards)
    {
        return OwnText && HistoryToo ? cards.Sized(TextPercent) : cards;
    }
}

public sealed class UserSettings
{
    public static readonly TimeSpan?[] ExpiryOptions =
    {
        null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(5),
    };

    public const int LoudestVolume = 100;
    public const int VolumeStep = 5;

    public KindSettings Permission;
    public KindSettings Question;
    public KindSettings Done;
    public KindSettings Subagent;
    public int Volume = 75;
    public Locale? Language;
    public PanelLayout Panel;
    public bool IconOpensHistory;
    public PinnedPanel Pinned = new PinnedPanel();
    public WindowPlace PanelPlace = new WindowPlace();
    public Look Look = new Look();

    public KindSettings Of(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Permission: return Permission;
            case NoticeKind.Question: return Question;
            case NoticeKind.Subagent: return Subagent;
            default: return Done;
        }
    }

    public static UserSettings Defaults()
    {
        return new UserSettings
        {
            Permission = new KindSettings { Show = true, Sound = Sound.Knock, Expiry = null },
            Question = new KindSettings { Show = true, Sound = Sound.Chime, Expiry = null },
            Done = new KindSettings { Show = true, Sound = Sound.Ping, Expiry = TimeSpan.FromSeconds(15) },
            Subagent = new KindSettings { Show = false, Sound = Sound.Bubble, Expiry = TimeSpan.FromSeconds(15) },
        };
    }

    public static string DefaultPath()
    {
        return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "claudio-o-sinaleiro", "settings.json");
    }

    public static UserSettings Load(string path)
    {
        var settings = Defaults();
        IDictionary<string, object> fields = null;
        try
        {
            if (File.Exists(path)) fields = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(path)) as IDictionary<string, object>;
        }
        catch (ArgumentException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (System.IO.IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        if (fields == null) return settings;
        Read(fields, "permission", settings.Permission);
        Read(fields, "question", settings.Question);
        Read(fields, "done", settings.Done);
        Read(fields, "subagent", settings.Subagent);
        settings.Volume = Number(fields, "volume", 0, LoudestVolume, settings.Volume);
        ReadLook(fields, settings.Look);
        settings.Panel = Choice(fields, "panel", settings.Panel);
        object opensHistory;
        if (fields.TryGetValue("iconOpensHistory", out opensHistory) && opensHistory is bool) settings.IconOpensHistory = (bool)opensHistory;
        ReadPinned(fields, settings.Pinned);
        object panelPlace;
        if (fields.TryGetValue("panelPlace", out panelPlace) && panelPlace is IDictionary<string, object>) ReadPlace((IDictionary<string, object>)panelPlace, settings.PanelPlace);
        object language;
        Locale locale;
        if (fields.TryGetValue("language", out language) && language is string && Enum.TryParse((string)language, true, out locale) && Enum.IsDefined(typeof(Locale), locale)) settings.Language = locale;
        return settings;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        var json = new JavaScriptSerializer().Serialize(new Dictionary<string, object>
        {
            { "permission", Write(Permission) },
            { "question", Write(Question) },
            { "done", Write(Done) },
            { "subagent", Write(Subagent) },
            { "volume", Volume },
            { "look", Write(Look) },
            { "language", Language.HasValue ? Language.Value.ToString().ToLowerInvariant() : null },
            { "panel", Panel.ToString() },
            { "iconOpensHistory", IconOpensHistory },
            { "pinnedPanel", Write(Pinned) },
            { "panelPlace", WritePlace(PanelPlace) },
        });
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, json);
        if (File.Exists(path)) File.Replace(temporary, path, null);
        else File.Move(temporary, path);
    }

    static void Read(IDictionary<string, object> fields, string name, KindSettings target)
    {
        object value;
        var kind = fields.TryGetValue(name, out value) ? value as IDictionary<string, object> : null;
        if (kind == null) return;
        if (kind.TryGetValue("show", out value) && value is bool) target.Show = (bool)value;
        Sound sound;
        if (kind.TryGetValue("sound", out value) && value is string && Enum.IsDefined(typeof(Sound), value) && Enum.TryParse((string)value, out sound)) target.Sound = sound;
        if (!kind.TryGetValue("expirySeconds", out value)) return;
        if (value == null) target.Expiry = null;
        else if (value is int)
        {
            var seconds = TimeSpan.FromSeconds((int)value);
            if (ExpiryOptions.Contains(seconds)) target.Expiry = seconds;
        }
    }

    static void ReadLook(IDictionary<string, object> fields, Look target)
    {
        object value;
        var look = fields.TryGetValue("look", out value) ? value as IDictionary<string, object> : null;
        if (look == null) return;
        target.Theme = Choice(look, "theme", target.Theme);
        target.Highlight = Choice(look, "highlight", target.Highlight);
        target.Icon = Choice(look, "icon", target.Icon);
        if (look.TryGetValue("glow", out value) && value is bool) target.Glow = (bool)value;
        if (look.TryGetValue("font", out value) && value is string && Look.Fonts.Contains((string)value)) target.Font = (string)value;
        target.TextPercent = Number(look, "textPercent", Look.NormalText, Look.LargestText, target.TextPercent);
        target.Lines = Number(look, "lines", 1, Look.MostLines, target.Lines);
        target.Width = Number(look, "width", Look.NarrowestWidth, Look.WidestWidth, target.Width);
        target.MinimumHeight = Number(look, "minimumHeight", Look.AutomaticHeight, Look.TallestMinimum, target.MinimumHeight);
    }

    static void ReadPinned(IDictionary<string, object> fields, PinnedPanel target)
    {
        object value;
        var pinned = fields.TryGetValue("pinnedPanel", out value) ? value as IDictionary<string, object> : null;
        if (pinned == null) return;
        target.On = Flag(pinned, "on");
        target.Closed = Flag(pinned, "closed");
        target.OnTop = Flag(pinned, "onTop");
        target.OwnText = Flag(pinned, "ownText");
        target.HistoryToo = Flag(pinned, "historyToo");
        target.TextPercent = Number(pinned, "textPercent", Look.NormalText, Look.LargestText, target.TextPercent);
        target.State = Choice(pinned, "state", target.State);
        ReadPlace(pinned, target);
    }

    static void ReadPlace(IDictionary<string, object> fields, WindowPlace target)
    {
        target.Left = Number(fields, "left", int.MinValue, int.MaxValue, 0);
        target.Top = Number(fields, "top", int.MinValue, int.MaxValue, 0);
        target.Width = Number(fields, "width", 0, int.MaxValue, 0);
        target.Height = Number(fields, "height", 0, int.MaxValue, 0);
    }

    static bool Flag(IDictionary<string, object> fields, string name)
    {
        object value;
        return fields.TryGetValue(name, out value) && value is bool && (bool)value;
    }

    static T Choice<T>(IDictionary<string, object> fields, string name, T fallback)
    {
        object value;
        return fields.TryGetValue(name, out value) && value is string && Enum.IsDefined(typeof(T), value) ? (T)Enum.Parse(typeof(T), (string)value) : fallback;
    }

    static int Number(IDictionary<string, object> fields, string name, int least, int most, int fallback)
    {
        object value;
        return fields.TryGetValue(name, out value) && value is int && (int)value >= least && (int)value <= most ? (int)value : fallback;
    }

    static Dictionary<string, object> Write(PinnedPanel pinned)
    {
        var written = WritePlace(pinned);
        written["on"] = pinned.On;
        written["closed"] = pinned.Closed;
        written["onTop"] = pinned.OnTop;
        written["ownText"] = pinned.OwnText;
        written["historyToo"] = pinned.HistoryToo;
        written["textPercent"] = pinned.TextPercent;
        written["state"] = pinned.State.ToString();
        return written;
    }

    static Dictionary<string, object> WritePlace(WindowPlace place)
    {
        return new Dictionary<string, object>
        {
            { "left", place.Left },
            { "top", place.Top },
            { "width", place.Width },
            { "height", place.Height },
        };
    }

    static Dictionary<string, object> Write(Look look)
    {
        return new Dictionary<string, object>
        {
            { "theme", look.Theme.ToString() },
            { "highlight", look.Highlight.ToString() },
            { "glow", look.Glow },
            { "icon", look.Icon.ToString() },
            { "font", look.Font },
            { "textPercent", look.TextPercent },
            { "lines", look.Lines },
            { "width", look.Width },
            { "minimumHeight", look.MinimumHeight },
        };
    }

    static Dictionary<string, object> Write(KindSettings kind)
    {
        return new Dictionary<string, object>
        {
            { "show", kind.Show },
            { "sound", kind.Sound.ToString() },
            { "expirySeconds", kind.Expiry.HasValue ? (object)(int)kind.Expiry.Value.TotalSeconds : null },
        };
    }
}
