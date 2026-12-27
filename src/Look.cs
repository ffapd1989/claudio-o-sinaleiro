using System.Windows.Media;
using Microsoft.Win32;

public enum Theme { Automatic, Dark, Light }

public enum Highlight { Border, Fill, Frame, Tint }

public enum IconSize { Large, Medium, Small }

public sealed class Look
{
    public const int MostLines = 10;
    public const int NormalText = 100;
    public const int LargestText = 200;
    public const int TextStep = 10;
    public const int NarrowestWidth = 384;
    public const int WidestWidth = 800;
    public const int WidthStep = 16;
    public const int AutomaticHeight = 80;
    public const int TallestMinimum = 300;
    public const int HeightStep = 10;

    public static readonly string[] Fonts = { "Segoe UI", "Arial", "Bahnschrift", "Calibri", "Cambria", "Consolas", "Georgia", "Tahoma", "Trebuchet MS", "Verdana" };

    public Theme Theme = Theme.Dark;
    public Highlight Highlight = Highlight.Border;
    public bool Glow = true;
    public IconSize Icon = IconSize.Large;
    public string Font = Fonts[0];
    public int TextPercent = NormalText;
    public int Lines = 3;
    public int Width = NarrowestWidth;
    public int MinimumHeight = AutomaticHeight;

    public FontFamily TextFont { get { return new FontFamily(Font == Fonts[0] ? "Segoe UI Variable Text, Segoe UI" : Font); } }

    public Look Sized(int textPercent)
    {
        var copy = (Look)MemberwiseClone();
        copy.TextPercent = textPercent;
        return copy;
    }

    public double Scaled(double size)
    {
        return size * TextPercent / NormalText;
    }

    public double IconPixels { get { return Icon == IconSize.Large ? 40 : Icon == IconSize.Medium ? 28 : 18; } }

    public double IconColumn { get { return Icon == IconSize.Large ? 70 : Icon == IconSize.Medium ? 52 : 38; } }

    public bool IsLight()
    {
        return IsLight(Theme == Theme.Automatic && WindowsIsLight());
    }

    public bool IsLight(bool windowsIsLight)
    {
        return Theme == Theme.Light || (Theme == Theme.Automatic && windowsIsLight);
    }

    public static bool WindowsIsLight()
    {
        return !0.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1));
    }
}

public sealed class Palette
{
    static readonly Color DarkSurface = Color.FromRgb(0x0F, 0x12, 0x16);
    static readonly Color LightSurface = Color.FromRgb(0xFC, 0xFC, 0xFD);

    public Color Surface;
    public Color Border;
    public Color Word;
    public Color Title;
    public Color Detail;
    public Color Code;
    public Color Quiet;
    public Color IconFill;
    public Color IconInk;

    public static Color SurfaceOf(bool light)
    {
        return light ? LightSurface : DarkSurface;
    }

    public static Color QuietOf(bool light)
    {
        return light ? Color.FromRgb(0x5B, 0x64, 0x72) : Color.FromRgb(0x6B, 0x72, 0x80);
    }

    public static Palette Of(NoticeKind kind, Look look, bool light)
    {
        var accent = Accent(kind);
        var ink = Ink(kind);
        if (look.Highlight == Highlight.Fill)
            return new Palette { Surface = accent, Border = accent, Word = ink, Title = ink, Detail = Faded(ink, 0xE0), Code = ink, Quiet = Faded(ink, 0xB8), IconFill = ink, IconInk = accent };
        var surface = SurfaceOf(light);
        if (look.Highlight == Highlight.Tint) surface = Mixed(surface, accent, 0.2);
        return new Palette
        {
            Surface = surface,
            Border = look.Highlight == Highlight.Frame ? accent : Faded(accent, 0x99),
            Word = light ? AccentOnLight(kind) : accent,
            Title = light ? Color.FromRgb(0x11, 0x18, 0x27) : Color.FromRgb(0xE5, 0xE7, 0xEB),
            Detail = light ? Color.FromRgb(0x3F, 0x48, 0x56) : Color.FromRgb(0xA1, 0xA8, 0xB3),
            Code = light ? Color.FromRgb(0x24, 0x2F, 0x40) : Color.FromRgb(0xCB, 0xD5, 0xE1),
            Quiet = look.Highlight == Highlight.Tint && !light ? Color.FromRgb(0xA1, 0xA8, 0xB3) : QuietOf(light),
            IconFill = accent,
            IconInk = ink,
        };
    }

    public static Color Accent(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Subagent: return Color.FromRgb(0xA7, 0x8B, 0xFA);
            case NoticeKind.Permission: return Color.FromRgb(0xFA, 0xCC, 0x15);
            case NoticeKind.Question: return Color.FromRgb(0xF9, 0x73, 0x16);
            default: return Color.FromRgb(0x22, 0xC5, 0x5E);
        }
    }

    static Color AccentOnLight(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Subagent: return Color.FromRgb(0x6D, 0x28, 0xD9);
            case NoticeKind.Permission: return Color.FromRgb(0x85, 0x4D, 0x0E);
            case NoticeKind.Question: return Color.FromRgb(0xC2, 0x41, 0x0C);
            default: return Color.FromRgb(0x15, 0x80, 0x3D);
        }
    }

    public static Color Ink(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Subagent: return Color.FromRgb(0x16, 0x0B, 0x2E);
            case NoticeKind.Permission: return Color.FromRgb(0x1F, 0x19, 0x00);
            case NoticeKind.Question: return Color.FromRgb(0x22, 0x0D, 0x02);
            default: return Color.FromRgb(0x06, 0x18, 0x0C);
        }
    }

    static Color Faded(Color color, byte alpha)
    {
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }

    static Color Mixed(Color below, Color above, double share)
    {
        return Color.FromRgb((byte)(below.R + (above.R - below.R) * share), (byte)(below.G + (above.G - below.G) * share), (byte)(below.B + (above.B - below.B) * share));
    }
}
