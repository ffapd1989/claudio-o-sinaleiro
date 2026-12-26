using System;
using Directory = System.IO.Directory;
using File = System.IO.File;

static class InstalledUpdateTests
{
    static readonly DateTime Noon = new DateTime(2026, 1, 1, 12, 0, 0);
    const string Own = @"C:\app\versions\aaa\Sinaleiro.exe";

    static string NewFolder(string current)
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        if (current != null) File.WriteAllText(System.IO.Path.Combine(folder, "current.txt"), current);
        return folder;
    }

    static void Checked(string folder, string result, DateTime at)
    {
        File.WriteAllText(System.IO.Path.Combine(folder, InstalledUpdate.LastCheckFile), result + " " + at.ToUniversalTime().ToString("o"));
    }

    [Case("installed update: the last check reads as its result and its time, or as nothing")]
    static void LastCheck()
    {
        var read = InstalledUpdate.Parse("unchanged 2026-01-01T15:00:00.0000000Z");
        Check.Equal("unchanged", read.Result);
        Check.Equal(new DateTime(2026, 1, 1, 15, 0, 0, DateTimeKind.Utc).ToLocalTime(), read.At);
        Check.Null(InstalledUpdate.Parse(""));
        Check.Null(InstalledUpdate.Parse("unchanged"));
        Check.Null(InstalledUpdate.Parse("unchanged yesterday"));
        Check.Null(InstalledUpdate.Parse(null));
    }

    [Case("installed update: the status says what the last check found")]
    static void Status()
    {
        var texts = Texts.For(Locale.En);
        var folder = NewFolder(Own);
        var update = new InstalledUpdate(folder, Own, () => true);
        Check.Equal("", update.Status(texts, Noon));
        Checked(folder, "unchanged", Noon.AddMinutes(-3));
        Check.Equal(string.Format(texts.UpToDate, "3 min ago"), update.Status(texts, Noon));
        Checked(folder, "installed", Noon.AddMinutes(-3));
        Check.Equal(string.Format(texts.UpToDate, "3 min ago"), update.Status(texts, Noon));
        Checked(folder, "failed", Noon);
        Check.Equal(texts.UpdateFailedNotice, update.Status(texts, Noon));
        Checked(folder, "unreachable", Noon);
        Check.Equal(string.Format(texts.UpdateCheckFailed, texts.UpdateUnreachable), update.Status(texts, Noon));
    }

    [Case("installed update: a newer version that waits to take over is told, whatever the last check said")]
    static void WaitsToTakeOver()
    {
        var texts = Texts.For(Locale.En);
        var folder = NewFolder(@"C:\app\versions\bbb\Sinaleiro.exe");
        var update = new InstalledUpdate(folder, Own, () => true);
        Checked(folder, "installed", Noon);
        Check.Equal(texts.UpdateInstalledWaits, update.Status(texts, Noon));
        Checked(folder, "unchanged", Noon);
        Check.Equal(texts.UpdateInstalledWaits, update.Status(texts, Noon));
    }

    [Case("installed update: a check asked by hand is checking until the update task writes its result, or for 10 minutes")]
    static void Checking()
    {
        var texts = Texts.For(Locale.En);
        var folder = NewFolder(Own);
        var started = 0;
        var update = new InstalledUpdate(folder, Own, () => { started++; return true; });
        Checked(folder, "unchanged", Noon.AddMinutes(-8));
        Check.True(!update.Checking(Noon), "not asked yet");
        update.Check(Noon);
        Check.Equal(1, started);
        Check.True(update.Checking(Noon.AddSeconds(30)), "the old result does not count");
        Check.Equal(texts.UpdateChecking, update.Status(texts, Noon.AddSeconds(30)));
        Check.True(!update.Checking(Noon.AddMinutes(10)), "gives up");
        Checked(folder, "unchanged", Noon.AddSeconds(40));
        Check.True(!update.Checking(Noon.AddSeconds(41)), "answered");
        Check.Equal(string.Format(texts.UpToDate, "now"), update.Status(texts, Noon.AddSeconds(41)));
    }

    [Case("installed update: a missing update task is told instead of checking forever")]
    static void NoTask()
    {
        var texts = Texts.For(Locale.En);
        var update = new InstalledUpdate(NewFolder(Own), Own, () => false);
        update.Check(Noon);
        Check.True(!update.Checking(Noon), "not checking");
        Check.Equal(string.Format(texts.UpdateCheckFailed, texts.UpdateTaskMissing), update.Status(texts, Noon));
    }
}
