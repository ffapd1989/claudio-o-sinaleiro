using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using File = System.IO.File;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

static class Program
{
    static readonly string[] TitledEvents = { "PermissionRequest", "PreToolUse", "Elicitation", "Stop", "SubagentStop", "UserPromptSubmit" };
    static readonly string OwnPath = Process.GetCurrentProcess().MainModule.FileName;
    static readonly TimeSpan SameClick = TimeSpan.FromMilliseconds(400);
    static readonly TimeSpan TestWait = TimeSpan.FromSeconds(3);
    static readonly TimeSpan SilentSession = TimeSpan.FromHours(4);
    static readonly TimeSpan PinnedPanelRest = TimeSpan.FromSeconds(1);
    const string ShowSignal = @"Local\claudio-o-sinaleiro-show";
    const string StartupArgument = "--startup";
    const string WelcomeArgument = "--welcome";
    static Log log;
    static int crashing;

    [STAThread]
    static int Main(string[] args)
    {
        var texts = Texts.For(UserSettings.Load(UserSettings.DefaultPath()).Language);
        var notify = Argument(args, "--notify");
        if (notify != null)
        {
            ShowNotice(notify == "crash" ? texts.CrashNotice : texts.UpdateFailedNotice);
            return 0;
        }
        var smoke = Argument(args, "--smoke");
        if (smoke != null) return Smoke(smoke, texts);
        var screenshots = Argument(args, "--screenshot");
        if (screenshots != null) return Screenshot(screenshots, Argument(args, "--language"), Argument(args, "--theme"));
        var predecessor = Argument(args, "--succeeds");
        int predecessorId;
        if (predecessor != null && int.TryParse(predecessor, out predecessorId)) WaitForExit(predecessorId);

        bool first;
        using (var single = new Mutex(true, @"Local\claudio-o-sinaleiro", out first))
        {
            if (!first)
            {
                if (predecessor == null && Array.IndexOf(args, StartupArgument) < 0) AskRunningCopyToShow();
                return 0;
            }
            log = new Log(Log.AppFolder);
            log.Write("start " + OwnPath);
            AppDomain.CurrentDomain.UnhandledException += (sender, eventArgs) => Crash(eventArgs.ExceptionObject as Exception);
            Run(Array.IndexOf(args, WelcomeArgument) >= 0);
            log.Write("end");
            single.ReleaseMutex();
        }
        return 0;
    }

