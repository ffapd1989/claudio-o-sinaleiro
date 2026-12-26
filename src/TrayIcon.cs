using System;
using System.Drawing;
using System.Windows.Forms;
using Stream = System.IO.Stream;

public sealed class TrayIcon : IDisposable
{
    readonly HookServer server;
    readonly Func<Texts> texts;
    readonly NotifyIcon icon;
    readonly ToolStripItem sessionsItem;
    readonly ToolStripItem historyItem;
    readonly ToolStripItem settingsItem;
    readonly ToolStripItem testItem;
    readonly ToolStripItem quitItem;
    Action balloonClicked;

    public TrayIcon(HookServer server, Func<Texts> texts, Action openSessions, Action openHistory, Action openSettings, Action test, Action quit)
    {
        this.server = server;
        this.texts = texts;
        var menu = new ContextMenuStrip();
        sessionsItem = menu.Items.Add("", null, (sender, args) => openSessions());
        historyItem = menu.Items.Add("", null, (sender, args) => openHistory());
        settingsItem = menu.Items.Add("", null, (sender, args) => openSettings());
        testItem = menu.Items.Add("", null, (sender, args) => test());
        menu.Items.Add(new ToolStripSeparator());
        quitItem = menu.Items.Add("", null, (sender, args) => quit());
        using (var stream = OpenIcon())
            icon = new NotifyIcon { Icon = new Icon(stream, SystemInformation.SmallIconSize), ContextMenuStrip = menu, Visible = true };
        icon.MouseClick += (sender, args) => { if (args.Button == MouseButtons.Left) openSessions(); };
        icon.BalloonTipClicked += (sender, args) => { if (balloonClicked != null) balloonClicked(); };
        server.StateChanged += () => System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(Refresh));
        Refresh();
    }

    public static Stream OpenIcon()
    {
        return typeof(TrayIcon).Assembly.GetManifestResourceStream("Sinaleiro.ico");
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
        settingsItem.Text = current.MenuSettings;
        testItem.Text = current.MenuTest;
        quitItem.Text = current.MenuQuit;
        icon.Text = server.Listening ? current.TooltipListening : current.TooltipPortTaken;
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Icon.Dispose();
        icon.Dispose();
    }
}
