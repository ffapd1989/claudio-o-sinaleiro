using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

public static class Uninstall
{
    static readonly string[] Tasks = { "Claudio-O-Sinaleiro (update)", "Claudio-O-Sinaleiro" };

    public static bool IsInstalledCopy(string exe, string appFolder)
    {
        return exe.StartsWith(System.IO.Path.Combine(appFolder, "versions") + "\\", StringComparison.OrdinalIgnoreCase);
    }

    public static IList<string> Leftovers(string exe, string appFolder, string settingsFolder, bool installationPresent)
    {
        var folders = new List<string> { settingsFolder };
        var installed = IsInstalledCopy(exe, appFolder);
        if (installed || !installationPresent) folders.Add(appFolder);
        var commands = folders.Select(folder => "rmdir /s /q \"" + folder + "\" 2>nul").ToList();
        if (!installed) commands.AddRange(new[] { exe, exe + ".old" }.Select(file => "del /f /q \"" + file + "\" 2>nul"));
        return commands;
    }

    public static void Run(string exe, string appFolder, string settingsFolder)
    {
        Autostart.Set(exe, false);
        if (IsInstalledCopy(exe, appFolder))
            foreach (var task in Tasks) Hidden("schtasks.exe", "/Delete /TN \"" + task + "\" /F").WaitForExit(10000);
        var commands = Leftovers(exe, appFolder, settingsFolder, Versions.Current(appFolder) != null);
        Hidden("cmd.exe", "/c ping -n 4 127.0.0.1 >nul & " + string.Join(" & ", commands));
    }

    static Process Hidden(string program, string arguments)
    {
        return Process.Start(new ProcessStartInfo(program, arguments) { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
    }
}
