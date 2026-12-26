using System;
using System.Collections.Generic;
using System.Threading;
using System.Web.Script.Serialization;
using Directory = System.IO.Directory;
using File = System.IO.File;

static class ConnectionTests
{
    const int Port = 47899;
    const string Broken = "{\"type\":\"http\",\"url\":\"http://127.0.0.1:47822/notices\"}";
    static readonly string[] Unmanaged = new string[0];

    static ConnectionState StateOf(string json, bool folderExists = true, bool blocked = false, bool listening = true, bool eventArrived = false)
    {
        return Connection.StateOf(ClaudeHooks.Inspect(json), folderExists, blocked, listening, eventArrived);
    }

    static string Connected()
    {
        return ClaudeHooks.Install("{\"model\":\"opus\"}");
    }

    [Case("connection: a file with no entry of the Sinaleiro is not connected")]
    static void NotConnected()
    {
        Check.Equal(ConnectionState.NotConnected, StateOf(""));
        Check.Equal(ConnectionState.NotConnected, StateOf("{\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"http\",\"url\":\"http://127.0.0.1:47821/hook\"}]}]}}"));
    }

    [Case("connection: entries missing or outdated need repair")]
    static void NeedsRepair()
    {
        Check.Equal(ConnectionState.NeedsRepair, StateOf("{\"hooks\":{\"Stop\":[{\"hooks\":[" + Broken + "]}]}}"));
        Check.Equal(ConnectionState.NotConnected, StateOf(ClaudeHooks.Remove(Connected())));
        var outdated = Connected().Replace("\"timeout\": 2,\n            \"headers\"", "\"timeout\": 2,\n            \"old\"");
        Check.True(ClaudeHooks.Inspect(outdated).Present, "the outdated entries are still the Sinaleiro's");
        Check.Equal(0, ClaudeHooks.Inspect(outdated).Installed);
        Check.Equal(ConnectionState.NeedsRepair, StateOf(outdated));
    }

    [Case("connection: all entries wait for the first event, and an event makes it receiving")]
    static void Connects()
    {
        Check.Equal(ConnectionState.Waiting, StateOf(Connected()));
        Check.Equal(ConnectionState.Receiving, StateOf(Connected(), eventArrived: true));
    }

    [Case("connection: a file that is not valid, hooks turned off and a missing folder each have their state")]
    static void FileProblems()
    {
        Check.Equal(ConnectionState.Unreadable, Connection.StateOf(new HooksStatus { Unreadable = true }, true, false, true, false));
        Check.Equal(ConnectionState.HooksOff, StateOf(Connected().Replace("\"model\": \"opus\"", "\"disableAllHooks\": true")));
        Check.Equal(ConnectionState.Waiting, StateOf(Connected().Replace("\"model\": \"opus\"", "\"disableAllHooks\": false")));
        Check.Equal(ConnectionState.NoClaudeCode, StateOf("", folderExists: false));
    }

    [Case("connection: a block by the organization comes before connecting, and a taken port after it")]
    static void BlockedAndPort()
    {
        Check.Equal(ConnectionState.Blocked, StateOf("", blocked: true));
        Check.Equal(ConnectionState.Blocked, StateOf(Connected(), blocked: true));
        Check.Equal(ConnectionState.NotConnected, StateOf("", listening: false));
        Check.Equal(ConnectionState.PortTaken, StateOf(Connected(), listening: false));
    }

