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
