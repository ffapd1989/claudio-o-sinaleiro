using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

public static class Welcome
{
    public static FrameworkElement Steps(Texts current, ConnectionPanel connection, Action<Action<string>> test, Action done)
    {
        var taskbar = new Button { Content = current.TaskbarSettings, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0) };
        taskbar.Click += (sender, args) => Process.Start(Texts.TaskbarPage);
        var icon = new StackPanel();
        icon.Children.Add(new TextBlock { Text = current.StepIconText, TextWrapping = TextWrapping.Wrap });
        icon.Children.Add(taskbar);
        var finish = new Button { Content = current.WelcomeDone, HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 96, Margin = new Thickness(0, 16, 0, 0) };
        finish.SetResourceReference(FrameworkElement.StyleProperty, SettingsTheme.AccentButton);
        finish.Click += (sender, args) => done();
        var panel = new StackPanel();
        panel.Children.Add(SettingsWindow.Quiet(new TextBlock { Text = current.WelcomeIntro, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 0, 0, 16) }));
        panel.Children.Add(SettingsWindow.Card(
            Step(1, current.StepConnect, connection),
            Step(2, current.StepTest, SettingsWindow.TestBlock(current, test)),
            Step(3, current.StepIcon, icon)));
        panel.Children.Add(finish);
        return panel;
    }

    static FrameworkElement Step(int number, string title, FrameworkElement body)
    {
        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 8) });
        content.Children.Add(body);
        var step = new Grid { Margin = new Thickness(16, 14, 16, 16) };
        step.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
        step.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(content, 1);
        step.Children.Add(SettingsWindow.Quiet(new TextBlock { Text = number.ToString(), FontFamily = SettingsWindow.TitleFont, FontSize = 20, FontWeight = FontWeights.SemiBold }));
        step.Children.Add(content);
        return step;
    }
}

public sealed class WelcomeWindow : Window
{
    readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };

    public WelcomeWindow(Func<Texts> texts, Func<Connection> connection, Action<Action<string>> test)
    {
        var current = texts();
        Title = Texts.Name;
        Width = 660;
        SizeToContent = SizeToContent.Height;
        MaxHeight = SystemParameters.WorkArea.Height - 48;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = SettingsWindow.TextFont;
        FontSize = 14;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        UseLayoutRounding = true;
        Icon = SettingsWindow.LargestIcon();
        SettingsTheme.Apply(this);

        var status = new ConnectionPanel(texts, connection);
        var image = new Image { Source = SettingsWindow.LargestIcon(), Width = 44, Height = 44, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        var heading = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
        heading.Children.Add(image);
        heading.Children.Add(new TextBlock { Text = current.WelcomeTitle, FontFamily = SettingsWindow.TitleFont, FontSize = 26, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        var page = new StackPanel { Margin = new Thickness(28, 22, 28, 24) };
        page.Children.Add(heading);
        page.Children.Add(Welcome.Steps(current, status, test, Close));
        Content = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

        clock.Tick += (sender, args) => status.Refresh();
        clock.Start();
        Closed += (sender, args) => clock.Stop();
    }
}
