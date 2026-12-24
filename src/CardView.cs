using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

public sealed class CardView : Border
{
    public static readonly int[] SnoozeMinutes = { 3, 5, 10, 15 };
    static readonly FontFamily CodeFont = new FontFamily("Cascadia Mono, Consolas");
    static readonly FontFamily SymbolFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    const string ClockSymbol = "\uE823";
    const double Radius = 14;

    readonly Texts texts;
    readonly Look look;
    readonly bool light;
    readonly bool onScreen;
    readonly Border stripe = new Border { CornerRadius = new CornerRadius(Radius, 0, 0, Radius) };
    readonly Grid icon = new Grid { Width = 40, Height = 40 };
    readonly TextBlock header = new TextBlock { FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock age = new TextBlock { FontSize = 11.5, Margin = new Thickness(10, 0, 0, 0) };
    readonly TextBlock close = new TextBlock { Text = "×", FontSize = 16, Padding = new Thickness(6, 0, 0, 4), Margin = new Thickness(0, -5, 0, -4), Background = Brushes.Transparent, Visibility = Visibility.Collapsed, Cursor = Cursors.Arrow };
    readonly TextBlock clock = new TextBlock { Text = ClockSymbol, FontFamily = SymbolFont, FontSize = 13, Padding = new Thickness(10, 1, 5, 1), Background = Brushes.Transparent, Visibility = Visibility.Collapsed, Cursor = Cursors.Arrow };
    readonly StackPanel snoozeChoices = new StackPanel { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed, Cursor = Cursors.Arrow };
    readonly TextBlock title = new TextBlock { FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 2), TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock text = Lines(13, 18);
    readonly TextBlock code = Lines(12, 17);
    readonly TextBlock gray = Lines(13, 18);

    public CardView(Notice notice, Texts texts, Look look, bool light, bool onScreen)
    {
        this.texts = texts;
        this.look = look;
        this.light = light;
        this.onScreen = onScreen;
        Width = look.Width;
        MinHeight = look.MinimumHeight;
        TextElement.SetFontFamily(this, look.TextFont);
        code.FontFamily = CodeFont;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        var top = new DockPanel { LastChildFill = true, Background = Brushes.Transparent, MinHeight = 16 };
        DockPanel.SetDock(close, Dock.Right);
        DockPanel.SetDock(clock, Dock.Right);
        DockPanel.SetDock(age, Dock.Right);
        DockPanel.SetDock(snoozeChoices, Dock.Left);
        top.Children.Add(close);
        top.Children.Add(clock);
        top.Children.Add(age);
        top.Children.Add(snoozeChoices);
        top.Children.Add(header);

        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 13, 16, 13) };
        words.Children.Add(top);
        words.Children.Add(title);
        words.Children.Add(text);
        words.Children.Add(code);
        words.Children.Add(gray);

        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(look.IconColumn) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var iconBox = new Viewbox { Child = icon, Width = look.IconPixels, Height = look.IconPixels, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(iconBox, 1);
        Grid.SetColumn(words, 2);
        body.Children.Add(stripe);
        body.Children.Add(iconBox);
        body.Children.Add(words);

        CornerRadius = new CornerRadius(Radius);
        BorderThickness = new Thickness(look.Highlight == Highlight.Frame ? 3 : 1.2);
        if (look.Highlight == Highlight.Frame) stripe.Visibility = Visibility.Hidden;
        RenderOptions.SetClearTypeHint(body, ClearTypeHint.Enabled);
        Child = body;

        if (onScreen)
        {
            AddSnoozeChoices();
            Cursor = Cursors.Hand;
            MouseEnter += (sender, args) => Hover(true);
            MouseLeave += (sender, args) => Hover(false);
            clock.ToolTip = texts.Snooze;
            clock.MouseLeftButtonUp += (sender, args) =>
            {
                args.Handled = true;
                ShowSnoozeChoices(true);
            };
            top.MouseLeftButtonUp += (sender, args) => { if (snoozeChoices.Visibility == Visibility.Visible) args.Handled = true; };
            close.MouseLeftButtonUp += (sender, args) =>
            {
                args.Handled = true;
                if (Dismissed != null) Dismissed();
            };
        }
        else if (notice.FromVsCode)
        {
            Cursor = Cursors.Hand;
            Focusable = true;
            AutomationProperties.SetName(this, Word(notice.Kind) + ", " + notice.Title);
            KeyDown += (sender, args) => { if (args.Key == Key.Enter && Clicked != null) Clicked(); };
        }
        MouseLeftButtonUp += (sender, args) => { if (Clicked != null) Clicked(); };

        Display(notice);
    }

    public Notice Notice { get; private set; }

    public event Action Clicked;
    public event Action Dismissed;
    public event Action<int> Snoozed;

    public static double HeightOf(Notice notice, Texts texts, Look look)
    {
        var view = new CardView(notice, texts, look, false, false);
        view.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return view.DesiredSize.Height;
    }

    public void Refresh(DateTime now)
    {
        age.Text = Age.Since(Notice.Arrival, now, texts);
    }

