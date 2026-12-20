using System;
using System.Collections.Generic;
using File = System.IO.File;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

public sealed class AlertLook
{
    public string Word;
    public Color Accent;
    public Color Ink;
    public string Sound;
    public bool Pulses;
}

public sealed class CardWindow : Window
{
    const double CardWidth = 384;
    const double CardHeight = 118;
    const double Gutter = 18;
    const double Shadow = 24;

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    readonly Action<CardWindow> onGone;
    readonly TranslateTransform slide = new TranslateTransform(CardWidth + Shadow * 2, 0);
    readonly Border card;
    public int Slot;

    public CardWindow(AlertLook look, string project, string message, Action<CardWindow> gone)
    {
        onGone = gone;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        Width = CardWidth + Shadow * 2;
        Height = CardHeight + Shadow * 2;
        SourceInitialized += (sender, args) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x08000000 | 0x80);
        };

        var glow = new DropShadowEffect { Color = look.Accent, BlurRadius = 26, ShadowDepth = 0, Opacity = 0.55 };
        card = new Border
        {
            Width = CardWidth,
            Height = CardHeight,
            Margin = new Thickness(Shadow),
            CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromArgb(0xF5, 0x0F, 0x12, 0x16)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x99, look.Accent.R, look.Accent.G, look.Accent.B)),
            BorderThickness = new Thickness(1.2),
            Effect = glow,
            RenderTransform = slide,
            Opacity = 0,
            Cursor = System.Windows.Input.Cursors.Hand,
            ClipToBounds = false,
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var stripe = new Border { Background = new SolidColorBrush(look.Accent), CornerRadius = new CornerRadius(14, 0, 0, 14) };
        Grid.SetColumn(stripe, 0);
        grid.Children.Add(stripe);

        var icon = BuildIcon(look);
        Grid.SetColumn(icon, 1);
        grid.Children.Add(icon);

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0) };
        var header = new DockPanel { LastChildFill = true };
        var when = new TextBlock { Text = "agora", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80)) };
        DockPanel.SetDock(when, Dock.Right);
        header.Children.Add(when);
        header.Children.Add(new TextBlock
        {
            Text = look.Word,
            FontSize = 11.5,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(look.Accent),
        });
        text.Children.Add(header);
        text.Children.Add(new TextBlock
        {
            Text = project,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB)),
            Margin = new Thickness(0, 3, 0, 2),
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        text.Children.Add(new TextBlock
        {
            Text = message,
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA8, 0xB3)),
            TextWrapping = TextWrapping.Wrap,
            MaxHeight = 38,
            TextTrimming = TextTrimming.WordEllipsis,
        });
        Grid.SetColumn(text, 2);
        grid.Children.Add(text);

        card.Child = grid;
        Content = card;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        card.MouseLeftButtonUp += (sender, args) => Dismiss();

        if (look.Pulses)
        {
            var pulse = new DoubleAnimation(0.25, 0.95, TimeSpan.FromMilliseconds(700))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            glow.BeginAnimation(DropShadowEffect.OpacityProperty, pulse);
        }
    }

    static FrameworkElement BuildIcon(AlertLook look)
    {
        var holder = new Grid { Width = 40, Height = 40, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var fill = new SolidColorBrush(look.Accent);
        var ink = new SolidColorBrush(look.Ink);
        if (look.Word == "PERMISSÃO")
        {
            holder.Children.Add(new Path
            {
                Data = Geometry.Parse("M 20,2 Q 22,2 23.5,4.6 L 38.6,32.4 Q 40,35.5 36.6,36 L 3.4,36 Q 0,35.5 1.4,32.4 L 16.5,4.6 Q 18,2 20,2 Z"),
                Fill = fill,
            });
            holder.Children.Add(new TextBlock { Text = "!", FontSize = 22, FontWeight = FontWeights.Black, Foreground = ink, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 7, 0, 0) });
        }
        else if (look.Word == "PERGUNTA")
        {
            holder.Children.Add(new Ellipse { Fill = fill });
            holder.Children.Add(new TextBlock { Text = "?", FontSize = 24, FontWeight = FontWeights.Black, Foreground = ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 2) });
        }
        else
        {
            holder.Children.Add(new Ellipse { Fill = fill });
            holder.Children.Add(new Path
            {
                Data = Geometry.Parse("M 11,20.5 L 17.5,27 L 29.5,14"),
                Stroke = ink,
                StrokeThickness = 4.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
            });
        }
        return holder;
    }

    public void PlaceAt(int slot, bool animate)
    {
        Slot = slot;
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - Gutter + Shadow;
        var top = area.Bottom - Gutter + Shadow - Height - slot * (CardHeight + 10);
        if (!animate) { Top = top; return; }
        BeginAnimation(TopProperty, new DoubleAnimation(Top, top, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    public void Enter()
    {
        Show();
        slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(520)) { EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut } });
        card.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(260)));
    }

    bool leaving;
    public void Dismiss()
    {
        if (leaving) return;
        leaving = true;
        var exit = new DoubleAnimation(CardWidth + Shadow * 2, TimeSpan.FromMilliseconds(300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
        exit.Completed += (sender, args) => { Close(); onGone(this); };
        slide.BeginAnimation(TranslateTransform.XProperty, exit);
        card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(300)));
    }
}

