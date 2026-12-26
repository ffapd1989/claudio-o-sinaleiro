using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Stream = System.IO.Stream;

public sealed class TrayIcon : IDisposable
{
    static readonly float[] LampCenters = { 0.18f, 0.49f, 0.80f };

    readonly HookServer server;
    readonly Func<Texts> texts;
    readonly NotifyIcon icon;
    readonly ToolStripItem sessionsItem;
    readonly ToolStripItem historyItem;
    readonly ToolStripMenuItem pinnedItem;
    readonly Func<bool> pinnedOn;
    readonly ToolStripItem settingsItem;
    readonly ToolStripItem testItem;
    readonly ToolStripItem quitItem;
    readonly Icon plain;
    Action balloonClicked;
    Icon lit;
    string lamps = "";
    int waiting;

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);

    public TrayIcon(HookServer server, Func<Texts> texts, Action leftClick, Action openSessions, Action openHistory, Func<bool> pinnedOn, Action togglePinned, Action openSettings, Action test, Action quit)
    {
        this.server = server;
        this.texts = texts;
        this.pinnedOn = pinnedOn;
        var menu = new ContextMenuStrip();
        sessionsItem = menu.Items.Add("", null, (sender, args) => openSessions());
        historyItem = menu.Items.Add("", null, (sender, args) => openHistory());
        pinnedItem = (ToolStripMenuItem)menu.Items.Add("", null, (sender, args) => togglePinned());
        settingsItem = menu.Items.Add("", null, (sender, args) => openSettings());
        testItem = menu.Items.Add("", null, (sender, args) => test());
        menu.Items.Add(new ToolStripSeparator());
        quitItem = menu.Items.Add("", null, (sender, args) => quit());
        using (var stream = OpenIcon()) plain = new Icon(stream, SystemInformation.SmallIconSize);
        icon = new NotifyIcon { Icon = plain, ContextMenuStrip = menu, Visible = true };
        icon.MouseClick += (sender, args) => { if (args.Button == MouseButtons.Left) leftClick(); };
        icon.BalloonTipClicked += (sender, args) => { if (balloonClicked != null) balloonClicked(); };
        server.StateChanged += () => System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(Refresh));
        Refresh();
    }

    public static Stream OpenIcon()
    {
        return typeof(TrayIcon).Assembly.GetManifestResourceStream("Sinaleiro.ico");
    }

    public static Bitmap WithLamps(Icon whole, bool permission, bool question)
    {
        var bitmap = whole.ToBitmap();
        var size = bitmap.Width;
        var radius = size * 0.165f;
        using (var graphics = Graphics.FromImage(bitmap))
        using (var off = new SolidBrush(Color.FromArgb(0x3B, 0x41, 0x4B)))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var lampOn = new[] { permission, question, false };
            for (var lamp = 0; lamp < LampCenters.Length; lamp++)
                if (!lampOn[lamp]) graphics.FillEllipse(off, size * 0.5f - radius, size * LampCenters[lamp] - radius, radius * 2, radius * 2);
        }
        return bitmap;
    }

    public void ShowWaiting(int count, bool permission, bool question)
    {
        waiting = count;
        var wanted = count == 0 ? "" : permission + "|" + question;
        if (wanted != lamps)
        {
            lamps = wanted;
            var previous = lit;
            lit = null;
            if (count > 0)
                using (var bitmap = WithLamps(plain, permission, question)) lit = Icon.FromHandle(bitmap.GetHicon());
            icon.Icon = lit ?? plain;
            if (previous != null)
            {
                DestroyIcon(previous.Handle);
                previous.Dispose();
            }
        }
        Refresh();
    }

    public void Announce(string text, Action clicked)
    {
        balloonClicked = clicked;
        icon.ShowBalloonTip(10000, Texts.Name, text, ToolTipIcon.Info);
    }

    public void Refresh()
    {
        var current = texts();
        sessionsItem.Text = current.SessionsTitle;
        historyItem.Text = current.MenuHistory;
        pinnedItem.Text = current.PinnedPanel;
        pinnedItem.Checked = pinnedOn();
        settingsItem.Text = current.MenuSettings;
        testItem.Text = current.MenuTest;
        quitItem.Text = current.MenuQuit;
        icon.Text = !server.Listening ? current.TooltipPortTaken : waiting > 0 ? string.Format(current.TooltipWaiting, waiting) : current.TooltipListening;
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        plain.Dispose();
        if (lit == null) return;
        DestroyIcon(lit.Handle);
        lit.Dispose();
    }
}
