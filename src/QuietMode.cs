using System.Runtime.InteropServices;

public static class QuietMode
{
    const int Busy = 2;
    const int FullScreenGame = 3;
    const int Presentation = 4;

    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);

    public static bool IsOn()
    {
        int state;
        return SHQueryUserNotificationState(out state) == 0 && IsQuiet(state);
    }

    public static bool IsQuiet(int state)
    {
        return state == Busy || state == FullScreenGame || state == Presentation;
    }
}
