using System;
using System.Linq;
using File = System.IO.File;

static class LifecycleTests
{
    static string NewFolder()
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-tests-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        return folder;
    }

    [Case("the log keeps lines and never the message of an error")]
    static void LogWithoutMessage()
    {
        var folder = NewFolder();
        var log = new Log(folder);
        log.Write("start");
        try { throw new InvalidOperationException("secret command npm test"); }
        catch (InvalidOperationException error) { log.Write(error); }
        var text = File.ReadAllText(System.IO.Path.Combine(folder, "sinaleiro.log"));
        Check.True(text.Contains("start"), "line kept");
        Check.True(text.Contains("InvalidOperationException"), "error type kept");
        Check.True(!text.Contains("secret command"), "message left out");
    }

    [Case("the log turns into sinaleiro.log.1 above 1 MB")]
    static void LogRotates()
    {
        var folder = NewFolder();
        var log = new Log(folder);
        var line = new string('x', 1000);
        for (var index = 0; index < 1100; index++) log.Write(line);
        Check.True(File.Exists(System.IO.Path.Combine(folder, "sinaleiro.log.1")), "rotated");
        Check.True(new System.IO.FileInfo(System.IO.Path.Combine(folder, "sinaleiro.log")).Length < 1024 * 1024, "current file small");
    }

    [Case("crash times are kept in a file, and junk lines are skipped")]
    static void CrashFile()
    {
        var path = System.IO.Path.Combine(NewFolder(), "crashes.txt");
        Check.Equal(0, Crashes.Load(path).Count);
        var first = new DateTime(2026, 1, 1, 10, 0, 0);
        Crashes.Add(path, first);
        Crashes.Add(path, first.AddMinutes(1));
        File.AppendAllText(path, "junk\n");
        var loaded = Crashes.Load(path);
        Check.Equal(2, loaded.Count);
        Check.Equal(first, loaded[0]);
    }

    [Case("switch to the newest version only when it exists, differs and nothing is held")]
    static void Switch()
    {
        Func<string, bool> exists = path => path != @"C:\gone\Sinaleiro.exe";
        Check.True(Versions.ShouldSwitch(@"C:\v2\Sinaleiro.exe", @"C:\v1\Sinaleiro.exe", 0, exists), "newer, idle");
        Check.True(!Versions.ShouldSwitch(@"C:\v2\Sinaleiro.exe", @"C:\v1\Sinaleiro.exe", 1, exists), "a notice is held");
        Check.True(!Versions.ShouldSwitch(@"c:\V1\sinaleiro.exe", @"C:\v1\Sinaleiro.exe", 0, exists), "same file");
        Check.True(!Versions.ShouldSwitch(@"C:\gone\Sinaleiro.exe", @"C:\v1\Sinaleiro.exe", 0, exists), "missing file");
        Check.True(!Versions.ShouldSwitch(null, @"C:\v1\Sinaleiro.exe", 0, exists), "no current.txt");
    }
}
