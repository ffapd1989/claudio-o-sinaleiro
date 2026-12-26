using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public enum TrayState { Listening, Permission, Question, PortTaken }

public sealed class TrayMenu : ContextMenuStrip
{
    const int CornerPreference = 33;
    const int RoundCorners = 2;
    const int BorderColor = 34;
    const int HoverRadius = 5;
    const float GlyphShare = 0.8f;
    const string CheckGlyph = "\uE73E";
    const string SessionsGlyph = "\uE8FD";
    const string HistoryGlyph = "\uE81C";
    const string SettingsGlyph = "\uE713";
    const string TestGlyph = "\uE768";
    const string QuitGlyph = "\uE7E8";
    static readonly string GlyphFont = new InstalledFontCollection().Families.Any(family => family.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    static readonly Color PortTakenOnDark = Color.FromArgb(0xEF, 0x44, 0x44);
    static readonly Color PortTakenOnLight = Color.FromArgb(0xB9, 0x1C, 0x1C);

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);

    sealed class Shades : ProfessionalColorTable
    {
        public Color Back;
        public Color Edge;
        public Color Ink;
        public Color Faint;
        public Color Mark;
        public Color Header;

        public override Color ToolStripDropDownBackground { get { return Back; } }
        public override Color ImageMarginGradientBegin { get { return Back; } }
        public override Color ImageMarginGradientMiddle { get { return Back; } }
        public override Color ImageMarginGradientEnd { get { return Back; } }
        public override Color MenuBorder { get { return Edge; } }
        public override Color MenuItemBorder { get { return Edge; } }
        public override Color MenuItemSelected { get { return Edge; } }
        public override Color SeparatorDark { get { return Edge; } }
        public override Color SeparatorLight { get { return Back; } }
        public override Color CheckBackground { get { return Back; } }
        public override Color CheckSelectedBackground { get { return Edge; } }
        public override Color CheckPressedBackground { get { return Edge; } }
    }

    sealed class Painter : ToolStripProfessionalRenderer
    {
        readonly Shades shades;
        readonly ToolStripItem header;

        public Painter(Shades shades, ToolStripItem header) : base(shades)
        {
            this.shades = shades;
            this.header = header;
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs args)
        {
            args.TextColor = args.Item == header ? shades.Header : args.Item.Enabled ? shades.Ink : shades.Faint;
            base.OnRenderItemText(args);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs args)
        {
            if (!args.Item.Selected || !args.Item.Enabled) return;
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var area = new Rectangle(4, 1, args.Item.Width - 8, args.Item.Height - 2);
            var corner = HoverRadius * 2;
            using (var outline = new GraphicsPath())
            using (var brush = new SolidBrush(shades.Edge))
            {
                outline.AddArc(area.X, area.Y, corner, corner, 180, 90);
                outline.AddArc(area.Right - corner, area.Y, corner, corner, 270, 90);
                outline.AddArc(area.Right - corner, area.Bottom - corner, corner, corner, 0, 90);
                outline.AddArc(area.X, area.Bottom - corner, corner, corner, 90, 90);
                outline.CloseFigure();
                args.Graphics.FillPath(brush, outline);
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs args)
        {
            var middle = args.Item.Height / 2;
            using (var pen = new Pen(shades.Edge)) args.Graphics.DrawLine(pen, 10, middle, args.Item.Width - 10, middle);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs args)
        {
            using (var pen = new Pen(shades.Edge)) args.Graphics.DrawRectangle(pen, 0, 0, args.ToolStrip.Width - 1, args.ToolStrip.Height - 1);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs args)
        {
            using (var check = Glyph(CheckGlyph, args.ImageRectangle.Height, shades.Mark)) args.Graphics.DrawImage(check, args.ImageRectangle);
        }
    }

    readonly Shades shades = new Shades();
    readonly ToolStripMenuItem header;
    readonly ToolStripMenuItem sessions;
    readonly ToolStripMenuItem history;
    readonly ToolStripMenuItem pinned;
    readonly ToolStripMenuItem settings;
    readonly ToolStripMenuItem test;
    readonly ToolStripMenuItem quit;
    bool? light;

