using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Directory = System.IO.Directory;
using FileMode = System.IO.FileMode;
using FileStream = System.IO.FileStream;

public static class Screenshots
{
    public static readonly string[] Files = { "cards.png", "history.png", "notices.png", "appearance.png", "connection.png", "general.png", "about.png" };
    public static readonly string[] AboutFiles = { "about-check-failed.png", "about-update.png", "about-installed.png" };
    public const string WelcomeFile = "welcome-window.png";
    public const string EntriesFile = "connection-entries.png";
    public const string MenuFile = "menu.png";
    public const string SubagentCardFile = "cards-subagent.png";
    public const string IconFile = "icon-waiting.png";
    const int IconPictureSize = 48;
    public const string FilteredHistoryFile = "history-filtered.png";
    public const string EmptySessionsFile = "sessions-empty.png";
    public const string LargeSessionsFile = "sessions-large.png";
    public const string PinnedSessionsFile = "pinned-sessions.png";
    public const string PinnedHistoryFile = "pinned-history.png";
    public const string LargePinnedFile = "pinned-large.png";
    public const string PinnedLookFile = "appearance-pinned.png";
    const int LargeText = 150;
    const string LongCommand = "git log --oneline --since=\"2 weeks ago\" -- src tests | head -40 && npm test -- --watch=false --reporter=dot";
    const string LongExplanation = "List the commits that touched the checkout in the last two weeks, then run the unit tests once";

    const double Scale = 1.5;
    const double Margin = 28;
    const double CardSpacing = 10;
    const double SampleSecondsOnScreen = 6;
    const string PlaceholderProfile = @"C:\Users\you\.claude";
    const string PlaceholderExe = @"C:\Tools\Sinaleiro.exe";
    const string RunningRelease = "v1.3.0";
    const string NewerRelease = "v1.4.0";
    const string SampleFailure = "The remote server returned an error: (403) Forbidden.";
    static readonly Color DarkDesktop = Color.FromRgb(0x23, 0x27, 0x2F);
    static readonly Color LightDesktop = Color.FromRgb(0xDD, 0xE1, 0xE8);