    static void Run(bool welcomeAsked)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (sender, eventArgs) =>
        {
            eventArgs.Handled = true;
            Crash(eventArgs.Exception);
        };
        var testCrash = Environment.GetEnvironmentVariable("SINALEIRO_TEST_CRASH") == "1";
        var settingsPath = UserSettings.DefaultPath();
        var firstRun = !File.Exists(settingsPath);
        var settings = UserSettings.Load(settingsPath);
        Func<Texts> texts = () => Texts.For(settings.Language);
        var standaloneExe = Versions.Current(Log.AppFolder) == null ? OwnPath : null;
        if (firstRun)
        {
            if (standaloneExe != null) Autostart.Set(standaloneExe, true);
            settings.Save(settingsPath);
        }
        else if (standaloneExe != null && Autostart.IsOn(standaloneExe)) Autostart.Set(standaloneExe, true);
        Updater.CleanUp(OwnPath);
        var release = standaloneExe == null ? null : Updater.ReleaseOf(Versions.Build());
        var installedUpdate = standaloneExe == null ? new InstalledUpdate(Log.AppFolder, OwnPath, InstalledUpdate.StartTask) : null;
        var updater = release == null ? null : new Updater(OwnPath, release, action => app.Dispatcher.BeginInvoke(action));
        var restartPending = false;
        LastEvent lastEvent = null;
        Action<string> testAnswer = null;
        var state = new NoticeState(texts);
        var history = new NoticeHistory();
        var sessions = new Sessions(texts);
        TrayIcon tray = null;
        Action showWaiting = () =>
        {
            var waiting = sessions.Rows(DateTime.Now, SilentSession).Where(row => row.State == SessionState.Waiting).ToList();
            tray.ShowWaiting(waiting.Count, waiting.Any(row => row.Asked.Kind == NoticeKind.Permission), waiting.Any(row => row.Asked.Kind == NoticeKind.Question));
        };
        var titles = new SessionTitles(SessionTitles.MachineRoots());
        var stack = new CardStack(state, () => settings, texts, SessionLink.Open);
        PanelWindow pinned = null;
        var programClosesPinned = false;
        Action quit = () =>
        {
            programClosesPinned = true;
            app.Shutdown();
        };
        var server = new HookServer(HookServer.DefaultPort, (json, entrypoint) =>
        {
            var hookEvent = HookEvent.Parse(json, entrypoint);
            if (hookEvent != null && hookEvent.Session == SelfTest.Session)
            {
                app.Dispatcher.BeginInvoke(new Action(() =>
                {
                    stack.Test();
                    var answer = testAnswer;
                    testAnswer = null;
                    if (answer != null) answer(null);
                }));
                return;
            }
            Volatile.Write(ref lastEvent, new LastEvent { At = DateTime.Now, Project = hookEvent == null || string.IsNullOrEmpty(hookEvent.Cwd) ? null : SessionTitles.ProjectName(hookEvent.Cwd) });
            if (hookEvent == null || hookEvent.Headless) return;
            log.Write(hookEvent.Name + " " + hookEvent.Session);
            string title = null;
            if (Array.IndexOf(TitledEvents, hookEvent.Name) >= 0)
            {
                hookEvent.Cwd = titles.FolderOf(hookEvent.Transcript, hookEvent.Cwd, hookEvent.Session);
                title = titles.Of(hookEvent.Transcript, hookEvent.Cwd, hookEvent.Session);
            }
            app.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (testCrash) throw new InvalidOperationException("test crash");
                sessions.Apply(hookEvent, DateTime.Now, title);
                showWaiting();
                var raised = state.Apply(hookEvent, DateTime.Now, title, stack.OnScreen);
                if (raised != null && settings.Of(raised.Kind).Show) history.Add(raised);
                stack.Sync();
            }));
        });
        server.StateChanged += () => log.Write(server.Listening ? "listening" : "port taken");
        server.Failed += error => log.Write(error);
        Func<Connection> connection = () => Connection.Read(ClaudeHooks.SettingsPath(), ManagedSettings.Sources(System.IO.Path.GetDirectoryName(ClaudeHooks.SettingsPath())), server.Listening, Volatile.Read(ref lastEvent));
        Action<Action<string>> test = answer =>
        {
            if (!server.Listening)
            {
                answer(texts().TestPortTaken);
                return;
            }
            testAnswer = answer;
            Action<string> fail = error =>
            {
                if (testAnswer != answer) return;
                testAnswer = null;
                answer(error);
            };
            Task.Run(() =>
            {
                var error = SelfTest.Post(HookServer.DefaultPort);
                if (error != null) app.Dispatcher.BeginInvoke(new Action(() => fail(string.Format(texts().TestFailed, error))));
            });
            var wait = new DispatcherTimer { Interval = TestWait };
            wait.Tick += (sender, eventArgs) =>
            {
                wait.Stop();
                fail(texts().TestLost);
            };
            wait.Start();
        };
        PanelWindow panel = null;
        Action<Notice> openNotice = notice =>
        {
            SessionLink.Open(notice);
            stack.Forget(notice);
        };
        Action<SessionRow> openSession = row => SessionLink.Open(new Notice { Session = row.Session, Cwd = row.Cwd, FromVsCode = row.FromVsCode });
        Action toggleWindowMode = null;
        var savePlaces = new DispatcherTimer { Interval = PinnedPanelRest };
        savePlaces.Tick += (sender, eventArgs) =>
        {
            savePlaces.Stop();
            settings.Save(settingsPath);
        };
        Action coverCards = () => stack.Covered = pinned != null && pinned.WindowState != WindowState.Minimized;
        string pinnedBuiltWith = null;
        Action syncPinned = () =>
        {
            var wanted = settings.Pinned.On && !settings.Pinned.Closed;
            var builtWith = BuiltWith(settings);
            var onHistory = pinned != null && pinned.OnHistory;
            if (pinned != null && (!wanted || builtWith != pinnedBuiltWith))
            {
                programClosesPinned = true;
                pinned.Close();
                programClosesPinned = false;
            }
            if (wanted && pinned == null)
            {
                if (panel != null) panel.Close();
                pinnedBuiltWith = builtWith;
                pinned = new PanelWindow(now => sessions.Rows(now, SilentSession), sessions.Waited, history, texts(), settings.Look, settings.Panel, onHistory, () => 0, openNotice, openSession, settings.Pinned, settings.Pinned, () =>
                {
                    coverCards();
                    savePlaces.Stop();
                    savePlaces.Start();
                }, () => toggleWindowMode());
                pinned.Closed += (sender, eventArgs) =>
                {
                    pinned = null;
                    if (programClosesPinned) return;
                    settings.Pinned.Closed = true;
                    settings.Save(settingsPath);
                    coverCards();
                };
                pinned.Show();
            }
            coverCards();
            tray.Refresh();
        };
        Action<bool?> showPinned = onHistory =>
        {
            if (settings.Pinned.Closed)
            {
                settings.Pinned.Closed = false;
                settings.Save(settingsPath);
            }
            syncPinned();
            if (pinned.WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(pinned);
            if (onHistory.HasValue) pinned.Show(onHistory.Value);
            pinned.Activate();
        };
        Action followPinnedSetting = () =>
        {
            var justTurnedOn = settings.Pinned.On && !settings.Pinned.Closed && pinned == null;
            if (justTurnedOn) showPinned(null);
            else syncPinned();
        };
        SettingsWindow settingsWindow = null;
        Action openSettings = () =>
        {
            if (settingsWindow == null)
            {
                settingsWindow = new SettingsWindow(settings, settingsPath, texts, () =>
                {
                    stack.Restyle();
                    followPinnedSetting();
                    if (pinned != null) pinned.Show(pinned.OnHistory);
                }, stack.Preview, connection, test, standaloneExe, updater, installedUpdate, () =>
                {
                    Uninstall.Run(OwnPath, Log.AppFolder, System.IO.Path.GetDirectoryName(settingsPath));
                    log.Write("uninstalled");
                    quit();
                });
                settingsWindow.Closed += (sender, eventArgs) => settingsWindow = null;
                settingsWindow.Show();
            }
            settingsWindow.Activate();
        };
        var panelClosed = DateTime.MinValue;
        stack.Moved += () => { if (panel != null) panel.Place(); };
        Action<bool> openPanel = onHistory =>
        {
            if (settings.Pinned.On)
            {
                showPinned(onHistory);
                return;
            }
            var closedByThisClick = DateTime.Now - panelClosed < SameClick;
            if (closedByThisClick) return;
            if (panel != null)
            {
                panel.Show(onHistory);
                return;
            }
            panel = new PanelWindow(now => sessions.Rows(now, SilentSession), sessions.Waited, history, texts(), settings.Look, settings.Panel, onHistory, () => stack.WidthInUse, openNotice, openSession, settings.PanelPlace, null, () =>
            {
                savePlaces.Stop();
                savePlaces.Start();
            }, () => toggleWindowMode());
            panel.Closed += (sender, eventArgs) =>
            {
                panel = null;
                panelClosed = DateTime.Now;
            };
            panel.Show();
            panel.Activate();
        };
        toggleWindowMode = () =>
        {
            var shown = pinned ?? panel;
            var onHistory = shown != null && shown.OnHistory;
            settings.Pinned.On = !settings.Pinned.On;
            settings.Pinned.Closed = false;
            var firstTime = settings.Pinned.Width == 0;
            if (settings.Pinned.On && firstTime && panel != null) panel.GivePlaceTo(settings.Pinned);
            settings.Save(settingsPath);
            followPinnedSetting();
            openPanel(onHistory);
            if (settingsWindow != null) settingsWindow.Build();
        };
        tray = new TrayIcon(server, texts, () =>
        {
            if (settings.Pinned.On) showPinned(null);
            else openPanel(settings.IconOpensHistory);
        }, () => openPanel(false), () => openPanel(true), () => settings.Pinned.On, () =>
        {
            settings.Pinned.On = !settings.Pinned.On;
            settings.Pinned.Closed = false;
            settings.Save(settingsPath);
            followPinnedSetting();
            if (settingsWindow != null) settingsWindow.Build();
        }, openSettings, stack.Test, quit, () => settings.Look.IsLight());
        syncPinned();
        server.Start();
        var show = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignal);
        ThreadPool.RegisterWaitForSingleObject(show, (signal, timedOut) => app.Dispatcher.BeginInvoke(openSettings), null, Timeout.Infinite, false);
        if (firstRun || welcomeAsked) new WelcomeWindow(texts, connection, test).Show();
        else
        {
            var hooks = ClaudeHooks.Read(ClaudeHooks.SettingsPath());
            if (hooks.Unreadable || hooks.Installed < ClaudeHooks.Events.Length)
            {
                openSettings();
                settingsWindow.ShowSection(SettingsWindow.ConnectionSection);
            }
        }
        Action restartIfIdle = () =>
        {
            if (!restartPending || stack.Held > 0) return;
            log.Write("restarting into " + updater.Available);
            Process.Start(OwnPath, "--succeeds " + Process.GetCurrentProcess().Id);
            quit();
        };
        if (updater != null)
        {
            updater.Found += () => tray.Announce(string.Format(texts().UpdateBalloon, updater.Available), () =>
            {
                openSettings();
                settingsWindow.ShowSection(SettingsWindow.AboutSection);
            });
            updater.Installed += () =>
            {
                restartPending = true;
                restartIfIdle();
            };
            updater.Check();
            Every(TimeSpan.FromHours(6), () => updater.Check());
        }
        Every(TimeSpan.FromSeconds(2), () => stack.Quiet = QuietMode.IsOn());
        Every(TimeSpan.FromSeconds(60), () =>
        {
            showWaiting();
            syncPinned();
            restartIfIdle();
            var current = Versions.Current(Log.AppFolder);
            if (!Versions.ShouldSwitch(current, OwnPath, stack.Held, File.Exists)) return;
            log.Write("switching to " + current);
            Process.Start(current, "--succeeds " + Process.GetCurrentProcess().Id);
            quit();
        });
        app.Run();
        show.Dispose();
        tray.Dispose();
        server.Dispose();
    }

    static int Smoke(string resultPath, Texts texts)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var settings = UserSettings.Defaults();
        var state = new NoticeState(() => texts);
        new CardStack(state, () => settings, () => texts, notice => { });
        var samples = Enum.GetValues(typeof(NoticeKind)).Cast<NoticeKind>().Select(kind => new Notice { Kind = kind, Key = "smoke", Id = "smoke", Title = "smoke", Project = "smoke", FromVsCode = true, Detail = new Detail { Text = "smoke", Code = "smoke", Gray = "smoke" }, Arrival = DateTime.Now }).ToList();
        foreach (Highlight highlight in Enum.GetValues(typeof(Highlight)))
            foreach (IconSize icon in Enum.GetValues(typeof(IconSize)))
                foreach (var notice in samples)
                    new CardWindow(notice, texts, new Look { Highlight = highlight, Icon = icon }, icon == IconSize.Small).Close();
        var history = new NoticeHistory();
        foreach (var notice in samples) history.Add(notice);
        foreach (PanelLayout layout in Enum.GetValues(typeof(PanelLayout)))
            foreach (var pinned in new[] { null, new PinnedPanel() })
                new PanelWindow(now => new[] { new SessionRow { Session = "smoke", Title = "smoke", Project = "smoke", Since = now, Answered = samples[2] } }, now => TimeSpan.Zero, history, texts, settings.Look, layout, false, () => 0, notice => { }, row => { }, pinned ?? new WindowPlace(), pinned, () => { }, () => { }).Close();
        new SettingsWindow(settings, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-smoke-settings.json"), () => texts, () => { }, shown => { }, () => new Connection(), answer => { }, OwnPath, null, null, () => { }).Close();
        new WelcomeWindow(() => texts, () => new Connection(), answer => { }).Close();
        File.WriteAllText(resultPath, "ok");
        app.Shutdown();
        return 0;
    }

    static string BuiltWith(UserSettings settings)
    {
        return settings.Language + "|" + settings.Panel + "|" + settings.Look.IsLight() + "|" + settings.Look.Font;
    }

    static int Screenshot(string folder, string language, string theme)
    {
        Locale locale;
        if (!Enum.TryParse(language, true, out locale) || !Enum.IsDefined(typeof(Locale), locale)) locale = Locale.En;
        Theme chosenTheme;
        if (!Enum.TryParse(theme, true, out chosenTheme) || !Enum.IsDefined(typeof(Theme), chosenTheme)) chosenTheme = Theme.Dark;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        StateMark.Still = true;
        Screenshots.Save(folder, locale, chosenTheme);
        app.Shutdown();
        return 0;
    }

    static void Crash(Exception error)
    {
        if (Interlocked.Exchange(ref crashing, 1) == 1) return;
        var crashesPath = System.IO.Path.Combine(Log.AppFolder, "crashes.txt");
        var now = DateTime.Now;
        if (log != null) log.Write(error);
        var reopen = Crashes.Reopen(Crashes.Load(crashesPath), now);
        Crashes.Add(crashesPath, now);
        if (log != null) log.Write(reopen ? "reopening after a crash" : "giving up after three crashes");
        Process.Start(OwnPath, reopen ? "--succeeds " + Process.GetCurrentProcess().Id : "--notify crash");
        Environment.Exit(1);
    }

    static void AskRunningCopyToShow()
    {
        EventWaitHandle show;
        if (!EventWaitHandle.TryOpenExisting(ShowSignal, out show)) return;
        using (show) show.Set();
    }

    static void Every(TimeSpan interval, Action action)
    {
        var timer = new DispatcherTimer { Interval = interval };
        timer.Tick += (sender, eventArgs) => action();
        timer.Start();
    }

    static string Argument(string[] args, string name)
    {
        var at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
    }

    static void WaitForExit(int processId)
    {
        try
        {
            Process.GetProcessById(processId).WaitForExit(10000);
        }
        catch (ArgumentException)
        {
        }
    }

    static void ShowNotice(string text)
    {
        using (var icon = new System.Windows.Forms.NotifyIcon { Icon = System.Drawing.SystemIcons.Warning, Visible = true })
        {
            icon.ShowBalloonTip(10000, Texts.Name, text, System.Windows.Forms.ToolTipIcon.Warning);
            var until = DateTime.Now.AddSeconds(10);
            while (DateTime.Now < until)
            {
                System.Windows.Forms.Application.DoEvents();
                Thread.Sleep(100);
            }
            icon.Visible = false;
        }
    }
}
