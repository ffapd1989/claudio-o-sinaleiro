using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shell;

public sealed class TitleBar
{
    public const double Height = 32;
    const double ResizeEdge = 6;
    const double BeyondTheScreenWhenMaximized = 8;
    const int CornerPreference = 33;
    const int RoundCorners = 2;
    const string MinimizeSymbol = "\uE921";
    const string MaximizeSymbol = "\uE922";
    const string RestoreSymbol = "\uE923";
    const string CloseSymbol = "\uE8BB";
    const string OwnHover = "{DynamicResource Hover}";
    const string CloseHover = "#C42B1C";
    const string WhiteOverRed = "<Setter Property='Foreground' Value='White'/>";
    const string ButtonStyle =
        "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>" +
        "<Setter Property='Width' Value='46'/><Setter Property='Background' Value='Transparent'/><Setter Property='Foreground' Value='{{DynamicResource Ink}}'/>" +
        "<Setter Property='FontFamily' Value='Segoe Fluent Icons, Segoe MDL2 Assets'/><Setter Property='FontSize' Value='10'/><Setter Property='IsTabStop' Value='False'/>" +
        "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Background='{{TemplateBinding Background}}'>" +
        "<ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></ControlTemplate></Setter.Value></Setter>" +
        "<Style.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Background' Value='{0}'/>{1}</Trigger></Style.Triggers></Style>";

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);

    readonly Window window;
    readonly bool resizes;
    FrameworkElement whole;
    Button size;
    Texts texts;

    public TitleBar(Window window)
    {
        this.window = window;
        resizes = window.ResizeMode == ResizeMode.CanResize || window.ResizeMode == ResizeMode.CanResizeWithGrip;
        WindowChrome.SetWindowChrome(window, new WindowChrome { CaptionHeight = Height, GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), ResizeBorderThickness = new Thickness(resizes ? ResizeEdge : 0), UseAeroCaptionButtons = false });
        window.SourceInitialized += (sender, args) =>
        {
            var round = RoundCorners;
            DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, CornerPreference, ref round, sizeof(int));
        };
        window.StateChanged += (sender, args) => FollowTheState();
    }

    public FrameworkElement Over(UIElement content, Texts current)
    {
        texts = current;
        var strip = new DockPanel { Height = Height };
        Add(strip, CloseSymbol, texts.WindowClose, CloseHover, WhiteOverRed, () => SystemCommands.CloseWindow(window));
        size = !resizes ? null : Add(strip, MaximizeSymbol, texts.WindowMaximize, OwnHover, "", () =>
        {
            if (window.WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(window);
            else SystemCommands.MaximizeWindow(window);
        });
        if (window.ResizeMode != ResizeMode.NoResize) Add(strip, MinimizeSymbol, texts.WindowMinimize, OwnHover, "", () => SystemCommands.MinimizeWindow(window));
        var picture = new Image { Source = SettingsWindow.LargestIcon(), Width = 16, Height = 16, Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
        var name = new TextBlock { Text = Texts.Name, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
        name.SetResourceReference(TextBlock.ForegroundProperty, SettingsTheme.QuietInk);
        strip.Children.Add(picture);
        strip.Children.Add(name);
        var all = new DockPanel();
        DockPanel.SetDock(strip, Dock.Top);
        all.Children.Add(strip);
        all.Children.Add(content);
        whole = all;
        FollowTheState();
        return all;
    }

    static Button Add(DockPanel strip, string symbol, string name, string hover, string more, Action clicked)
    {
        var button = new Button { Content = symbol, ToolTip = name, Style = (Style)XamlReader.Parse(string.Format(ButtonStyle, hover, more)) };
        AutomationProperties.SetName(button, name);
        WindowChrome.SetIsHitTestVisibleInChrome(button, true);
        button.Click += (sender, args) => clicked();
        DockPanel.SetDock(button, Dock.Right);
        strip.Children.Add(button);
        return button;
    }

    void FollowTheState()
    {
        if (whole == null) return;
        var maximized = window.WindowState == WindowState.Maximized;
        whole.Margin = new Thickness(maximized ? BeyondTheScreenWhenMaximized : 0);
        if (size == null) return;
        size.Content = maximized ? RestoreSymbol : MaximizeSymbol;
        size.ToolTip = maximized ? texts.WindowRestore : texts.WindowMaximize;
        AutomationProperties.SetName(size, (string)size.ToolTip);
    }
}
