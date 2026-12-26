using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;
using Directory = System.IO.Directory;
using File = System.IO.File;
using FileAccess = System.IO.FileAccess;
using FileMode = System.IO.FileMode;
using FileShare = System.IO.FileShare;
using FileStream = System.IO.FileStream;
using SeekOrigin = System.IO.SeekOrigin;

public sealed class SessionTitles
{
    const string Fallback = "Claude Code";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder path, uint size, uint flags);

    sealed class Seen
    {
        public long Length;
        public string ProjectSlug;
        public string StartingFolder;
        public string Custom;
        public string Ai;
    }

    readonly IList<string> roots;
    readonly Dictionary<string, Seen> seen = new Dictionary<string, Seen>(StringComparer.OrdinalIgnoreCase);
    readonly object guard = new object();

    public SessionTitles(IList<string> roots)
    {
        this.roots = roots;
    }

    public static IList<string> MachineRoots()
    {
        var found = new List<string> { System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "projects") };
        var configFolder = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        if (!string.IsNullOrEmpty(configFolder)) found.Add(System.IO.Path.Combine(configFolder, "projects"));
        return found;
    }

    public string Of(string transcript, string cwd, string session)
    {
        string title;
        lock (guard) title = ReadTitle(transcript, session);
        if (!string.IsNullOrEmpty(title)) return title;
        var folder = ProjectName(cwd);
        return folder.Length > 0 ? folder : Fallback;
    }

    public string FolderOf(string transcript, string cwd, string session)
    {
        lock (guard)
        {
            ReadTitle(transcript, session);
            Seen state;
            return transcript != null && seen.TryGetValue(transcript, out state) && state.StartingFolder != null ? state.StartingFolder : cwd;
        }
    }

    public static string ProjectName(string cwd)
    {
        var parts = (cwd ?? "").Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
        for (var at = 1; at + 2 < parts.Length; at++)
            if (parts[at].Equals(".claude", StringComparison.OrdinalIgnoreCase) && parts[at + 1].Equals("worktrees", StringComparison.OrdinalIgnoreCase)) return parts[at - 1];
        return FolderName(cwd);
    }

    public static string FolderName(string cwd)
    {
        if (string.IsNullOrEmpty(cwd)) return "";
        var parts = cwd.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? "" : parts[parts.Length - 1];
    }

    string ReadTitle(string transcript, string session)
    {
        if (!IsOwnTranscript(transcript, session)) return null;
        Seen state;
        if (!seen.TryGetValue(transcript, out state))
        {
            state = new Seen { ProjectSlug = FolderName(System.IO.Path.GetDirectoryName(transcript)) };
            seen[transcript] = state;
        }
        try
        {
            using (var stream = new FileStream(transcript, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (stream.Length < state.Length)
                {
                    state.Length = 0;
                    state.Custom = null;
                    state.Ai = null;
                }
                stream.Seek(state.Length, SeekOrigin.Begin);
                var bytes = new byte[stream.Length - state.Length];
                var read = 0;
                while (read < bytes.Length)
                {
                    var chunk = stream.Read(bytes, read, bytes.Length - read);
                    if (chunk == 0) break;
                    read += chunk;
                }
                var complete = Array.LastIndexOf(bytes, (byte)'\n', read - 1 < 0 ? 0 : read - 1) + 1;
                if (read == 0) complete = 0;
                foreach (var line in Encoding.UTF8.GetString(bytes, 0, complete).Split('\n'))
                    Note(state, line);
                state.Length += complete;
            }
        }
        catch (System.IO.IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        var custom = state.Custom == null ? "" : state.Custom.Trim();
        return custom.Length > 0 ? custom : (state.Ai == null ? null : state.Ai.Trim());
    }

    static void Note(Seen state, string line)
    {
        var seeksFolder = state.StartingFolder == null && line.IndexOf("\"cwd\"", StringComparison.Ordinal) >= 0;
        if (!seeksFolder && line.IndexOf("-title\"", StringComparison.Ordinal) < 0) return;
        IDictionary<string, object> row;
        try
        {
            row = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(line) as IDictionary<string, object>;
        }
        catch (ArgumentException)
        {
            return;
        }
        catch (InvalidOperationException)
        {
            return;
        }
        if (row == null) return;
        object type, value;
        if (seeksFolder && row.TryGetValue("cwd", out value) && string.Equals(Slug(value as string), state.ProjectSlug, StringComparison.OrdinalIgnoreCase)) state.StartingFolder = (string)value;
        row.TryGetValue("type", out type);
        if ("custom-title".Equals(type) && row.TryGetValue("customTitle", out value) && value is string) state.Custom = (string)value;
        else if ("ai-title".Equals(type) && row.TryGetValue("aiTitle", out value) && value is string) state.Ai = (string)value;
    }

    static string Slug(string folder)
    {
        return folder == null ? null : Regex.Replace(folder, "[^A-Za-z0-9]", "-");
    }

    bool IsOwnTranscript(string transcript, string session)
    {
        if (string.IsNullOrEmpty(transcript) || string.IsNullOrEmpty(session)) return false;
        if (transcript.StartsWith(@"\\", StringComparison.Ordinal) || transcript.StartsWith("//", StringComparison.Ordinal)) return false;
        if (!string.Equals(FolderName(transcript), session + ".jsonl", StringComparison.OrdinalIgnoreCase)) return false;
        var real = RealPath(transcript);
        if (real == null || !File.Exists(real)) return false;
        foreach (var root in roots)
        {
            var realRoot = RealPath(root);
            if (realRoot != null && Directory.Exists(realRoot) && real.StartsWith(realRoot.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    static string RealPath(string path)
    {
        using (var handle = CreateFile(path, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero))
        {
            if (handle.IsInvalid) return null;
            var buffer = new StringBuilder(1024);
            var length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, 0);
            if (length == 0 || length >= buffer.Capacity) return null;
            var text = buffer.ToString();
            if (text.StartsWith(@"\\?\UNC\", StringComparison.Ordinal)) return @"\\" + text.Substring(8);
            if (text.StartsWith(@"\\?\", StringComparison.Ordinal)) return text.Substring(4);
            return text;
        }
    }
}