    public static void Save(string folder, Locale locale, Theme theme)
    {
        Directory.CreateDirectory(folder);
        Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", PlaceholderProfile);
        var texts = Texts.For(locale);
        var settings = UserSettings.Defaults();
        settings.Language = locale;
        settings.Look.Theme = theme;
        var look = settings.Look;
        var light = look.IsLight();
        var desktop = new SolidColorBrush(light ? LightDesktop : DarkDesktop);
        var notices = SampleNotices(texts);

        Draw(Framed(Stack(notices, settings, texts), desktop, Margin), System.IO.Path.Combine(folder, Files[0]));
        Draw(Framed(Stack(new[] { notices[2], SampleSubagent(texts, "api", "Explore"), SampleSubagent(texts, "api", "Review the parser"), SampleSubagent(texts, "site", "Explore") }, settings, texts), desktop, Margin), System.IO.Path.Combine(folder, SubagentCardFile));

        var newestFirst = notices.AsEnumerable().Reverse().ToList();
        var history = new NoticeHistory();
        foreach (var notice in notices.Take(2).Concat(new[] { SampleSubagent(texts, "api", "Explore") }).Concat(notices.Skip(2))) history.Add(notice);
        IList<SessionRow> sessions = SampleSessions();
        sessions[0].Asked = notices[0];
        sessions[1].Asked = notices[1];
        using (var stream = TrayIcon.OpenIcon())
        using (var whole = new System.Drawing.Icon(stream, IconPictureSize, IconPictureSize))
        using (var strip = new System.Drawing.Bitmap(IconPictureSize * 4, IconPictureSize))
        using (var graphics = System.Drawing.Graphics.FromImage(strip))
        {
            graphics.Clear(System.Drawing.Color.FromArgb(light ? 0xF3 : 0x20, light ? 0xF3 : 0x20, light ? 0xF3 : 0x20));
            graphics.DrawIcon(whole, 0, 0);
            var states = new[] { Tuple.Create(true, false), Tuple.Create(false, true), Tuple.Create(true, true) };
            for (var state = 0; state < states.Length; state++)
                using (var lamps = TrayIcon.WithLamps(whole, states[state].Item1, states[state].Item2)) graphics.DrawImage(lamps, IconPictureSize * (state + 1), 0);
            strip.Save(System.IO.Path.Combine(folder, IconFile), System.Drawing.Imaging.ImageFormat.Png);
        }
        using (var menu = new TrayMenu(() => { }, () => { }, () => { }, () => { }, () => { }, () => { }, () => { }))
        {
            menu.Fill(texts, TrayState.Question, string.Format(texts.TooltipWaiting, 2), true, light);
            using (var picture = menu.Picture()) picture.Save(System.IO.Path.Combine(folder, MenuFile), System.Drawing.Imaging.ImageFormat.Png);
        }
        Func<PanelLayout, bool, PanelWindow> panel = (layout, onHistory) => new PanelWindow(now => sessions, now => TimeSpan.FromMinutes(47), history, texts, look, layout, onHistory, () => 0, notice => { }, row => { }, new WindowPlace(), null, () => { }, () => { });
        foreach (PanelLayout layout in Enum.GetValues(typeof(PanelLayout))) DrawPanel(panel(layout, false), desktop, System.IO.Path.Combine(folder, SessionsFile(layout)));
        DrawPanel(panel(PanelLayout.ByProject, true), desktop, System.IO.Path.Combine(folder, Files[1]));
        var filtered = panel(PanelLayout.ByProject, true);
        Descendants((DependencyObject)filtered.Content).OfType<TextBox>().First().Text = "pagination";
        DrawPanel(filtered, desktop, System.IO.Path.Combine(folder, FilteredHistoryFile));
        DrawPanel(new PanelWindow(now => sessions, now => TimeSpan.FromMinutes(47), history, texts, new Look { Theme = theme, TextPercent = LargeText }, PanelLayout.ByProject, false, () => 0, notice => { }, row => { }, new WindowPlace(), null, () => { }, () => { }), desktop, System.IO.Path.Combine(folder, LargeSessionsFile));
        var pinnedSessions = SampleSessions();
        pinnedSessions[0].Asked = new NoticeState(() => texts).Apply(Sample("PermissionRequest", "demo", "Bash", new Dictionary<string, object> { { "command", LongCommand }, { "description", LongExplanation } }, null, null).Item1, DateTime.Now, pinnedSessions[0].Title, key => false);
        pinnedSessions[1].Asked = notices[1];
        pinnedSessions[5].Answered = notices[2];
        var pinnedPictures = new[] { Tuple.Create(PinnedSessionsFile, false, new PinnedPanel()), Tuple.Create(PinnedHistoryFile, true, new PinnedPanel()), Tuple.Create(LargePinnedFile, false, new PinnedPanel { OwnText = true, TextPercent = LargeText }) };
        foreach (var picture in pinnedPictures)
        {
            var pinned = new PanelWindow(now => pinnedSessions, now => TimeSpan.FromMinutes(47), history, texts, look, PanelLayout.ByProject, picture.Item2, () => 0, notice => { }, row => { }, picture.Item3, picture.Item3, () => { }, () => { });
            DrawWindow(pinned, System.IO.Path.Combine(folder, picture.Item1));
            pinned.Close();
        }
        sessions = new SessionRow[0];
        DrawPanel(panel(PanelLayout.ByProject, false), desktop, System.IO.Path.Combine(folder, EmptySessionsFile));

        var shown = new Connection { State = ConnectionState.Receiving, Installed = ClaudeHooks.Events.Length, Present = true, FileExists = true, Last = new LastEvent { At = DateTime.Now, Project = "demo" } };
        var settingsPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-screenshot-settings.json");
        var latest = RunningRelease;
        var updater = new Updater(PlaceholderExe, RunningRelease, action => action(), () =>
        {
            if (latest == null) throw new WebException(SampleFailure);
            return "{\"tag_name\":\"" + latest + "\",\"assets\":[{\"name\":\"Sinaleiro.exe\",\"browser_download_url\":\"https://example.invalid/Sinaleiro.exe\"}]}";
        });
        Ask(updater);
        var window = new SettingsWindow(settings, settingsPath, () => texts, () => { }, preview => { }, () => shown, answer => { }, PlaceholderExe, updater, null, () => { });
        SettingsTheme.Paint(window, light, false);
        for (var section = 0; section < SettingsWindow.SectionCount; section++)
        {
            window.ShowSection(section);
            DrawWindow(window, System.IO.Path.Combine(folder, Files[2 + section]));
        }
        settings.Pinned.OwnText = true;
        settings.Pinned.TextPercent = LargeText;
        window.ShowSection(SettingsWindow.LookSection);
        DrawWindow(window, System.IO.Path.Combine(folder, PinnedLookFile));
        foreach (ConnectionState state in Enum.GetValues(typeof(ConnectionState)))
        {
            shown = Sample(state);
            window.ShowSection(SettingsWindow.ConnectionSection);
            DrawWindow(window, System.IO.Path.Combine(folder, StateFile(state)));
        }
        shown = Sample(ConnectionState.NotConnected);
        window.ShowSection(SettingsWindow.ConnectionSection);
        var entries = Descendants((DependencyObject)window.Content).OfType<Hyperlink>().First();
        entries.RaiseEvent(new RoutedEventArgs(Hyperlink.ClickEvent));
        DrawWindow(window, System.IO.Path.Combine(folder, EntriesFile));
        foreach (var answer in new[] { null, NewerRelease })
        {
            latest = answer;
            Ask(updater);
            window.ShowSection(SettingsWindow.AboutSection);
            DrawWindow(window, System.IO.Path.Combine(folder, AboutFiles[answer == null ? 0 : 1]));
        }
        window.Close();

        var installation = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-screenshot-installation");
        Directory.CreateDirectory(installation);
        System.IO.File.WriteAllText(System.IO.Path.Combine(installation, "current.txt"), PlaceholderExe);
        System.IO.File.WriteAllText(System.IO.Path.Combine(installation, InstalledUpdate.LastCheckFile), "unchanged " + DateTime.UtcNow.AddMinutes(-3).ToString("o"));
        var installed = new SettingsWindow(settings, settingsPath, () => texts, () => { }, preview => { }, () => shown, answer => { }, null, null, new InstalledUpdate(installation, PlaceholderExe, () => true), () => { });
        SettingsTheme.Paint(installed, light, false);
        installed.ShowSection(SettingsWindow.AboutSection);
        DrawWindow(installed, System.IO.Path.Combine(folder, AboutFiles[2]));
        installed.Close();

        var welcome = new WelcomeWindow(() => texts, () => shown, answer => { });
        SettingsTheme.Paint(welcome, light, false);
        DrawWindow(welcome, System.IO.Path.Combine(folder, WelcomeFile));
        welcome.Close();
    }

