using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

public sealed class CardWindow : Window
{
    public const double Shadow = 24;
    const int ExtendedStyle = -20;
    const int NoActivate = 0x08000000;
    const int ToolWindow = 0x80;

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr handle, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr handle, int index, int value);

    readonly Texts texts;
    readonly TranslateTransform slide = new TranslateTransform();
    CardView view;
    bool leaving;

    public CardWindow(Notice notice, Texts texts, Look look, bool light)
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
        SourceInitialized += (sender, args) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, ExtendedStyle, GetWindowLong(handle, ExtendedStyle) | NoActivate | ToolWindow);
        };
        Restyle(notice, look, light);
        slide.X = Width;
        view.Opacity = 0;
    }

    public Notice Notice { get { return view.Notice; } }

    public event Action<CardWindow> Clicked;
    public event Action<CardWindow> Dismissed;
    public event Action<CardWindow, int> Snoozed;
    public event Action<CardWindow, bool> MouseInside;
    public event Action RanOut;

    public double CardHeight { get { return view.ActualHeight; } }

    public void Restyle(Look look, bool light)
    {
        Restyle(Notice, look, light);
    }

    void Restyle(Notice notice, Look look, bool light)
    {
        view = new CardView(notice, texts, look, light, true) { Margin = new Thickness(Shadow + CardView.IndentOf(notice), Shadow, Shadow, Shadow), RenderTransform = slide };
        view.Clicked += () => { if (Clicked != null && !leaving) Clicked(this); };
        view.Dismissed += () => { if (Dismissed != null && !leaving) Dismissed(this); };
        view.Snoozed += minutes => { if (Snoozed != null && !leaving) Snoozed(this, minutes); };
        view.RanOut += () => { if (RanOut != null && !leaving) RanOut(); };
        view.MouseEnter += (sender, args) => { if (MouseInside != null) MouseInside(this, true); };
        view.MouseLeave += (sender, args) => { if (MouseInside != null) MouseInside(this, false); };
        Width = look.Width + Shadow * 2;
        Content = view;
    }

    public void Update(Notice notice)
    {
        view.Display(notice);
    }

    public void Connect(Connector to, double spacing)
    {
        view.Connect(to, spacing);
    }

    public void ShowExpiry(Expiry count, DateTime now)
    {
        view.ShowExpiry(count, now);
    }

    public void Refresh(DateTime now)
    {
        view.Refresh(now);
    }

    public void MoveTo(double left, double top, bool animate)
    {
        Left = left;
        if (!animate || !IsVisible)
        {
            BeginAnimation(TopProperty, null);
            Top = top;
        }
        else BeginAnimation(TopProperty, new DoubleAnimation(Top, top, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    public void Enter()
    {
        slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(Width, 0, TimeSpan.FromMilliseconds(520)) { EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut } });
        view.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)));
    }

    public void Leave()
    {
        if (leaving) return;
        leaving = true;
        var exit = new DoubleAnimation(Width, TimeSpan.FromMilliseconds(300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
        exit.Completed += (sender, args) => Close();
        slide.BeginAnimation(TranslateTransform.XProperty, exit);
        view.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(300)));
    }
}
