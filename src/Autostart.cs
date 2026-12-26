using System;
using Microsoft.Win32;

public static class Autostart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "Claudio-O-Sinaleiro";

    public static bool IsOn(string exe)
    {
        using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
            return key != null && Starts(key.GetValue(ValueName) as string, exe);
    }

    public static void Set(string exe, bool on)
    {
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) key.SetValue(ValueName, Command(exe));
                else key.DeleteValue(ValueName, false);
            }
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (System.Security.SecurityException)
        {
        }
        catch (System.IO.IOException)
        {
        }
    }

    public static bool Starts(string command, string exe)
    {
        var quoted = "\"" + exe + "\"";
        return string.Equals(command, quoted, StringComparison.OrdinalIgnoreCase) || string.Equals(command, Command(exe), StringComparison.OrdinalIgnoreCase);
    }

    public static string Command(string exe)
    {
        return "\"" + exe + "\" --startup";
    }
}
