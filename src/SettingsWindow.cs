using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

public sealed class SettingsWindow : Window
{
    const int LookTab = 1;
    public const int AboutTab = 2;
    const double TextWidth = 440;
    static readonly TimeSpan SliderRest = TimeSpan.FromMilliseconds(400);
    static readonly FontFamily TextFont = new FontFamily("Segoe UI Variable Text, Segoe UI");
    static readonly Brush QuietInk = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80));
    static readonly Color PermissionColor = Color.FromRgb(0xFA, 0xCC, 0x15);
    static readonly Color QuestionColor = Color.FromRgb(0xF9, 0x73, 0x16);
    static readonly Color DoneColor = Color.FromRgb(0x22, 0xC5, 0x5E);
    static readonly Color FailureColor = Color.FromRgb(0xEF, 0x44, 0x44);

    readonly UserSettings settings;
    readonly string path;
    readonly Func<Texts> texts;
    readonly Action changed;
    readonly Action<bool> preview;
    readonly DispatcherTimer saveWhenSliderRests = new DispatcherTimer { Interval = SliderRest };
    readonly Func<DateTime?> lastEvent;
    readonly string standaloneExe;
    readonly Updater updater;
    readonly Action uninstall;
    readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
    readonly Ellipse hooksDot = new Ellipse { Width = 10, Height = 10, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock hooksCount = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = TextWidth, HorizontalAlignment = HorizontalAlignment.Left };
    readonly TextBlock hooksEvent = new TextBlock { Foreground = QuietInk, Margin = new Thickness(18, 2, 0, 0) };
    readonly TextBlock hooksResult = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = TextWidth, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
    int tab;
    bool volumeMoved;
    string updateState;
    TextBlock updateText;
    Button updateButton;

    public SettingsWindow(UserSettings settings, string path, Func<Texts> texts, Action changed, Action<bool> preview, Func<DateTime?> lastEvent, string standaloneExe, Updater updater, Action uninstall)
    {
        this.settings = settings;
        this.path = path;
        this.texts = texts;
        this.changed = changed;
        this.preview = preview;
        this.lastEvent = lastEvent;
        this.standaloneExe = standaloneExe;
        this.updater = updater;
        this.uninstall = uninstall;
        Title = Texts.Name;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = TextFont;
        FontSize = 13;
        Build();
        clock.Tick += (sender, args) =>
        {
            ShowHooks();
            ShowUpdate();
        };
        clock.Start();
        saveWhenSliderRests.Tick += (sender, args) =>
        {
            SaveSlider();
            if (volumeMoved) PlayFirstSound();
            volumeMoved = false;
        };
        Closed += (sender, args) =>
        {
            clock.Stop();
            if (saveWhenSliderRests.IsEnabled) SaveSlider();
            preview(false);
        };
    }

    void Build()
    {
        var current = texts();
        ShowHooks();
        var settingsPanel = SettingsPanel(current);
        var lookPanel = LookPanel(current);
        var aboutPanel = About(current);
        ShowUpdate();
        Equalize(settingsPanel, lookPanel, aboutPanel);
        var tabs = new TabControl { Margin = new Thickness(10) };
        tabs.Items.Add(new TabItem { Header = current.TabSettings, Content = settingsPanel });
        tabs.Items.Add(new TabItem { Header = current.TabLook, Content = lookPanel });
        tabs.Items.Add(new TabItem { Header = current.TabAbout, Content = aboutPanel });
        tabs.SelectedIndex = tab;
        tabs.SelectionChanged += (sender, args) =>
        {
            if (args.Source != tabs) return;
            tab = tabs.SelectedIndex;
            preview(tab == LookTab);
        };
        Content = tabs;
        preview(tab == LookTab);
    }

    public void ShowTab(int index)
    {
        tab = index;
        Build();
    }

    FrameworkElement SettingsPanel(Texts current)
    {
        var panel = NewPanel();
        var grid = new Grid();
        for (var column = 0; column < 5; column++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (var row = 0; row < 4; row++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Place(grid, Header(current.ColumnShow), 0, 1);
        Place(grid, Header(current.ColumnSound), 0, 2);
        Place(grid, Header(current.ColumnExpiry), 0, 4);
        AddRow(grid, 1, NoticeKind.Permission, current.RowPermission, PermissionColor, current);
        AddRow(grid, 2, NoticeKind.Question, current.RowQuestion, QuestionColor, current);
        AddRow(grid, 3, NoticeKind.Done, current.RowDone, DoneColor, current);
        panel.Children.Add(grid);

        var general = new Grid { Margin = new Thickness(0, 15, 0, 0) };
        general.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        general.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        AddNamedRow(general, current.Volume, SliderFor(0, UserSettings.LoudestVolume, UserSettings.VolumeStep, settings.Volume, value => { settings.Volume = value; volumeMoved = true; }, value => value + "%"));

        var languages = new[] { current.LanguageAutomatic }.Concat(Texts.LanguageNames).ToList();
        var language = new ComboBox { ItemsSource = languages, SelectedIndex = settings.Language.HasValue ? (int)settings.Language.Value + 1 : 0, Width = 180 };
        language.SelectionChanged += (sender, args) =>
        {
            settings.Language = language.SelectedIndex == 0 ? (Locale?)null : (Locale)(language.SelectedIndex - 1);
            Save();
            Dispatcher.BeginInvoke(new Action(Build));
        };
        AddNamedRow(general, current.Language, language);
        panel.Children.Add(general);

        if (standaloneExe != null)
        {
            var autostart = new CheckBox { Content = current.StartWithWindows, IsChecked = Autostart.IsOn(standaloneExe), Margin = new Thickness(0, 12, 0, 0) };
            autostart.Click += (sender, args) =>
            {
                Autostart.Set(standaloneExe, autostart.IsChecked == true);
                autostart.IsChecked = Autostart.IsOn(standaloneExe);
            };
            panel.Children.Add(autostart);
        }

        panel.Children.Add(new TextBlock { Text = current.HooksTitle, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 20, 0, 6) });
        var countRow = new StackPanel { Orientation = Orientation.Horizontal };
        Detach(hooksDot, hooksCount, hooksEvent, hooksResult);
        countRow.Children.Add(hooksDot);
        countRow.Children.Add(hooksCount);
        panel.Children.Add(countRow);
        panel.Children.Add(new TextBlock { Text = ClaudeHooks.SettingsPath(), Foreground = QuietInk, FontSize = 12, Margin = new Thickness(18, 2, 0, 0), MaxWidth = TextWidth, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Left });
        panel.Children.Add(hooksEvent);
        var reinstall = new Button { Content = current.ReinstallHooks, Padding = new Thickness(12, 3, 12, 3), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0) };
        reinstall.Click += (sender, args) => Reinstall();
        panel.Children.Add(reinstall);
        hooksResult.Text = "";
        panel.Children.Add(hooksResult);
        var remove = new Button { Content = current.Uninstall, Padding = new Thickness(12, 3, 12, 3), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 20, 0, 0) };
        remove.Click += (sender, args) => Uninstall();
        panel.Children.Add(remove);
        return panel;
    }

    FrameworkElement LookPanel(Texts current)
    {
        var look = settings.Look;
        var panel = NewPanel();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        AddNamedRow(grid, current.Theme, Choices(current.ThemeNames, (int)look.Theme, index => look.Theme = (Theme)index));
        AddNamedRow(grid, current.Highlight, Choices(current.HighlightNames, (int)look.Highlight, index => look.Highlight = (Highlight)index));
        var glow = new CheckBox { Content = current.Glow, IsChecked = look.Glow };
        glow.Click += (sender, args) => { look.Glow = glow.IsChecked == true; Save(); };
        AddNamedRow(grid, "", glow);
        AddNamedRow(grid, current.Icon, Choices(current.IconNames, (int)look.Icon, index => look.Icon = (IconSize)index));
        AddNamedRow(grid, current.Font, Choices(Look.Fonts, Array.IndexOf(Look.Fonts, look.Font), index => look.Font = Look.Fonts[index]));
        AddNamedRow(grid, current.TextSize, SliderFor(Look.NormalText, Look.LargestText, Look.TextStep, look.TextPercent, value => look.TextPercent = value, value => value + "%"));
        AddNamedRow(grid, current.Lines, Choices(Enumerable.Range(1, Look.MostLines).Select(lines => lines.ToString()).ToList(), look.Lines - 1, index => look.Lines = index + 1));
        AddNamedRow(grid, current.Width, SliderFor(Look.NarrowestWidth, Look.WidestWidth, Look.WidthStep, look.Width, value => look.Width = value, value => value + " px"));
        AddNamedRow(grid, current.MinimumHeight, SliderFor(Look.AutomaticHeight, Look.TallestMinimum, Look.HeightStep, look.MinimumHeight, value => look.MinimumHeight = value, value => value == Look.AutomaticHeight ? current.HeightAutomatic : value + " px"));
        panel.Children.Add(grid);
        panel.Children.Add(new TextBlock { Text = current.LookNote, Foreground = QuietInk, TextWrapping = TextWrapping.Wrap, MaxWidth = TextWidth, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 20, 0, 0) });
        return panel;
    }

    static void AddNamedRow(Grid grid, string name, FrameworkElement control)
    {
        var row = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var label = new TextBlock { Text = name, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        AutomationProperties.SetLabeledBy(control, label);
        control.HorizontalAlignment = HorizontalAlignment.Left;
        control.Margin = new Thickness(0, 5, 0, 5);
        Grid.SetRow(label, row);
        Grid.SetRow(control, row);
        Grid.SetColumn(control, 1);
        grid.Children.Add(label);
        grid.Children.Add(control);
    }

    ComboBox Choices(IList<string> names, int selected, Action<int> choose)
    {
        var list = new ComboBox { ItemsSource = names, SelectedIndex = selected, Width = 220 };
        list.SelectionChanged += (sender, args) =>
        {
            choose(list.SelectedIndex);
            Save();
        };
        return list;
    }

    FrameworkElement SliderFor(int least, int most, int step, int value, Action<int> choose, Func<int, string> describe)
    {
        var slider = new Slider { Minimum = least, Maximum = most, TickFrequency = step, SmallChange = step, LargeChange = step * 2, IsSnapToTickEnabled = true, Value = value, Width = 220 };
        var shown = new TextBlock { Text = describe(value), Foreground = QuietInk, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), MinWidth = 80 };
        slider.ValueChanged += (sender, args) =>
        {
            var chosen = (int)Math.Round(args.NewValue);
            choose(chosen);
            shown.Text = describe(chosen);
            changed();
            saveWhenSliderRests.Stop();
            saveWhenSliderRests.Start();
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(slider);
        row.Children.Add(shown);
        return row;
    }

    void SaveSlider()
    {
        saveWhenSliderRests.Stop();
        settings.Save(path);
    }

    void PlayFirstSound()
    {
        var kinds = new[] { settings.Permission, settings.Question, settings.Done };
        Sounds.Play(kinds.Select(kind => kind.Sound).FirstOrDefault(sound => sound != Sound.None), settings.Volume);
    }

    void Reinstall()
    {
        var current = texts();
        try
        {
            hooksResult.Text = ClaudeHooks.InstallFile(ClaudeHooks.SettingsPath()) ? current.HooksWritten : current.HooksAlreadyRight;
        }
        catch (FormatException)
        {
            hooksResult.Text = current.HooksUnreadable;
        }
        catch (System.IO.IOException error)
        {
            hooksResult.Text = string.Format(current.HooksFailed, error.Message);
        }
        catch (UnauthorizedAccessException error)
        {
            hooksResult.Text = string.Format(current.HooksFailed, error.Message);
        }
        ShowHooks();
    }

    void Uninstall()
    {
        var current = texts();
        if (MessageBox.Show(this, current.UninstallConfirm, Texts.Name, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            ClaudeHooks.RemoveFile(ClaudeHooks.SettingsPath());
        }
        catch (FormatException)
        {
            MessageBox.Show(this, current.HooksUnreadable, Texts.Name);
        }
        catch (System.IO.IOException error)
        {
            MessageBox.Show(this, string.Format(current.HooksFailed, error.Message), Texts.Name);
        }
        catch (UnauthorizedAccessException error)
        {
            MessageBox.Show(this, string.Format(current.HooksFailed, error.Message), Texts.Name);
        }
        uninstall();
    }

    void ShowUpdate()
    {
        if (updateText == null) return;
        var current = texts();
        var visible = updater != null && updater.Available != null;
        updateText.Visibility = updateButton.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (!visible) return;
        updateText.Text = updateState ?? string.Format(current.UpdateAvailable, updater.Available);
        updateButton.Visibility = updateState == null ? Visibility.Visible : Visibility.Collapsed;
    }

    void ShowHooks()
    {
        var current = texts();
        var status = ClaudeHooks.Read(ClaudeHooks.SettingsPath());
        var total = ClaudeHooks.Events.Length;
        hooksCount.Text = status.Unreadable ? current.HooksUnreadable : string.Format(current.HooksCount, status.Installed, total);
        hooksDot.Fill = new SolidColorBrush(status.Unreadable ? FailureColor : status.Installed == total ? DoneColor : PermissionColor);
        var last = lastEvent();
        hooksEvent.Text = last.HasValue ? string.Format(current.LastEvent, Age.Since(last.Value, DateTime.Now, current)) : current.NoEventYet;
    }

    FrameworkElement About(Texts current)
    {
        var panel = NewPanel();
        panel.HorizontalAlignment = HorizontalAlignment.Center;
        var image = new Image { Source = LargestIcon(), Width = 64, Height = 64, Margin = new Thickness(0, 4, 0, 8) };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        panel.Children.Add(image);
        panel.Children.Add(Centered(new TextBlock { Text = Texts.Name, FontSize = 20, FontWeight = FontWeights.SemiBold }));
        panel.Children.Add(Centered(new TextBlock { Text = current.AnswersTo, Foreground = QuietInk, Margin = new Thickness(0, 2, 0, 0) }));
        panel.Children.Add(Centered(new TextBlock { Text = string.Format(current.Version, Versions.Build()), Foreground = QuietInk, Margin = new Thickness(0, 2, 0, 0) }));
        updateText = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 420, Margin = new Thickness(0, 8, 0, 0) };
        updateButton = new Button { Content = current.UpdateNow, Padding = new Thickness(12, 3, 12, 3), Margin = new Thickness(0, 6, 0, 0) };
        updateButton.Click += (sender, args) =>
        {
            updateState = texts().UpdateDownloading;
            ShowUpdate();
            updater.Install(error =>
            {
                updateState = error == null ? texts().UpdateReady : string.Format(texts().UpdateFailed, error);
                ShowUpdate();
            });
        };
        panel.Children.Add(Centered(updateText));
        panel.Children.Add(Centered(updateButton));
        panel.Children.Add(Centered(new TextBlock { Text = current.AboutPhrase, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 420, Margin = new Thickness(0, 12, 0, 0) }));
        panel.Children.Add(Centered(new TextBlock(Link(Texts.Repository, Texts.Repository.Substring("https://".Length))) { Margin = new Thickness(0, 10, 0, 0) }));
        var author = new TextBlock { Margin = new Thickness(0, 14, 0, 14) };
        author.Inlines.Add(new Run(string.Format(current.MadeBy, Texts.Author) + " · "));
        author.Inlines.Add(Link("https://" + Texts.AuthorSite, Texts.AuthorSite));
        panel.Children.Add(Centered(author));
        panel.Children.Add(Centered(Skyline.Drawing(current.MadeIn)));
        return panel;
    }

    static StackPanel NewPanel()
    {
        var panel = new StackPanel { Margin = new Thickness(18) };
        TextElement.SetFontFamily(panel, TextFont);
        TextElement.SetFontSize(panel, 13.0);
        return panel;
    }

    static FrameworkElement Centered(FrameworkElement element)
    {
        element.HorizontalAlignment = HorizontalAlignment.Center;
        return element;
    }

    static Hyperlink Link(string address, string text)
    {
        var link = new Hyperlink(new Run(text)) { NavigateUri = new Uri(address) };
        link.RequestNavigate += (sender, args) => Process.Start(args.Uri.AbsoluteUri);
        return link;
    }

    static BitmapSource LargestIcon()
    {
        using (var stream = TrayIcon.OpenIcon())
        {
            var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            return decoder.Frames.OrderByDescending(frame => frame.PixelWidth).First();
        }
    }

    static void Equalize(params FrameworkElement[] panels)
    {
        foreach (var panel in panels) panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var width = panels.Max(panel => panel.DesiredSize.Width);
        var height = panels.Max(panel => panel.DesiredSize.Height);
        foreach (var panel in panels)
        {
            panel.MinWidth = width - panel.Margin.Left - panel.Margin.Right;
            panel.MinHeight = height - panel.Margin.Top - panel.Margin.Bottom;
        }
    }

    static void Detach(params FrameworkElement[] elements)
    {
        foreach (var element in elements)
        {
            var parent = element.Parent as Panel;
            if (parent != null) parent.Children.Remove(element);
        }
    }

    void AddRow(Grid grid, int row, NoticeKind kind, string name, Color accent, Texts current)
    {
        var kindSettings = settings.Of(kind);
        var label = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        label.Children.Add(new Ellipse { Width = 10, Height = 10, Fill = new SolidColorBrush(accent), Margin = new Thickness(0, 0, 8, 0) });
        label.Children.Add(new TextBlock { Text = name, FontWeight = FontWeights.SemiBold });
        Place(grid, label, row, 0);

        var show = new CheckBox { IsChecked = kindSettings.Show, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        show.Click += (sender, args) => { kindSettings.Show = show.IsChecked == true; Save(); };
        Place(grid, show, row, 1);

        var sounds = Enum.GetValues(typeof(Sound)).Cast<Sound>().ToList();
        var sound = new ComboBox { ItemsSource = sounds.Select(item => current.SoundNames[(int)item]).ToList(), SelectedIndex = sounds.IndexOf(kindSettings.Sound), Width = 120 };
        sound.SelectionChanged += (sender, args) =>
        {
            kindSettings.Sound = sounds[sound.SelectedIndex];
            Sounds.Play(kindSettings.Sound, settings.Volume);
            Save();
        };
        Place(grid, sound, row, 2);

        var play = new Button { Content = current.Play, Padding = new Thickness(10, 2, 10, 2) };
        play.Click += (sender, args) => Sounds.Play(kindSettings.Sound, settings.Volume);
        Place(grid, play, row, 3);

        var options = UserSettings.ExpiryOptions.ToList();
        var expiry = new ComboBox { ItemsSource = options.Select(option => ExpiryName(option, current)).ToList(), SelectedIndex = options.IndexOf(kindSettings.Expiry), Width = 100 };
        expiry.SelectionChanged += (sender, args) =>
        {
            kindSettings.Expiry = options[expiry.SelectedIndex];
            Save();
        };
        Place(grid, expiry, row, 4);
    }

    static string ExpiryName(TimeSpan? option, Texts current)
    {
        if (option == null) return current.Never;
        return option.Value.TotalSeconds < 60 ? option.Value.TotalSeconds + " s" : option.Value.TotalMinutes + " min";
    }

    void Save()
    {
        settings.Save(path);
        changed();
    }

    static TextBlock Header(string text)
    {
        return new TextBlock { Text = text, Foreground = QuietInk, HorizontalAlignment = HorizontalAlignment.Center };
    }

    static void Place(Grid grid, UIElement element, int row, int column)
    {
        var framed = element as FrameworkElement;
        if (framed != null) framed.Margin = new Thickness(column == 0 ? 0 : 8, row == 0 ? 0 : 6, framed.Margin.Right, 0);
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }
}
