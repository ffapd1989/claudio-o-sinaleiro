using System;
using System.Text;
using Directory = System.IO.Directory;
using File = System.IO.File;
using FileInfo = System.IO.FileInfo;

public sealed class Log
{
    const long MaxSize = 1024 * 1024;

    readonly string file;
    readonly object guard = new object();

    public Log(string folder)
    {
        Directory.CreateDirectory(folder);
        file = System.IO.Path.Combine(folder, "sinaleiro.log");
    }

    public static string AppFolder
    {
        get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "claudio-o-sinaleiro"); }
    }

    public void Write(string line)
    {
        lock (guard)
        {
            try
            {
                var info = new FileInfo(file);
                if (info.Exists && info.Length > MaxSize)
                {
                    var old = file + ".1";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(file, old);
                }
                File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + line + Environment.NewLine, Encoding.UTF8);
            }
            catch (System.IO.IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    public void Write(Exception error)
    {
        var text = new StringBuilder("error");
        for (var current = error; current != null; current = current.InnerException)
            text.Append(Environment.NewLine).Append(current.GetType().FullName).Append(Environment.NewLine).Append(current.StackTrace);
        Write(text.ToString());
    }
}

public sealed class LastCheck
{
    public string Result;
    public DateTime At;
}

public sealed class InstalledUpdate
{
    public const string Task = "Claudio-O-Sinaleiro (update)";
    public const string LastCheckFile = "last-check.txt";
    static readonly TimeSpan LongestCheck = TimeSpan.FromMinutes(10);

    readonly string folder;
    readonly string own;
    readonly Func<bool> startTask;
    DateTime? asked;
    bool taskMissing;

    public InstalledUpdate(string folder, string own, Func<bool> startTask)
    {
        this.folder = folder;
        this.own = own;
        this.startTask = startTask;
    }

    public static bool StartTask()
    {
        try
        {
            using (var schtasks = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("schtasks.exe", "/run /tn \"" + Task + "\"") { CreateNoWindow = true, UseShellExecute = false }))
            {
                schtasks.WaitForExit();
                return schtasks.ExitCode == 0;
            }
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    public static LastCheck Parse(string text)
    {
        var parts = (text ?? "").Trim().Split(' ');
        DateTime at;
        if (parts.Length != 2 || !DateTime.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out at)) return null;
        return new LastCheck { Result = parts[0], At = at.ToLocalTime() };
    }

    public void Check(DateTime now)
    {
        taskMissing = !startTask();
        asked = taskMissing ? (DateTime?)null : now;
    }

    public bool Checking(DateTime now)
    {
        if (asked == null || now - asked.Value >= LongestCheck) return false;
        var last = Last();
        return last == null || last.At < asked.Value;
    }

    public string Status(Texts texts, DateTime now)
    {
        if (taskMissing) return string.Format(texts.UpdateCheckFailed, texts.UpdateTaskMissing);
        if (Checking(now)) return texts.UpdateChecking;
        var last = Last();
        if (last == null) return "";
        if (last.Result == "failed") return texts.UpdateFailedNotice;
        if (last.Result == "unreachable") return string.Format(texts.UpdateCheckFailed, texts.UpdateUnreachable);
        if (!string.Equals(Versions.Current(folder), own, StringComparison.OrdinalIgnoreCase)) return texts.UpdateInstalledWaits;
        return string.Format(texts.UpToDate, Age.Since(last.At, now, texts));
    }

    LastCheck Last()
    {
        try
        {
            var path = System.IO.Path.Combine(folder, LastCheckFile);
            return File.Exists(path) ? Parse(File.ReadAllText(path)) : null;
        }
        catch (System.IO.IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}

public static class Versions
{
    public static string Build()
    {
        var attribute = (System.Reflection.AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(typeof(Versions).Assembly, typeof(System.Reflection.AssemblyInformationalVersionAttribute));
        return attribute != null ? attribute.InformationalVersion : "dev";
    }

    public static string Current(string folder)
    {
        try
        {
            var path = System.IO.Path.Combine(folder, "current.txt");
            return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
        }
        catch (System.IO.IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static bool ShouldSwitch(string current, string own, int held, Func<string, bool> exists)
    {
        if (string.IsNullOrEmpty(current) || held > 0) return false;
        if (string.Equals(current, own, StringComparison.OrdinalIgnoreCase)) return false;
        return exists(current);
    }
}
