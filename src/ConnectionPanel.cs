using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

public sealed class ConnectionPanel : StackPanel
{
    const double Indent = 18;
    static readonly FontFamily CodeFont = new FontFamily("Cascadia Mono, Consolas");

    readonly Func<Texts> texts;
    readonly Func<Connection> read;
    readonly Ellipse dot = new Ellipse { Width = 10, Height = 10, Margin = new Thickness(0, 5, 8, 0), VerticalAlignment = VerticalAlignment.Top };
    readonly TextBlock sentence = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
    readonly TextBlock hint = SettingsWindow.Quiet(new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(Indent, 4, 0, 0) });
    readonly Button main = new Button { Margin = new Thickness(0, 12, 8, 0) };
    readonly Button open = new Button { Margin = new Thickness(0, 12, 8, 0) };
    readonly Button remove = new Button { Margin = new Thickness(0, 12, 8, 0) };
    readonly TextBlock result = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(Indent, 8, 0, 0), Visibility = Visibility.Collapsed };
    readonly TextBlock entriesLink = new TextBlock { Margin = new Thickness(0, 12, 18, 0) };
    readonly StackPanel entries = new StackPanel { Margin = new Thickness(Indent, 8, 0, 0), Visibility = Visibility.Collapsed };
    readonly TextBlock details = SettingsWindow.Quiet(new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(Indent, 8, 0, 0), Visibility = Visibility.Collapsed });
    Connection shown;

    public ConnectionPanel(Func<Texts> texts, Func<Connection> read)
    {
        this.texts = texts;
        this.read = read;
        var current = texts();
        var path = ClaudeHooks.SettingsPath();

        var headline = new Grid();
        headline.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headline.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(sentence, 1);
        headline.Children.Add(dot);
        headline.Children.Add(sentence);
        Children.Add(headline);
        Children.Add(hint);

        main.SetResourceReference(StyleProperty, SettingsTheme.AccentButton);
        main.Click += (sender, args) => Act();
        open.Content = current.OpenFile;
        open.Click += (sender, args) => OpenFile(path);
        remove.Content = current.RemoveHooks;
        remove.Click += (sender, args) => Write(() => ClaudeHooks.RemoveFile(path));
        var actions = new WrapPanel { Margin = new Thickness(Indent, 0, 0, 0) };
        actions.Children.Add(main);
        actions.Children.Add(open);
        actions.Children.Add(remove);
        Children.Add(actions);
        Children.Add(result);

        entriesLink.Inlines.Add(Toggle(current.ShowEntries, entries));
        var detailsLink = new TextBlock { Margin = new Thickness(0, 12, 0, 0) };
        detailsLink.Inlines.Add(Toggle(current.Details, details));
        var links = new WrapPanel { Margin = new Thickness(Indent, 0, 0, 0) };
        links.Children.Add(entriesLink);
        links.Children.Add(detailsLink);
        Children.Add(links);

        var text = ClaudeHooks.EntriesText();
        entries.Children.Add(SettingsWindow.Quiet(new TextBlock { Text = string.Format(current.EntriesIntro, path), TextWrapping = TextWrapping.Wrap }));
        var box = new TextBox { Text = text, IsReadOnly = true, FontFamily = CodeFont, FontSize = 12.5, MaxHeight = 168, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(box, current.ShowEntries);
        entries.Children.Add(box);
        var copy = new Button { Content = current.Copy, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        copy.Click += (sender, args) =>
        {
            Clipboard.SetText(text);
            copy.Content = texts().Copied;
        };
        entries.Children.Add(copy);
        Children.Add(entries);
        Children.Add(details);
        Refresh();
    }

    public void Refresh()
    {
        shown = read();
        var current = texts();
        var state = shown.State;
        var folder = System.IO.Path.GetDirectoryName(ClaudeHooks.SettingsPath());
        var last = shown.Last;
        var age = last == null ? null : Age.Since(last.At, DateTime.Now, current);
        string mainText = null;
        switch (state)
        {
            case ConnectionState.NotConnected: Say(current.NotConnected, current.NotConnectedHint); mainText = current.Connect; break;
            case ConnectionState.NeedsRepair: Say(current.NeedsRepair, current.NeedsRepairHint); mainText = current.Repair; break;
            case ConnectionState.Waiting: Say(current.Waiting, current.WaitingHint); break;
            case ConnectionState.Receiving: Say(current.Receiving, last.Project == null ? string.Format(current.LastEvent, age) : string.Format(current.LastEventFrom, age, last.Project)); break;
            case ConnectionState.Unreadable: Say(current.HooksUnreadable, current.HooksUnreadableHint); mainText = current.OpenFile; break;
            case ConnectionState.NoClaudeCode: Say(current.NoClaudeCode, string.Format(current.NoClaudeCodeHint, folder)); mainText = current.InstallClaudeCode; break;
            case ConnectionState.HooksOff: Say(current.HooksOff, current.HooksOffHint); mainText = current.OpenFile; break;
            case ConnectionState.Blocked: Say(current.Blocked, current.BlockedHint); break;
            default: Say(current.PortTaken, current.PortTakenHint); break;
        }
        var connected = state == ConnectionState.Waiting || state == ConnectionState.Receiving;
        var waitsForUser = state == ConnectionState.NotConnected || state == ConnectionState.NeedsRepair || state == ConnectionState.NoClaudeCode;
        dot.Fill = new SolidColorBrush(connected ? SettingsWindow.DoneColor : waitsForUser ? SettingsWindow.PermissionColor : SettingsWindow.FailureColor);
        main.Content = mainText;
        main.Visibility = Shown(mainText != null);
        open.Visibility = Shown(shown.FileExists && mainText != current.OpenFile && state != ConnectionState.Blocked);
        remove.Visibility = Shown(shown.Present);
        var writes = state == ConnectionState.NotConnected || state == ConnectionState.NeedsRepair;
        entriesLink.Visibility = Shown(writes);
        if (!writes) entries.Visibility = Visibility.Collapsed;
        details.Text = (state == ConnectionState.Unreadable ? "" : string.Format(current.HooksCount, shown.Installed, ClaudeHooks.Events.Length) + Environment.NewLine) + ClaudeHooks.SettingsPath();
    }

    void Say(string what, string more)
    {
        sentence.Text = what;
        hint.Text = more;
    }

    void Act()
    {
        var path = ClaudeHooks.SettingsPath();
        switch (shown.State)
        {
            case ConnectionState.NotConnected:
            case ConnectionState.NeedsRepair: Write(() => ClaudeHooks.InstallFile(path)); break;
            case ConnectionState.NoClaudeCode: Process.Start(Texts.ClaudeCodeSetup); break;
            default: OpenFile(path); break;
        }
    }

    void Write(Func<bool> change)
    {
        var current = texts();
        var failure = "";
        try
        {
            change();
        }
        catch (FormatException)
        {
            failure = current.HooksUnreadable;
        }
        catch (System.IO.IOException error)
        {
            failure = string.Format(current.HooksFailed, error.Message);
        }
        catch (UnauthorizedAccessException error)
        {
            failure = string.Format(current.HooksFailed, error.Message);
        }
        result.Text = failure;
        result.Visibility = Shown(failure.Length > 0);
        Refresh();
    }

    static void OpenFile(string path)
    {
        try
        {
            Process.Start(path);
        }
        catch (Win32Exception)
        {
            Process.Start("notepad.exe", "\"" + path + "\"");
        }
    }

    static Hyperlink Toggle(string text, FrameworkElement target)
    {
        var link = new Hyperlink(new Run(text));
        link.Click += (sender, args) => target.Visibility = Shown(target.Visibility != Visibility.Visible);
        return link;
    }

    static Visibility Shown(bool visible)
    {
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }
}
