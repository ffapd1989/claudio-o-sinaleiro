using System;

static class SessionLinkTests
{
    static OpenWindow W(int handle, string title)
    {
        return new OpenWindow { Handle = (IntPtr)handle, Title = title };
    }

    [Case("the session's folder wins over the folder above")]
    static void Deepest()
    {
        var windows = new[] { W(1, "⚙️ WORK  —  a.ps1 - work"), W(2, "🚦 DEMO — Welcome - demo-app") };
        Check.Equal((IntPtr)2, SessionLink.FindProjectWindow(windows, @"C:\work\demo-app\src"));
    }

    [Case("with no window for the folder, the closest one above counts")]
    static void Above()
    {
        var windows = new[] { W(1, "⚙️ WORK  —  a.ps1 - work") };
        Check.Equal((IntPtr)1, SessionLink.FindProjectWindow(windows, @"C:\work\demo-app\src"));
    }

    [Case("a name contained in another does not count: 'app' does not find 'demo-app'")]
    static void WholeSegment()
    {
        var windows = new[] { W(2, "🚦 DEMO — Welcome - demo-app") };
        Check.Equal(IntPtr.Zero, SessionLink.FindProjectWindow(windows, @"C:\other\app"));
    }

    [Case("case does not matter")]
    static void IgnoresCase()
    {
        var windows = new[] { W(3, "index.ts - Demo-App - Visual Studio Code") };
        Check.Equal((IntPtr)3, SessionLink.FindProjectWindow(windows, @"C:\work\demo-app"));
    }

    [Case("two windows with folders of the same name count as none")]
    static void Ambiguous()
    {
        var windows = new[] { W(1, "a.ts - demo - Visual Studio Code"), W(2, "b.ts - demo - Visual Studio Code") };
        Check.Equal(IntPtr.Zero, SessionLink.FindProjectWindow(windows, @"C:\work\demo"));
    }

    [Case("a folder name with ' - ' inside it is found whole")]
    static void NameWithSeparator()
    {
        var windows = new[] { W(1, "a.ts - Kit - Site"), W(2, "🚦 KIT — Welcome - Kit - Tools - ●") };
        Check.Equal((IntPtr)2, SessionLink.FindProjectWindow(windows, @"C:\work\Kit - Tools"));
    }

    [Case("no window at all gives IntPtr.Zero")]
    static void NoWindow()
    {
        Check.Equal(IntPtr.Zero, SessionLink.FindProjectWindow(new OpenWindow[0], @"C:\work\demo"));
        Check.Equal(IntPtr.Zero, SessionLink.FindProjectWindow(new[] { W(1, "x - demo") }, null));
    }
}