    public void Display(Notice notice)
    {
        Notice = notice;
        var palette = Palette.Of(notice.Kind, look, light);
        Background = new SolidColorBrush(palette.Surface);
        BorderBrush = new SolidColorBrush(palette.Border);
        stripe.Background = new SolidColorBrush(palette.IconFill);
        title.Foreground = new SolidColorBrush(palette.Title);
        text.Foreground = new SolidColorBrush(palette.Detail);
        code.Foreground = new SolidColorBrush(palette.Code);
        var quiet = new SolidColorBrush(palette.Quiet);
        gray.Foreground = age.Foreground = close.Foreground = clock.Foreground = quiet;
        TextElement.SetForeground(snoozeChoices, new SolidColorBrush(palette.Title));
        icon.Children.Clear();
        DrawIcon(icon, notice.Kind, new SolidColorBrush(palette.IconFill), new SolidColorBrush(palette.IconInk));
        CallAttention(notice.Kind);

        header.Inlines.Clear();
        header.Inlines.Add(new Run(Word(notice.Kind)) { FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(palette.Word) });
        if (!string.IsNullOrEmpty(notice.Project)) header.Inlines.Add(new Run("   " + notice.Project) { Foreground = quiet });
        title.Text = notice.Title;
        var detail = notice.Detail ?? new Detail();
        var share = DetailLines.Share(look.Lines, detail);
        Fill(text, detail.Text, share.Text);
        Fill(code, detail.Code, share.Code);
        Fill(gray, detail.Gray, share.Gray);
        ShowSnoozeChoices(false);
        Refresh(DateTime.Now);
    }

    void CallAttention(NoticeKind kind)
    {
        if (!onScreen) return;
        var pulses = kind != NoticeKind.Done;
        if (look.Highlight == Highlight.Frame && pulses) BorderBrush.BeginAnimation(Brush.OpacityProperty, Pulse(0.25, 1));
        if (!look.Glow) return;
        var glow = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 0, Opacity = 0.55, Color = Palette.Accent(kind) };
        if (pulses) glow.BeginAnimation(DropShadowEffect.OpacityProperty, Pulse(0.25, 0.95));
        Effect = glow;
    }

    static DoubleAnimation Pulse(double from, double to)
    {
        return new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
    }

    void AddSnoozeChoices()
    {
        snoozeChoices.Children.Add(new TextBlock { Text = ClockSymbol, FontFamily = SymbolFont, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
        foreach (var minutes in SnoozeMinutes)
        {
            var chosen = minutes;
            var idle = new SolidColorBrush(Color.FromArgb(0x30, 0x80, 0x88, 0x94));
            var choice = new Border { Child = new TextBlock { Text = minutes.ToString(), FontSize = 11.5, FontWeight = FontWeights.SemiBold }, Background = idle, CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 0, 8, 0), Margin = new Thickness(3, -2, 0, -2), Cursor = Cursors.Hand };
            choice.MouseEnter += (sender, args) => choice.Background = new SolidColorBrush(Color.FromArgb(0x70, 0x80, 0x88, 0x94));
            choice.MouseLeave += (sender, args) => choice.Background = idle;
            choice.MouseLeftButtonUp += (sender, args) =>
            {
                args.Handled = true;
                if (Snoozed != null) Snoozed(chosen);
            };
            snoozeChoices.Children.Add(choice);
        }
        snoozeChoices.Children.Add(new TextBlock { Text = "min", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });
    }

    public void Hover(bool inside)
    {
        close.Visibility = clock.Visibility = inside ? Visibility.Visible : Visibility.Collapsed;
        age.Visibility = inside ? Visibility.Collapsed : Visibility.Visible;
        if (!inside) ShowSnoozeChoices(false);
    }

    public void ShowSnoozeChoices(bool shown)
    {
        snoozeChoices.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        header.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
        if (shown) clock.Visibility = Visibility.Collapsed;
    }

    string Word(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Permission: return texts.PermissionWord;
            case NoticeKind.Question: return texts.QuestionWord;
            default: return texts.DoneWord;
        }
    }

    static void DrawIcon(Grid holder, NoticeKind kind, Brush fill, Brush ink)
    {
        if (kind == NoticeKind.Permission)
        {
            holder.Children.Add(new Path { Data = Geometry.Parse("M 20,2 Q 22,2 23.5,4.6 L 38.6,32.4 Q 40,35.5 36.6,36 L 3.4,36 Q 0,35.5 1.4,32.4 L 16.5,4.6 Q 18,2 20,2 Z"), Fill = fill });
            holder.Children.Add(new TextBlock { Text = "!", FontSize = 22, FontWeight = FontWeights.Black, Foreground = ink, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 7, 0, 0) });
        }
        else if (kind == NoticeKind.Question)
        {
            holder.Children.Add(new Ellipse { Fill = fill });
            holder.Children.Add(new TextBlock { Text = "?", FontSize = 24, FontWeight = FontWeights.Black, Foreground = ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 2) });
        }
        else
        {
            holder.Children.Add(new Ellipse { Fill = fill });
            holder.Children.Add(new Path { Data = Geometry.Parse("M 11,20.5 L 17.5,27 L 29.5,14"), Stroke = ink, StrokeThickness = 4.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
        }
    }

    static TextBlock Lines(double size, double lineHeight)
    {
        return new TextBlock
        {
            FontSize = size,
            LineHeight = lineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
    }

    static void Fill(TextBlock block, string value, int lines)
    {
        if (string.IsNullOrEmpty(value) || lines <= 0)
        {
            block.Visibility = Visibility.Collapsed;
            return;
        }
        block.Visibility = Visibility.Visible;
        block.Text = value;
        block.TextWrapping = lines == 1 ? TextWrapping.NoWrap : TextWrapping.Wrap;
        block.MaxHeight = lines * block.LineHeight + 1;
    }
}
