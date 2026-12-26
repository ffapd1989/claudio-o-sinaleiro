using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Directory = System.IO.Directory;
using File = System.IO.File;

public enum ConnectionState { NotConnected, NeedsRepair, Waiting, Receiving, Unreadable, NoClaudeCode, HooksOff, Blocked, PortTaken }

public sealed class LastEvent
{
    public DateTime At;
    public string Project;
}

public sealed class Connection
{
    public ConnectionState State;
    public int Installed;
    public bool Present;
    public bool FileExists;
    public LastEvent Last;

    public static ConnectionState StateOf(HooksStatus hooks, bool folderExists, bool blocked, bool listening, bool eventArrived)
    {
        if (hooks.Unreadable) return ConnectionState.Unreadable;
        if (!folderExists) return ConnectionState.NoClaudeCode;
        if (blocked) return ConnectionState.Blocked;
        if (!hooks.Present) return ConnectionState.NotConnected;
        if (hooks.Installed < ClaudeHooks.Events.Length) return ConnectionState.NeedsRepair;
        if (hooks.Off) return ConnectionState.HooksOff;
        if (!listening) return ConnectionState.PortTaken;
        return eventArrived ? ConnectionState.Receiving : ConnectionState.Waiting;
    }

    public static Connection Read(string path, IEnumerable<string> managed, bool listening, LastEvent last)
    {
        var folder = System.IO.Path.GetDirectoryName(path);
        var hooks = ClaudeHooks.Read(path);
        var blocked = !hooks.Unreadable && ManagedSettings.Block(managed, hooks.AllowedUrls, ClaudeHooks.Url);
        return new Connection
        {
            State = StateOf(hooks, Directory.Exists(folder), blocked, listening, last != null),
            Installed = hooks.Installed,
            Present = hooks.Present,
            FileExists = File.Exists(path),
            Last = last,
        };
    }
}

public static class ManagedSettings
{
    const string PolicyKey = @"SOFTWARE\Policies\ClaudeCode";
    const string PolicyValue = "Settings";

    public static IList<string> Sources(string claudeFolder)
    {
        var folder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ClaudeCode");
        var files = new List<string> { System.IO.Path.Combine(folder, "managed-settings.json"), System.IO.Path.Combine(claudeFolder, "remote-settings.json") };
        try
        {
            var dropIns = System.IO.Path.Combine(folder, "managed-settings.d");
            if (Directory.Exists(dropIns)) files.AddRange(Directory.GetFiles(dropIns, "*.json"));
        }
        catch (System.IO.IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        var sources = files.Select(TextOf).Concat(new[] { Policy(Registry.LocalMachine) }).Where(text => text != null).ToList();
        if (sources.Count == 0) sources.Add(Policy(Registry.CurrentUser));
        return sources.Where(text => text != null).ToList();
    }

    public static bool Block(IEnumerable<string> managed, string[] userAllowedUrls, string url)
    {
        var allowed = new List<string>();
        var listed = false;
        foreach (var settings in managed.Select(Parse).Where(parsed => parsed != null))
        {
            object value;
            if (settings.TryGetValue("allowManagedHooksOnly", out value) && true.Equals(value)) return true;
            if (!settings.TryGetValue("allowedHttpHookUrls", out value) || !(value is object[])) continue;
            listed = true;
            allowed.AddRange(((object[])value).OfType<string>());
        }
        if (!listed) return false;
        return !allowed.Concat(userAllowedUrls ?? new string[0]).Any(pattern => Matches(pattern, url));
    }

    public static bool Matches(string pattern, string url)
    {
        return Regex.IsMatch(url, "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$", RegexOptions.IgnoreCase);
    }

    static IDictionary<string, object> Parse(string json)
    {
        try
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json) as IDictionary<string, object>;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    static string TextOf(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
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

    static string Policy(RegistryKey root)
    {
        try
        {
            using (var key = root.OpenSubKey(PolicyKey)) return key == null ? null : key.GetValue(PolicyValue) as string;
        }
        catch (System.Security.SecurityException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (System.IO.IOException)
        {
            return null;
        }
    }
}