    public TrayMenu(Action openDefault, Action openSessions, Action openHistory, Action togglePinned, Action openSettings, Action runTest, Action quitProgram)
    {
        header = Entry(openDefault);
        Items.Add(new ToolStripSeparator());
        sessions = Entry(openSessions);
        history = Entry(openHistory);
        pinned = Entry(togglePinned);
        Items.Add(new ToolStripSeparator());
        settings = Entry(openSettings);
        test = Entry(runTest);
        Items.Add(new ToolStripSeparator());
        quit = Entry(quitProgram);
        foreach (ToolStripItem item in Items) item.Padding = new Padding(item.Padding.Left, 3, item.Padding.Right, 3);
        Renderer = new Painter(shades, header);
        Font = new Font("Segoe UI", 9.75f);
        header.Font = new Font(Font, FontStyle.Bold);
        ShowImageMargin = true;
        DropShadowEnabled = false;
        using (var screen = Graphics.FromHwnd(IntPtr.Zero))
        {
            var side = (int)Math.Round(16 * screen.DpiX / 96.0);
            ImageScalingSize = new Size(side, side);
        }
        HandleCreated += (sender, args) => RoundTheWindow();
    }

    public void Fill(Texts texts, TrayState state, string status, bool pinnedOn, bool lightTheme)
    {
        if (light != lightTheme)
        {
            light = lightTheme;
            var colors = new PanelColors(lightTheme);
            shades.Back = Of(colors.Back);
            shades.Edge = Of(colors.Edge);
            shades.Ink = Of(colors.Ink);
            shades.Faint = Of(colors.Quiet);
            shades.Mark = Of(colors.Accent);
            Draw(sessions, SessionsGlyph);
            Draw(history, HistoryGlyph);
            Draw(settings, SettingsGlyph);
            Draw(test, TestGlyph);
            Draw(quit, QuitGlyph);
            if (IsHandleCreated) RoundTheWindow();
        }
        shades.Header = HeaderColor(state, lightTheme);
        header.Text = status;
        sessions.Text = texts.SessionsTitle;
        history.Text = texts.MenuHistory;
        pinned.Text = texts.PinnedPanel;
        pinned.Checked = pinnedOn;
        settings.Text = texts.MenuSettings;
        test.Text = texts.MenuTest;
        quit.Text = texts.MenuQuit;
    }

    public static Color HeaderColor(TrayState state, bool light)
    {
        if (state == TrayState.PortTaken) return light ? PortTakenOnLight : PortTakenOnDark;
        var kind = state == TrayState.Permission ? NoticeKind.Permission : state == TrayState.Question ? NoticeKind.Question : NoticeKind.Done;
        var word = Palette.Of(kind, new Look(), light).Word;
        return Color.FromArgb(word.R, word.G, word.B);
    }

    public Bitmap Picture()
    {
        CreateControl();
        Size = GetPreferredSize(Size.Empty);
        PerformLayout();
        var picture = new Bitmap(Width, Height);
        DrawToBitmap(picture, new Rectangle(Point.Empty, Size));
        return picture;
    }

    ToolStripMenuItem Entry(Action clicked)
    {
        var item = new ToolStripMenuItem();
        item.Click += (sender, args) => clicked();
        Items.Add(item);
        return item;
    }

    void Draw(ToolStripMenuItem item, string glyph)
    {
        var previous = item.Image;
        item.Image = Glyph(glyph, ImageScalingSize.Height, shades.Faint);
        if (previous != null) previous.Dispose();
    }

    void RoundTheWindow()
    {
        var round = RoundCorners;
        DwmSetWindowAttribute(Handle, CornerPreference, ref round, sizeof(int));
        var edge = ColorTranslator.ToWin32(shades.Edge);
        DwmSetWindowAttribute(Handle, BorderColor, ref edge, sizeof(int));
    }

    static Color Of(System.Windows.Media.Brush brush)
    {
        var color = ((System.Windows.Media.SolidColorBrush)brush).Color;
        return Color.FromArgb(color.R, color.G, color.B);
    }

    static Bitmap Glyph(string glyph, int side, Color color)
    {
        var bitmap = new Bitmap(side, side);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var font = new Font(GlyphFont, side * GlyphShare, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        using (var centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.DrawString(glyph, font, brush, new RectangleF(0, 0, side, side), centered);
        }
        return bitmap;
    }
}
