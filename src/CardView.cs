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
    const double SubagentIndent = 30;
    const double ConnectorLeft = 9;
    const double ConnectorGap = 4;
    const double ConnectorLine = 2.5;
    const double ConnectorBend = 8;
    const double OverlapAtFractionalScales = 1.5;
    const double StripeWidth = 7;
    const double RightMargin = 16;
    const double ExpiryBarHeight = 3;
    const byte TrackAlpha = 0x38;

    readonly Texts texts;
    readonly Look look;
    readonly bool light;
    readonly bool onScreen;
    readonly Border stripe = new Border { CornerRadius = new CornerRadius(Radius, 0, 0, Radius) };
    readonly Grid icon = new Grid { Width = 40, Height = 40 };
    readonly TextBlock header = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock age = new TextBlock { Margin = new Thickness(10, 0, 0, 0) };
    readonly TextBlock close = new TextBlock { Text = "×", Background = Brushes.Transparent, Visibility = Visibility.Collapsed, Cursor = Cursors.Arrow };
    readonly TextBlock clock = new TextBlock { Text = ClockSymbol, FontFamily = SymbolFont, Padding = new Thickness(6), Background = Brushes.Transparent, VerticalAlignment = VerticalAlignment.Center };
    readonly StackPanel snoozeChoices = new StackPanel { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed, Margin = new Thickness(4, 0, 0, 0) };
    readonly Border snooze = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 6, 5), Visibility = Visibility.Collapsed, Cursor = Cursors.Arrow };
    readonly Border expiryTrack = new Border { CornerRadius = new CornerRadius(ExpiryBarHeight / 2) };
    readonly Border expiryBar = new Border { CornerRadius = new CornerRadius(ExpiryBarHeight / 2) };
    readonly ScaleTransform timeLeft = new ScaleTransform();
    readonly Grid expiry = new Grid { Height = ExpiryBarHeight, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    readonly Border elbow = new Border { BorderThickness = new Thickness(ConnectorLine, 0, 0, ConnectorLine), CornerRadius = new CornerRadius(0, 0, 0, ConnectorBend) };
    readonly Border trunk = new Border { Width = ConnectorLine, HorizontalAlignment = HorizontalAlignment.Left };
    readonly TextBlock title = new TextBlock { FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock text;
    readonly TextBlock code;
    readonly TextBlock gray;

    public CardView(Notice notice, Texts texts, Look look, bool light, bool onScreen)
    {
        this.texts = texts;
        this.look = look;
        this.light = light;
        this.onScreen = onScreen;
        header.FontSize = age.FontSize = look.Scaled(11.5);
        close.FontSize = title.FontSize = look.Scaled(16);
        clock.FontSize = look.Scaled(14);
        close.Padding = new Thickness(6, 0, 0, look.Scaled(4));
        close.Margin = new Thickness(0, look.Scaled(-5), 0, look.Scaled(-4));
        title.Margin = new Thickness(0, look.Scaled(3), 0, look.Scaled(2));
        text = Lines(look.Scaled(13), look.Scaled(18));
        code = Lines(look.Scaled(12), look.Scaled(17));
        gray = Lines(look.Scaled(13), look.Scaled(18));
        Width = look.Width - IndentOf(notice);
        MinHeight = look.MinimumHeight;
        TextElement.SetFontFamily(this, look.TextFont);
        code.FontFamily = CodeFont;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        var top = new DockPanel { LastChildFill = true, MinHeight = look.Scaled(16) };
        DockPanel.SetDock(close, Dock.Right);
        DockPanel.SetDock(age, Dock.Right);
        top.Children.Add(close);
        top.Children.Add(age);
        top.Children.Add(header);

        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 13, RightMargin, 13) };
        words.Children.Add(top);
        words.Children.Add(title);
        words.Children.Add(text);
        words.Children.Add(code);
        words.Children.Add(gray);

        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(StripeWidth) });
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
        expiryBar.RenderTransform = timeLeft;
        expiry.Margin = new Thickness(StripeWidth + look.IconColumn, 0, RightMargin, 6);
        expiry.Children.Add(expiryTrack);
        expiry.Children.Add(expiryBar);
        var layers = new Grid();
        layers.Children.Add(body);
        layers.Children.Add(expiry);
        layers.Children.Add(snooze);
        if (notice.Kind == NoticeKind.Subagent)
        {
            var connector = new Grid { Width = SubagentIndent, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-SubagentIndent - BorderThickness.Left, 0, 0, 0), IsHitTestVisible = false };
            connector.RowDefinitions.Add(new RowDefinition());
            connector.RowDefinitions.Add(new RowDefinition());
            Grid.SetRow(trunk, 1);
            connector.Children.Add(elbow);
            connector.Children.Add(trunk);
            layers.Children.Add(connector);
            Connect(new Connector(), 0);
        }
        RenderOptions.SetClearTypeHint(layers, ClearTypeHint.Enabled);
        Child = layers;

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
                ShowSnoozeChoices(snoozeChoices.Visibility != Visibility.Visible);
            };
            snooze.MouseLeftButtonUp += (sender, args) => args.Handled = true;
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
    public event Action RanOut;

    public static double IndentOf(Notice notice)
    {
        return notice.Kind == NoticeKind.Subagent ? SubagentIndent : 0;
    }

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

    public void Connect(Connector to, double spacing)
    {
        elbow.Margin = new Thickness(ConnectorLeft, to.Above ? -spacing - BorderThickness.Top : 0, ConnectorGap, 0);
        trunk.Margin = new Thickness(ConnectorLeft, -ConnectorBend - ConnectorLine, 0, -BorderThickness.Bottom - OverlapAtFractionalScales);
        trunk.Visibility = to.Below ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ShowExpiry(Expiry count, DateTime now)
    {
        var left = count.Left(now);
        expiry.Visibility = left == null ? Visibility.Collapsed : Visibility.Visible;
        if (left == null) return;
        var share = count.ShareLeft(now);
        timeLeft.ScaleX = share;
        DoubleAnimation shrinking = null;
        if (count.Counting)
        {
            var pixelsPerSecond = look.Width / count.Limit.Value.TotalSeconds;
            shrinking = Motion.Frugal(new DoubleAnimation(share, 0, left.Value), pixelsPerSecond);
            shrinking.Completed += (sender, args) => { if (RanOut != null) RanOut(); };
        }
        timeLeft.BeginAnimation(ScaleTransform.ScaleXProperty, shrinking);
    }

    public void Display(Notice notice)
    {
        Notice = notice;
        var palette = Palette.Of(notice.Kind, look, light);
        Background = new SolidColorBrush(palette.Surface);
        BorderBrush = new SolidColorBrush(palette.Border);
        elbow.BorderBrush = trunk.Background = new SolidColorBrush(Palette.Accent(notice.Kind));
        stripe.Background = expiryBar.Background = new SolidColorBrush(palette.IconFill);
        expiryTrack.Background = new SolidColorBrush(Color.FromArgb(TrackAlpha, palette.IconFill.R, palette.IconFill.G, palette.IconFill.B));
        title.Foreground = new SolidColorBrush(palette.Title);
        text.Foreground = new SolidColorBrush(palette.Detail);
        code.Foreground = new SolidColorBrush(palette.Code);
        var quiet = new SolidColorBrush(palette.Quiet);
        gray.Foreground = age.Foreground = close.Foreground = clock.Foreground = quiet;
        TextElement.SetForeground(snoozeChoices, new SolidColorBrush(palette.Title));
        snooze.Background = Background;
        icon.Children.Clear();
        DrawIcon(icon, notice.Kind, new SolidColorBrush(palette.IconFill), new SolidColorBrush(palette.IconInk));
        CallAttention(notice);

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

    void CallAttention(Notice notice)
    {
        if (!onScreen) return;
        if (look.Highlight == Highlight.Frame && notice.Pending) BorderBrush.BeginAnimation(Brush.OpacityProperty, Pulse(0.25, 1));
        if (!look.Glow) return;
        var glow = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 0, Opacity = 0.55, Color = Palette.Accent(notice.Kind) };
        if (notice.Pending) glow.BeginAnimation(DropShadowEffect.OpacityProperty, Pulse(0.25, 0.95));
        Effect = glow;
    }

    static DoubleAnimation Pulse(double from, double to)
    {
        return Motion.Frugal(new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
    }

    void AddSnoozeChoices()
    {
        foreach (var minutes in SnoozeMinutes)
        {
            var chosen = minutes;
            var idle = new SolidColorBrush(Color.FromArgb(0x30, 0x80, 0x88, 0x94));
            var choice = new Border { Child = new TextBlock { Text = minutes.ToString(), FontSize = look.Scaled(11.5), FontWeight = FontWeights.SemiBold }, Background = idle, CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 1, 8, 2), Margin = new Thickness(3, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
            choice.MouseEnter += (sender, args) => choice.Background = new SolidColorBrush(Color.FromArgb(0x70, 0x80, 0x88, 0x94));
            choice.MouseLeave += (sender, args) => choice.Background = idle;
            choice.MouseLeftButtonUp += (sender, args) =>
            {
                args.Handled = true;
                if (Snoozed != null) Snoozed(chosen);
            };
            snoozeChoices.Children.Add(choice);
        }
        snoozeChoices.Children.Add(new TextBlock { Text = "min", FontSize = look.Scaled(11.5), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(snoozeChoices);
        row.Children.Add(clock);
        snooze.Child = row;
    }

    public void Hover(bool inside)
    {
        close.Visibility = snooze.Visibility = inside ? Visibility.Visible : Visibility.Collapsed;
        age.Visibility = inside ? Visibility.Collapsed : Visibility.Visible;
        if (!inside) ShowSnoozeChoices(false);
    }

    public void ShowSnoozeChoices(bool shown)
    {
        snoozeChoices.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        snooze.BorderBrush = shown ? age.Foreground : Brushes.Transparent;
    }

    string Word(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Permission: return texts.PermissionWord;
            case NoticeKind.Question: return texts.QuestionWord;
            case NoticeKind.Subagent: return texts.SubagentWord;
            default: return texts.DoneWord;
        }
    }

    internal static void DrawIcon(Grid holder, NoticeKind kind, Brush fill, Brush ink)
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
        else if (kind == NoticeKind.Subagent)
        {
            holder.Children.Add(new Path { Data = Geometry.Parse("M 20,9 L 20,4"), Stroke = fill, StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            holder.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = fill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top });
            holder.Children.Add(new Rectangle { RadiusX = 8, RadiusY = 8, Fill = fill, Margin = new Thickness(3, 9, 3, 3) });
            holder.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = ink, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10, 17, 0, 0) });
            holder.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = ink, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(24, 17, 0, 0) });
            holder.Children.Add(new Path { Data = Geometry.Parse("M 14,29.5 L 26,29.5"), Stroke = ink, StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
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
