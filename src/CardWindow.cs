using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

public sealed class CardWindow : Window
{
    public const double CardWidth = 384;
    public const double Shadow = 24;
    const double SlideDistance = CardWidth + Shadow * 2;
    const int ExtendedStyle = -20;
    const int NoActivate = 0x08000000;
    const int ToolWindow = 0x80;

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr handle, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr handle, int index, int value);

    static readonly Brush Background90 = new SolidColorBrush(Color.FromArgb(0xF5, 0x0F, 0x12, 0x16));
    static readonly Brush TitleInk = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB));
    static readonly Brush DetailInk = new SolidColorBrush(Color.FromRgb(0xA1, 0xA8, 0xB3));
    static readonly Brush CodeInk = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
    static readonly Brush QuietInk = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80));
    static readonly FontFamily TextFont = new FontFamily("Segoe UI Variable Text, Segoe UI");
    static readonly FontFamily CodeFont = new FontFamily("Cascadia Mono, Consolas");

    readonly Texts texts;
    readonly TranslateTransform slide = new TranslateTransform(SlideDistance, 0);
    readonly Border card;
    readonly DropShadowEffect glow = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 0, Opacity = 0.55 };
    readonly Border stripe = new Border { CornerRadius = new CornerRadius(14, 0, 0, 14) };
    readonly Grid icon = new Grid { Width = 40, Height = 40, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock header = new TextBlock { FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock age = new TextBlock { FontSize = 11.5, Foreground = QuietInk, Margin = new Thickness(10, 0, 0, 0) };
    readonly TextBlock close = new TextBlock { Text = "×", FontSize = 16, Foreground = QuietInk, Margin = new Thickness(10, -5, 0, 0), Visibility = Visibility.Collapsed, Cursor = Cursors.Arrow };
    readonly TextBlock title = new TextBlock { FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = TitleInk, Margin = new Thickness(0, 3, 0, 2), TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock text = Lines(DetailInk, TextFont, 13, 18);
    readonly TextBlock code = Lines(CodeInk, CodeFont, 12, 17);
    readonly TextBlock gray = Lines(QuietInk, TextFont, 13, 18);
    bool leaving;

    public CardWindow(Notice notice, Texts texts)
    {
        this.texts = texts;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.Height;
        Width = CardWidth + Shadow * 2;
        FontFamily = TextFont;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        SourceInitialized += (sender, args) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, ExtendedStyle, GetWindowLong(handle, ExtendedStyle) | NoActivate | ToolWindow);
        };

        var top = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(close, Dock.Right);
        DockPanel.SetDock(age, Dock.Right);
        top.Children.Add(close);
        top.Children.Add(age);
        top.Children.Add(header);

        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 13, 16, 13) };
        words.Children.Add(top);
        words.Children.Add(title);
        words.Children.Add(text);
        words.Children.Add(code);
        words.Children.Add(gray);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(stripe, 0);
        Grid.SetColumn(icon, 1);
        Grid.SetColumn(words, 2);
        grid.Children.Add(stripe);
        grid.Children.Add(icon);
        grid.Children.Add(words);

        card = new Border
        {
            Width = CardWidth,
            Margin = new Thickness(Shadow),
            CornerRadius = new CornerRadius(14),
            Background = Background90,
            BorderThickness = new Thickness(1.2),
            Effect = glow,
            RenderTransform = slide,
            Opacity = 0,
            Cursor = Cursors.Hand,
            Child = grid,
        };
        Content = card;

        card.MouseEnter += (sender, args) => { close.Visibility = Visibility.Visible; age.Visibility = Visibility.Collapsed; Raise(MouseInside, true); };
        card.MouseLeave += (sender, args) => { close.Visibility = Visibility.Collapsed; age.Visibility = Visibility.Visible; Raise(MouseInside, false); };
        close.MouseLeftButtonUp += (sender, args) => { args.Handled = true; if (Dismissed != null && !leaving) Dismissed(this); };
        card.MouseLeftButtonUp += (sender, args) => { if (Clicked != null && !leaving) Clicked(this); };

        Display(notice);
    }

    public Notice Notice { get; private set; }

    public event Action<CardWindow> Clicked;
    public event Action<CardWindow> Dismissed;
    public event Action<CardWindow, bool> MouseInside;

    public double CardHeight { get { return card.ActualHeight; } }

    public void Update(Notice notice)
    {
        Display(notice);
    }

    public void Refresh(DateTime now)
    {
        age.Text = Age.Since(Notice.Arrival, now, texts);
    }

    public void MoveTo(double left, double top, bool animate)
    {
        Left = left;
        if (!animate || !IsVisible)
        {
            BeginAnimation(TopProperty, null);
            Top = top;
            return;
        }
        BeginAnimation(TopProperty, new DoubleAnimation(Top, top, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    public void Enter()
    {
        slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(SlideDistance, 0, TimeSpan.FromMilliseconds(520)) { EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut } });
        card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)));
    }

    public void Leave(Action then)
    {
        if (leaving) return;
        leaving = true;
        var exit = new DoubleAnimation(SlideDistance, TimeSpan.FromMilliseconds(300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
        exit.Completed += (sender, args) =>
        {
            Close();
            if (then != null) then();
        };
        slide.BeginAnimation(TranslateTransform.XProperty, exit);
        card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(300)));
    }

    void Display(Notice notice)
    {
        var kindChanged = Notice == null || Notice.Kind != notice.Kind;
        Notice = notice;
        var accent = Accent(notice.Kind);
        if (kindChanged)
        {
            stripe.Background = new SolidColorBrush(accent);
            card.BorderBrush = new SolidColorBrush(Color.FromArgb(0x99, accent.R, accent.G, accent.B));
            glow.Color = accent;
            icon.Children.Clear();
            DrawIcon(icon, notice.Kind, accent);
            if (notice.Kind == NoticeKind.Done) glow.BeginAnimation(DropShadowEffect.OpacityProperty, null);
            else glow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0.25, 0.95, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
        }
        header.Inlines.Clear();
        header.Inlines.Add(new Run(Word(notice.Kind)) { FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(accent) });
        if (!string.IsNullOrEmpty(notice.Project)) header.Inlines.Add(new Run("   " + notice.Project) { Foreground = QuietInk });
        title.Text = notice.Title;
        var detail = notice.Detail ?? new Detail();
        var codeLines = detail.Code == null ? 0 : (detail.Text == null && detail.Gray == null ? 3 : 2);
        var grayLines = detail.Gray == null ? 0 : 1;
        Fill(text, detail.Text, 3 - codeLines - grayLines);
        Fill(code, detail.Code, codeLines);
        Fill(gray, detail.Gray, grayLines);
        Refresh(DateTime.Now);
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

    static Color Accent(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Permission: return Color.FromRgb(0xFA, 0xCC, 0x15);
            case NoticeKind.Question: return Color.FromRgb(0xF9, 0x73, 0x16);
            default: return Color.FromRgb(0x22, 0xC5, 0x5E);
        }
    }

    static Color Ink(NoticeKind kind)
    {
        switch (kind)
        {
            case NoticeKind.Permission: return Color.FromRgb(0x1F, 0x19, 0x00);
            case NoticeKind.Question: return Color.FromRgb(0x22, 0x0D, 0x02);
            default: return Color.FromRgb(0x06, 0x18, 0x0C);
        }
    }

    static void DrawIcon(Grid holder, NoticeKind kind, Color accent)
    {
        var fill = new SolidColorBrush(accent);
        var ink = new SolidColorBrush(Ink(kind));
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

    static TextBlock Lines(Brush ink, FontFamily font, double size, double lineHeight)
    {
        return new TextBlock
        {
            Foreground = ink,
            FontFamily = font,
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

    void Raise(Action<CardWindow, bool> handler, bool inside)
    {
        if (handler != null) handler(this, inside);
    }
}