    [Case("connection: read from the folder, it follows the file from missing to connected and back")]
    static void ReadsTheFolder()
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-connection-" + Guid.NewGuid().ToString("N"));
        var path = System.IO.Path.Combine(folder, "settings.json");
        Check.Equal(ConnectionState.NoClaudeCode, Connection.Read(path, Unmanaged, true, null).State);
        Directory.CreateDirectory(folder);
        var empty = Connection.Read(path, Unmanaged, true, null);
        Check.Equal(ConnectionState.NotConnected, empty.State);
        Check.True(!empty.FileExists && !empty.Present, "nothing there yet");
        ClaudeHooks.InstallFile(path);
        var connected = Connection.Read(path, Unmanaged, true, null);
        Check.Equal(ConnectionState.Waiting, connected.State);
        Check.Equal(12, connected.Installed);
        Check.True(connected.FileExists && connected.Present, "file and entries are there");
        Check.Equal(ConnectionState.Receiving, Connection.Read(path, Unmanaged, true, new LastEvent { At = DateTime.Now, Project = "demo" }).State);
        Check.Equal(ConnectionState.Blocked, Connection.Read(path, new[] { "{\"allowManagedHooksOnly\":true}" }, true, null).State);
        File.WriteAllText(path, "{ not json");
        Check.Equal(ConnectionState.Unreadable, Connection.Read(path, new[] { "{\"allowManagedHooksOnly\":true}" }, true, null).State);
    }

    [Case("managed settings: only managed hooks, or a list of addresses without the Sinaleiro's, block it")]
    static void ManagedBlocks()
    {
        var url = ClaudeHooks.Url;
        Check.True(!ManagedSettings.Block(Unmanaged, null, url), "no managed settings");
        Check.True(!ManagedSettings.Block(new[] { "{\"model\":\"opus\"}", "{ not json" }, null, url), "managed settings that say nothing about hooks");
        Check.True(ManagedSettings.Block(new[] { "{}", "{\"allowManagedHooksOnly\":true}" }, null, url), "only managed hooks");
        Check.True(!ManagedSettings.Block(new[] { "{\"allowManagedHooksOnly\":false}" }, null, url), "the key set to false");
        Check.True(ManagedSettings.Block(new[] { "{\"allowedHttpHookUrls\":[\"http://localhost:*\",\"https://hooks.example.com/*\"]}" }, null, url), "another host");
        Check.True(ManagedSettings.Block(new[] { "{\"allowedHttpHookUrls\":[]}" }, null, url), "an empty list admits nothing");
        Check.True(!ManagedSettings.Block(new[] { "{\"allowedHttpHookUrls\":[\"http://127.0.0.1:*\"]}" }, null, url), "any port and path on the host");
        Check.True(!ManagedSettings.Block(new[] { "{\"allowedHttpHookUrls\":[\"HTTP://127.0.0.1:47822/notices\"]}" }, null, url), "the address itself");
        Check.True(!ManagedSettings.Block(new[] { "{\"allowedHttpHookUrls\":[\"http://localhost:*\"]}" }, new[] { "http://127.0.0.1:47822/*" }, url), "the user's own list is merged in");
        Check.True(!ManagedSettings.Block(Unmanaged, new[] { "http://localhost:*" }, url), "a list of the user's alone is not the organization's");
    }

    [Case("hooks: connecting and then removing leaves the rest of the file as it was")]
    static void RemoveRestores()
    {
        var before = "{\"model\":\"opus\",\"env\":{\"A\":\"ação\"},\"permissions\":{\"allow\":[\"Bash(git status)\"]},\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"echo done\"}]}],\"PreToolUse\":[{\"matcher\":\"Bash\",\"hooks\":[{\"type\":\"command\",\"command\":\"echo bash\"}]}]}}";
        var after = ClaudeHooks.Remove(ClaudeHooks.Install(before));
        var serializer = new JavaScriptSerializer();
        Check.Equal(serializer.Serialize(serializer.DeserializeObject(before)), serializer.Serialize(serializer.DeserializeObject(after)));
    }

    [Case("self test: the event posted to the program's own port arrives as the test session")]
    static void SelfTestArrives()
    {
        HookEvent arrived = null;
        using (var delivered = new ManualResetEventSlim())
        using (var server = new HookServer(Port, (json, entrypoint) =>
        {
            arrived = HookEvent.Parse(json, entrypoint);
            delivered.Set();
        }))
        {
            server.Start();
            Check.Null(SelfTest.Post(Port));
            Check.True(delivered.Wait(5000), "delivered");
            Check.Equal(SelfTest.Session, arrived.Session);
            Check.True(!arrived.Headless, "not dropped as headless");
        }
    }

    [Case("self test: with nothing listening on the port, it says why it failed")]
    static void SelfTestFails()
    {
        Check.True(!string.IsNullOrEmpty(SelfTest.Post(Port)), "an error message");
    }

    [Case("autostart: the entry written before the startup argument still counts as on")]
    static void AutostartForms()
    {
        var exe = @"C:\Tools\Sinaleiro.exe";
        Check.Equal("\"C:\\Tools\\Sinaleiro.exe\" --startup", Autostart.Command(exe));
        Check.True(Autostart.Starts(Autostart.Command(exe), exe), "the entry written today");
        Check.True(Autostart.Starts("\"c:\\tools\\sinaleiro.exe\"", exe), "the entry of earlier versions");
        Check.True(!Autostart.Starts("\"C:\\Other\\Sinaleiro.exe\" --startup", exe), "another copy");
        Check.True(!Autostart.Starts(null, exe), "no entry");
    }
}
