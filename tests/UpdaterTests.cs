using System;
using File = System.IO.File;

static class UpdaterTests
{
    [Case("update: only a release build has a release version")]
    static void ReleaseOf()
    {
        Check.Equal("v1.2.3", Updater.ReleaseOf("v1.2.3 (2026-12-20)"));
        Check.Equal("v1.0.0", Updater.ReleaseOf("v1.0.0"));
        Check.Null(Updater.ReleaseOf("dev (2026-12-20)"));
        Check.Null(Updater.ReleaseOf("v1.0.0-3-gabc1234-dirty (2026-12-20)"));
        Check.Null(Updater.ReleaseOf("370e6bf (2026-12-20)"));
        Check.Null(Updater.ReleaseOf(null));
    }

    [Case("update: a release is newer by major, then minor, then patch, as numbers")]
    static void Newer()
    {
        Check.True(Updater.Newer("v1.0.1", "v1.0.0"), "patch");
        Check.True(Updater.Newer("v1.10.0", "v1.9.9"), "minor as a number");
        Check.True(Updater.Newer("v2.0.0", "v1.99.99"), "major");
        Check.True(!Updater.Newer("v1.0.0", "v1.0.0"), "same");
        Check.True(!Updater.Newer("v0.9.0", "v1.0.0"), "older");
        Check.True(!Updater.Newer("latest", "v1.0.0"), "not a version");
        Check.True(!Updater.Newer("v1.0.1", "dev"), "running build is not a release");
    }

    [Case("update: the latest release gives its tag and the Sinaleiro.exe address, or nothing")]
    static void LatestOf()
    {
        var latest = Updater.LatestOf("{\"tag_name\":\"v1.1.0\",\"assets\":[{\"name\":\"notes.txt\",\"browser_download_url\":\"https://x/notes.txt\"},{\"name\":\"Sinaleiro.exe\",\"browser_download_url\":\"https://x/Sinaleiro.exe\"}]}");
        Check.Equal("v1.1.0", latest[0]);
        Check.Equal("https://x/Sinaleiro.exe", latest[1]);
        Check.Null(Updater.LatestOf("{\"tag_name\":\"v1.1.0\",\"assets\":[]}"));
        Check.Null(Updater.LatestOf("{\"message\":\"Not Found\"}"));
        Check.Null(Updater.LatestOf("<html>rate limited</html>"));
        Check.Null(Updater.LatestOf(null));
    }

    const string Release = "{{\"tag_name\":\"{0}\",\"assets\":[{{\"name\":\"Sinaleiro.exe\",\"browser_download_url\":\"https://x/Sinaleiro.exe\"}}]}}";

    static Updater Asked(Updater updater)
    {
        using (var answered = new System.Threading.ManualResetEventSlim())
        {
            updater.Check(answered.Set);
            Check.True(answered.Wait(5000), "the check answers");
        }
        Check.True(!updater.Checking, "not checking after the answer");
        return updater;
    }

    [Case("update: a check says the copy is up to date, or offers the newer release once")]
    static void CheckAnswers()
    {
        var latest = "v1.2.0";
        var announced = 0;
        var checkingWhileAsking = false;
        Updater updater = null;
        updater = new Updater("Sinaleiro.exe", "v1.2.0", action => action(), () =>
        {
            checkingWhileAsking = updater.Checking;
            return string.Format(Release, latest);
        });
        updater.Found += () => announced++;
        Check.Null(updater.Checked);
        Asked(updater);
        Check.True(checkingWhileAsking, "checking while the answer is on its way");
        Check.True(updater.Checked != null && !updater.CheckFailed, "up to date");
        Check.Null(updater.Available);
        latest = "v1.3.0";
        Asked(updater);
        Asked(updater);
        Check.Equal("v1.3.0", updater.Available);
        Check.Equal(1, announced);
    }

    [Case("update: a check that fails says why and keeps what the last one found")]
    static void CheckFails()
    {
        Func<string> answer = () => string.Format(Release, "v1.3.0");
        var updater = Asked(new Updater("Sinaleiro.exe", "v1.2.0", action => action(), () => answer()));
        var checkedAt = updater.Checked;
        answer = () => { throw new System.Net.WebException("offline"); };
        Asked(updater);
        Check.True(updater.CheckFailed, "failed");
        Check.Equal("offline", updater.CheckError);
        Check.Equal("v1.3.0", updater.Available);
        Check.Equal(checkedAt, updater.Checked);
        answer = () => "<html>rate limited</html>";
        Asked(updater);
        Check.True(updater.CheckFailed, "an answer that is not a release fails");
        Check.Null(updater.CheckError);
        answer = () => string.Format(Release, "v1.3.0");
        Check.True(!Asked(updater).CheckFailed, "a later check clears the failure");
    }

    static string NewFolder()
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-update-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        return folder;
    }

    [Case("update: the swap puts the download in place and keeps the running file as .old")]
    static void Swap()
    {
        var folder = NewFolder();
        var exe = System.IO.Path.Combine(folder, "Sinaleiro.exe");
        var download = exe + ".download";
        File.WriteAllText(exe, "old");
        File.WriteAllText(exe + ".old", "older");
        File.WriteAllText(download, "new");
        Updater.Swap(exe, download);
        Check.Equal("new", File.ReadAllText(exe));
        Check.Equal("old", File.ReadAllText(exe + ".old"));
        Check.True(!File.Exists(download), "download moved");
        Updater.CleanUp(exe);
        Check.True(!File.Exists(exe + ".old"), ".old removed at the next start");
    }

    [Case("update: a swap that fails puts the running file back")]
    static void SwapFails()
    {
        var folder = NewFolder();
        var exe = System.IO.Path.Combine(folder, "Sinaleiro.exe");
        File.WriteAllText(exe, "old");
        var threw = false;
        try
        {
            Updater.Swap(exe, exe + ".missing");
        }
        catch (System.IO.IOException)
        {
            threw = true;
        }
        Check.True(threw, "failure reported");
        Check.Equal("old", File.ReadAllText(exe));
    }

    [Case("uninstall: a standalone copy leaves the installation of the same machine alone")]
    static void Leftovers()
    {
        var app = @"C:\Users\u\AppData\Local\claudio-o-sinaleiro";
        var settings = @"C:\Users\u\AppData\Roaming\claudio-o-sinaleiro";
        var installedExe = app + @"\versions\abc\Sinaleiro.exe";
        var downloaded = @"C:\Users\u\Downloads\Sinaleiro.exe";
        Check.True(Uninstall.IsInstalledCopy(installedExe, app), "installed copy");
        Check.True(!Uninstall.IsInstalledCopy(downloaded, app), "downloaded copy");
        var installed = string.Join(" & ", Uninstall.Leftovers(installedExe, app, settings, true));
        Check.True(installed.Contains("rmdir /s /q \"" + app + "\"") && installed.Contains(settings) && !installed.Contains("del "), "installed: both folders");
        var alone = string.Join(" & ", Uninstall.Leftovers(downloaded, app, settings, false));
        Check.True(alone.Contains("rmdir /s /q \"" + app + "\"") && alone.Contains("del /f /q \"" + downloaded + "\""), "standalone alone: log folder and the exe");
        var beside = string.Join(" & ", Uninstall.Leftovers(downloaded, app, settings, true));
        Check.True(!beside.Contains("\"" + app + "\"") && beside.Contains(downloaded), "standalone beside an installation keeps it");
    }
}
