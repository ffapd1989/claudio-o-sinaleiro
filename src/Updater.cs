using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using File = System.IO.File;

public sealed class Updater
{
    const string LatestRelease = "https://api.github.com/repos/ffapd1989/claudio-o-sinaleiro/releases/latest";
    const string Asset = "Sinaleiro.exe";
    static readonly Regex ReleasePattern = new Regex(@"^v(\d{1,9})\.(\d{1,9})\.(\d{1,9})$");

    readonly string exe;
    readonly string current;
    readonly Action<Action> onInterface;
    readonly Func<string> fetch;
    string download;

    public Updater(string exe, string current, Action<Action> onInterface, Func<string> fetch = null)
    {
        this.exe = exe;
        this.current = current;
        this.onInterface = onInterface;
        this.fetch = fetch ?? FetchLatestRelease;
    }

    public string Available { get; private set; }

    public bool Checking { get; private set; }

    public DateTime? Checked { get; private set; }

    public bool CheckFailed { get; private set; }

    public string CheckError { get; private set; }

    public event Action Found;

    public event Action Installed;

    public static string ReleaseOf(string buildVersion)
    {
        var tag = (buildVersion ?? "").Split(' ')[0];
        return ReleasePattern.IsMatch(tag) ? tag : null;
    }

    public static bool Newer(string candidate, string current)
    {
        var offered = ReleasePattern.Match(candidate ?? "");
        var running = ReleasePattern.Match(current ?? "");
        if (!offered.Success || !running.Success) return false;
        for (var part = 1; part <= 3; part++)
        {
            var offeredPart = int.Parse(offered.Groups[part].Value);
            var runningPart = int.Parse(running.Groups[part].Value);
            if (offeredPart != runningPart) return offeredPart > runningPart;
        }
        return false;
    }

    public static string[] LatestOf(string json)
    {
        IDictionary<string, object> release;
        try
        {
            release = new JavaScriptSerializer().DeserializeObject(json ?? "") as IDictionary<string, object>;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        object value;
        if (release == null || !release.TryGetValue("tag_name", out value) || !(value is string)) return null;
        var tag = (string)value;
        var assets = release.TryGetValue("assets", out value) ? value as object[] : null;
        var asset = (assets ?? new object[0]).OfType<IDictionary<string, object>>()
            .FirstOrDefault(item => item.TryGetValue("name", out value) && Asset.Equals(value));
        if (asset == null || !asset.TryGetValue("browser_download_url", out value) || !(value is string)) return null;
        return new[] { tag, (string)value };
    }

    public static void Swap(string exe, string replacement)
    {
        var old = exe + ".old";
        if (File.Exists(old)) File.Delete(old);
        File.Move(exe, old);
        try
        {
            File.Move(replacement, exe);
        }
        catch
        {
            File.Move(old, exe);
            throw;
        }
    }

    public static void CleanUp(string exe)
    {
        try
        {
            File.Delete(exe + ".old");
        }
        catch (System.IO.IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    public void Check(Action done = null)
    {
        Checking = true;
        Task.Run(() =>
        {
            string[] latest = null;
            string error = null;
            try
            {
                latest = LatestOf(fetch());
            }
            catch (WebException failure)
            {
                error = failure.Message;
            }
            onInterface(() =>
            {
                Checking = false;
                CheckFailed = latest == null;
                CheckError = error;
                if (latest != null) Checked = DateTime.Now;
                if (latest != null && Newer(latest[0], current))
                {
                    var first = Available != latest[0];
                    Available = latest[0];
                    download = latest[1];
                    var found = Found;
                    if (first && found != null) found();
                }
                if (done != null) done();
            });
        });
    }

    static string FetchLatestRelease()
    {
        using (var client = Client())
        {
            client.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            return client.DownloadString(LatestRelease);
        }
    }

    public void Install(Action<string> done)
    {
        var tag = Available;
        var address = download;
        Task.Run(() =>
        {
            string error = null;
            var temporary = exe + ".download";
            try
            {
                using (var client = Client()) client.DownloadFile(address, temporary);
                if (ReleaseOf(FileVersionInfo.GetVersionInfo(temporary).ProductVersion) != tag) throw new InvalidOperationException(Asset + " is not " + tag);
                Swap(exe, temporary);
            }
            catch (WebException failure)
            {
                error = failure.Message;
            }
            catch (System.IO.IOException failure)
            {
                error = failure.Message;
            }
            catch (UnauthorizedAccessException failure)
            {
                error = failure.Message;
            }
            catch (InvalidOperationException failure)
            {
                error = failure.Message;
            }
            finally
            {
                try
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                }
                catch (System.IO.IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
            onInterface(() =>
            {
                done(error);
                var installed = Installed;
                if (error == null && installed != null) installed();
            });
        });
    }

    static WebClient Client()
    {
        var client = new WebClient { Encoding = Encoding.UTF8 };
        client.Headers[HttpRequestHeader.UserAgent] = "claudio-o-sinaleiro";
        return client;
    }
}
