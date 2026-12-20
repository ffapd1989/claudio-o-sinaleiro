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

public sealed class UserSettings
{
    public static readonly TimeSpan?[] ExpiryOptions =
    {
        null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(5),
    };

    public KindSettings Permission;
    public KindSettings Question;
    public KindSettings Done;
    public Locale? Language;

    public KindSettings Of(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Permission: return Permission;
            case NoticeKind.Question: return Question;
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
            { "language", Language.HasValue ? Language.Value.ToString().ToLowerInvariant() : null },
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
