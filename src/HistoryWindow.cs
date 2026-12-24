using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

public sealed class HistoryWindow : Window
{
    const double Gutter = 18;
    const double Inset = 12;
    const double ScrollBarRoom = 8;
    const double ShareOfTheScreen = 0.7;
    const string ThinScrollBar =
        "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>" +
        "<Setter Property='Width' Value='6'/><Setter Property='MinWidth' Value='6'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>" +
        "<Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>" +
        "<Border CornerRadius='3' Background='#80808894'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track>" +
        "</ControlTemplate></Setter.Value></Setter></Style>";

    readonly Func<double> widthBesideCards;
    bool closing;

    public HistoryWindow(IList<Notice> newestFirst, Texts texts, Look look, Func<double> widthBesideCards, Action<Notice> onClick)
    {
        this.widthBesideCards = widthBesideCards;
        var light = look.IsLight();
        Title = texts.MenuHistory;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = look.TextFont;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        var ink = new SolidColorBrush(light ? Color.FromRgb(0x11, 0x18, 0x27) : Color.FromRgb(0xE5, 0xE7, 0xEB));
        var quiet = new SolidColorBrush(light ? Color.FromRgb(0x5B, 0x64, 0x72) : Color.FromRgb(0xA1, 0xA8, 0xB3));

        var close = new TextBlock { Text = "×", FontSize = 18, Foreground = quiet, Background = Brushes.Transparent, Padding = new Thickness(8, 0, 4, 2), Cursor = Cursors.Hand };
        close.MouseLeftButtonUp += (sender, args) => Dismiss();
        var top = new DockPanel { Margin = new Thickness(4, 0, ScrollBarRoom, 8) };
        DockPanel.SetDock(close, Dock.Right);
        top.Children.Add(close);
        top.Children.Add(new TextBlock { Text = texts.MenuHistory, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = ink, VerticalAlignment = VerticalAlignment.Center });

        var list = new StackPanel { Width = look.Width + ScrollBarRoom };
        foreach (var notice in newestFirst)
        {
            var clicked = notice;
            var card = new CardView(notice, texts, look, light, false) { Margin = new Thickness(0, 0, ScrollBarRoom, 8) };
            if (notice.FromVsCode)
                card.Clicked += () =>
                {
                    onClick(clicked);
                    Dismiss();
                };
            list.Children.Add(card);
        }
        if (newestFirst.Count == 0) list.Children.Add(new TextBlock { Text = texts.HistoryEmpty, FontSize = 13, Foreground = quiet, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 4, 4, 12) });
        var scroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), XamlReader.Parse(ThinScrollBar));

        var layers = new DockPanel();
        RenderOptions.SetClearTypeHint(layers, ClearTypeHint.Enabled);
        DockPanel.SetDock(top, Dock.Top);
        layers.Children.Add(top);
        layers.Children.Add(scroll);
        Content = new Border
        {
            CornerRadius = new CornerRadius(16),
            BorderThickness = new Thickness(1),
            Background = new SolidColorBrush(light ? Color.FromRgb(0xE9, 0xEC, 0xF1) : Color.FromRgb(0x1D, 0x21, 0x28)),
            BorderBrush = new SolidColorBrush(light ? Color.FromRgb(0xCB, 0xD0, 0xD8) : Color.FromRgb(0x36, 0x3C, 0x46)),
            Padding = new Thickness(Inset, Inset, Inset - ScrollBarRoom, Inset - 8),
            Child = layers,
        };

        SizeChanged += (sender, args) => Place();
        Closing += (sender, args) => closing = true;
        Deactivated += (sender, args) => Dismiss();
        PreviewKeyDown += (sender, args) => { if (args.Key == Key.Escape) Dismiss(); };
        Place();
    }

    public void Place()
    {
        var area = SystemParameters.WorkArea;
        MaxHeight = area.Height * ShareOfTheScreen;
        Left = area.Right - Gutter - widthBesideCards() - ActualWidth;
        Top = area.Bottom - Gutter - ActualHeight;
    }

    void Dismiss()
    {
        if (!closing) Close();
    }
}