public static class Program
{
    static readonly List<CardWindow> stack = new List<CardWindow>();
    static string soundFolder;

    [STAThread]
    public static void Main(string[] args)
    {
        soundFolder = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        var permission = new AlertLook { Word = "PERMISSÃO", Accent = Color.FromRgb(0xFA, 0xCC, 0x15), Ink = Color.FromRgb(0x1F, 0x19, 0x00), Sound = "knock", Pulses = true };
        var question = new AlertLook { Word = "PERGUNTA", Accent = Color.FromRgb(0xF9, 0x73, 0x16), Ink = Color.FromRgb(0x22, 0x0D, 0x02), Sound = "chime", Pulses = true };
        var done = new AlertLook { Word = "CONCLUÍDO", Accent = Color.FromRgb(0x22, 0xC5, 0x5E), Ink = Color.FromRgb(0x06, 0x18, 0x0C), Sound = "ping", Pulses = false };

        var script = new List<Tuple<double, AlertLook, string, string>>
        {
            Tuple.Create(0.4, permission, "demo", "Quer rodar: npm test"),
            Tuple.Create(2.4, question, "shop", "Qual banco usar no relatório: produção ou réplica?"),
            Tuple.Create(4.4, done, "api", "Terminou: paginação em /orders e documentação atualizada."),
        };
        foreach (var step in script)
        {
            var item = step;
            After(item.Item1, () => Raise(item.Item2, item.Item3, item.Item4));
        }
        After(90, () => app.Shutdown());
        app.Run();
    }

    static void After(double seconds, Action action)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        timer.Tick += (sender, args) => { timer.Stop(); action(); };
        timer.Start();
    }

    static void Raise(AlertLook look, string project, string message)
    {
        foreach (var existing in stack) existing.PlaceAt(existing.Slot + 1, true);
        var window = new CardWindow(look, project, message, Gone);
        stack.Add(window);
        window.PlaceAt(0, false);
        window.Enter();
        var wav = System.IO.Path.Combine(soundFolder, look.Sound + ".wav");
        if (File.Exists(wav)) new SoundPlayer(wav).Play();
        if (!look.Pulses) After(14, window.Dismiss);
    }

    static void Gone(CardWindow window)
    {
        var slot = window.Slot;
        stack.Remove(window);
        foreach (var other in stack) if (other.Slot > slot) other.PlaceAt(other.Slot - 1, true);
        if (stack.Count == 0) After(0.4, () => Application.Current.Shutdown());
    }
}
