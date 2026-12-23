using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

public sealed class OpenWindow
{
    public IntPtr Handle;
    public string Title;
}

public static class SessionLink
{
    delegate bool WindowVisitor(IntPtr handle, IntPtr state);

    [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor, IntPtr state);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr handle, StringBuilder text, int size);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr handle);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr handle, int command);
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);

    const int Restore = 9;
    const byte AltKey = 0x12;
    const uint KeyUp = 2;
    const string TitleSeparator = "\\s[-—]\\s";

    public static IntPtr FindProjectWindow(IList<OpenWindow> windows, string cwd)
    {
        var folder = (cwd ?? "").TrimEnd('\\', '/');
        while (folder.Length > 0)
        {
            var name = SessionTitles.FolderName(folder);
            var matches = windows.Where(window => HasSegment(window.Title, name)).ToList();
            if (matches.Count == 1) return matches[0].Handle;
            if (matches.Count > 1) return IntPtr.Zero;
            var cut = folder.LastIndexOfAny(new[] { '\\', '/' });
            folder = cut > 0 ? folder.Substring(0, cut) : "";
        }
        return IntPtr.Zero;
    }

    public static IList<OpenWindow> VsCodeWindows()
    {
        var found = new List<OpenWindow>();
        var codeProcesses = new HashSet<uint>(Process.GetProcessesByName("Code").Select(process => (uint)process.Id));
        EnumWindows((handle, state) =>
        {
            uint processId;
            GetWindowThreadProcessId(handle, out processId);
            if (!codeProcesses.Contains(processId) || !IsWindowVisible(handle)) return true;
            var title = new StringBuilder(512);
            GetWindowText(handle, title, title.Capacity);
            if (title.Length > 0) found.Add(new OpenWindow { Handle = handle, Title = title.ToString() });
            return true;
        }, IntPtr.Zero);
        return found;
    }

    public static void Open(Notice notice)
    {
        if (notice == null || !notice.FromVsCode) return;
        var window = FindProjectWindow(VsCodeWindows(), notice.Cwd);
        if (window == IntPtr.Zero) return;
        if (IsIconic(window)) ShowWindow(window, Restore);
        if (!SetForegroundWindow(window))
        {
            keybd_event(AltKey, 0, 0, UIntPtr.Zero);
            SetForegroundWindow(window);
            keybd_event(AltKey, 0, KeyUp, UIntPtr.Zero);
        }
        Process.Start("vscode://anthropic.claude-code/open?session=" + Uri.EscapeDataString(notice.Session));
    }

    static bool HasSegment(string title, string name)
    {
        if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(name)) return false;
        return Regex.IsMatch(title, "(^|" + TitleSeparator + ")\\s*" + Regex.Escape(name) + "\\s*($|" + TitleSeparator + ")", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