    static StackPanel Stack(IList<Notice> notices, UserSettings settings, Texts texts)
    {
        var look = settings.Look;
        var stack = new StackPanel { Width = look.Width };
        foreach (var notice in notices)
        {
            var card = new CardView(notice, texts, look, look.IsLight(), true) { Margin = new Thickness(CardView.IndentOf(notice), stack.Children.Count == 0 ? 0 : CardSpacing, 0, 0) };
            card.Connect(Connector.Of(notices, stack.Children.Count), CardSpacing);
            var glow = card.Effect as DropShadowEffect;
            if (glow != null) glow.BeginAnimation(DropShadowEffect.OpacityProperty, null);
            var stopped = new Expiry(settings.Of(notice.Kind).Expiry);
            stopped.Start(notice.Arrival);
            stopped.Pause(notice.Arrival.AddSeconds(SampleSecondsOnScreen));
            card.ShowExpiry(stopped, notice.Arrival);
            stack.Children.Add(card);
        }
        return stack;
    }

    static void Ask(Updater updater)
    {
        using (var answered = new ManualResetEventSlim())
        {
            updater.Check(answered.Set);
            answered.Wait();
        }
    }

    static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
        {
            yield return child;
            foreach (var deeper in Descendants(child)) yield return deeper;
        }
    }

    public static string SessionsFile(PanelLayout layout)
    {
        return "sessions-" + layout.ToString().ToLowerInvariant() + ".png";
    }

    static void DrawPanel(PanelWindow panel, Brush desktop, string path)
    {
        var frame = Framed(Detached(panel), desktop, Margin);
        frame.Resources = panel.Resources;
        Draw(frame, path);
        panel.Close();
    }

    public static string StateFile(ConnectionState state)
    {
        return "connection-" + state.ToString().ToLowerInvariant() + ".png";
    }

    static Connection Sample(ConnectionState state)
    {
        var connected = state == ConnectionState.Waiting || state == ConnectionState.Receiving || state == ConnectionState.HooksOff || state == ConnectionState.PortTaken;
        return new Connection
        {
            State = state,
            Installed = connected ? ClaudeHooks.Events.Length : state == ConnectionState.NeedsRepair ? ClaudeHooks.Events.Length - 3 : 0,
            Present = connected || state == ConnectionState.NeedsRepair,
            FileExists = state != ConnectionState.NoClaudeCode,
            Last = state == ConnectionState.Receiving ? new LastEvent { At = DateTime.Now, Project = "demo" } : null,
        };
    }

    static void DrawWindow(Window window, string path)
    {
        var frame = Framed(Detached(window), (Brush)window.Resources[SettingsTheme.Page], 0);
        frame.Resources = window.Resources;
        frame.Width = window.Width;
        Draw(frame, path);
    }

    static SessionRow[] SampleSessions()
    {
        var now = DateTime.Now;
        var sessions = new[]
        {
            Session("Fix the flaky checkout test", "demo", SessionState.Waiting, now.AddMinutes(-3)),
            Session("Redesign the landing page", "site", SessionState.Waiting, now),
            Session("Paginate the orders endpoint", "api", SessionState.Stopped, now.AddMinutes(-12)),
            Session("Check the sign-in form", "tools", SessionState.Working, now.AddMinutes(-1)),
            Session("docs", "docs", SessionState.Working, now.AddMinutes(-25)),
            Session("Rename the settings sections", "demo", SessionState.Idle, now.AddMinutes(-8)),
            Session("Try the new parser on the sample files", "parser", SessionState.Idle, now.AddHours(-2)),
        };
        foreach (var name in new[] { "Explore", "Review the form's validation" }) sessions[3].Subagents.Add(new Subagent { Id = name, Name = name, LastEvent = now });
        return sessions;
    }

    static Notice SampleSubagent(Texts texts, string project, string name)
    {
        var finished = new HookEvent { Name = "SubagentStop", Session = "screenshot-" + project, Agent = name, AgentType = name, Cwd = @"C:\work\" + project, LastMessage = "Three files read the orders, and only one of them has a test.", Entrypoint = "claude-vscode" };
        return new NoticeState(() => texts).Apply(finished, DateTime.Now, project == "api" ? "Paginate the orders endpoint" : "Redesign the landing page", key => false);
    }

    static SessionRow Session(string title, string project, SessionState state, DateTime since)
    {
        return new SessionRow { Session = "screenshot-" + title, Title = title, Project = project, Cwd = @"C:\work\" + project, State = state, Since = since, LastEvent = since, FromVsCode = true };
    }

    static IList<Notice> SampleNotices(Texts texts)
    {
        var state = new NoticeState(() => texts);
        var samples = new[]
        {
            Sample("PermissionRequest", "demo", "Bash", new Dictionary<string, object> { { "command", "npm test -- --watch=false" }, { "description", "Run the unit tests once" } }, null, "Fix the flaky checkout test"),
            Sample("PreToolUse", "site", "AskUserQuestion", new Dictionary<string, object> { { "questions", new object[] { new Dictionary<string, object> { { "question", "Keep the old header?" }, { "options", new object[] { new Dictionary<string, object> { { "label", "Yes" } }, new Dictionary<string, object> { { "label", "No" } } } } } } } }, null, "Redesign the landing page"),
            Sample("Stop", "api", null, null, "Added pagination to `/orders` and updated the docs.", "Paginate the orders endpoint"),
            Sample("PermissionRequest", "tools", "mcp__chrome-devtools__click", new Dictionary<string, object> { { "uid", "1" } }, null, "Check the sign-in form"),
        };
        var now = DateTime.Now;
        return samples.Select(sample => state.Apply(sample.Item1, now, sample.Item2, key => false)).ToList();
    }

    static Tuple<HookEvent, string> Sample(string name, string project, string tool, object input, string lastMessage, string title)
    {
        return Tuple.Create(new HookEvent { Name = name, Session = "screenshot-" + project, Cwd = @"C:\work\" + project, Tool = tool, Input = input, LastMessage = lastMessage, Entrypoint = "claude-vscode" }, title);
    }

    static FrameworkElement Detached(Window window)
    {
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        TextElement.SetFontFamily(content, window.FontFamily);
        TextElement.SetFontSize(content, window.FontSize);
        TextElement.SetForeground(content, window.Foreground);
        TextOptions.SetTextFormattingMode(content, TextOptions.GetTextFormattingMode(window));
        return content;
    }

    static Border Framed(FrameworkElement content, Brush background, double margin)
    {
        return new Border { Background = background, Padding = new Thickness(margin), Child = content };
    }

    static void Draw(FrameworkElement element, string path)
    {
        element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        element.Arrange(new Rect(element.DesiredSize));
        element.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth * Scale), (int)Math.Ceiling(element.ActualHeight * Scale), 96 * Scale, 96 * Scale, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = new FileStream(path, FileMode.Create)) encoder.Save(stream);
    }
}
