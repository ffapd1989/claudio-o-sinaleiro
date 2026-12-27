using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

public static class StateMark
{
    public static bool Still;

    const double Turn = 1.2;
    const double Beat = 1.2;
    const double Box = 16;
    const double CardIcon = 40;
    const double MiddleOfTitle = 9.5;
    const double FaintestPulse = 0.55;
    const byte TrackAlpha = 0x48;

    public static FrameworkElement Build(SessionRow row, PanelColors colors, double scale)
    {
        var color = colors.Of(row.State, row.Asked);
        var fill = new SolidColorBrush(color);
        var box = new Grid { Width = Box, Height = Box, Margin = new Thickness(-3, MiddleOfTitle * scale - Box / 2, 6, 0), VerticalAlignment = VerticalAlignment.Top };
        var finished = row.State == SessionState.Idle && row.Answered != null;
        if (row.State == SessionState.Waiting || finished)
        {
            var kind = finished ? NoticeKind.Done : PanelColors.Asked(row.Asked);
            var drawn = new Grid { Width = CardIcon, Height = CardIcon };
            CardView.DrawIcon(drawn, kind, new SolidColorBrush(Palette.Accent(kind)), new SolidColorBrush(Palette.Ink(kind)));
            var small = new Viewbox { Child = drawn };
            if (!finished) Drive(small, UIElement.OpacityProperty, 1, FaintestPulse, Beat, true);
            box.Children.Add(small);
        }
        else if (row.State == SessionState.Working)
        {
            var turn = new RotateTransform(0, Box / 2, Box / 2);
            Drive(turn, RotateTransform.AngleProperty, 0, 360, Turn, false);
            box.Children.Add(new Ellipse { Width = 14, Height = 14, Stroke = new SolidColorBrush(Color.FromArgb(TrackAlpha, color.R, color.G, color.B)), StrokeThickness = 2.2 });
            box.Children.Add(Stroked("M 8,2.1 A 5.9,5.9 0 0 1 13.9,8", fill, 2.2, turn));
        }
        else if (row.State == SessionState.Stopped)
        {
            box.Children.Add(new Ellipse { Fill = fill });
            box.Children.Add(Stroked("M 5.4,5.4 L 10.6,10.6 M 10.6,5.4 L 5.4,10.6", Brushes.White, 1.9, null));
        }
        else
        {
            box.Children.Add(new Ellipse { Stroke = fill, StrokeThickness = 1.6 });
            box.Children.Add(Stroked("M 6.3,5.5 L 6.3,10.5 M 9.7,5.5 L 9.7,10.5", fill, 1.7, null));
        }
        return box;
    }

    static Path Stroked(string shape, Brush stroke, double thickness, Transform transform)
    {
        return new Path { Data = Geometry.Parse(shape), Stroke = stroke, StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = transform };
    }

    static void Drive(IAnimatable target, DependencyProperty property, double from, double to, double period, bool backAndForth)
    {
        if (Still || !SystemParameters.ClientAreaAnimation) return;
        var alreadyRunning = TimeSpan.FromSeconds(DateTime.Now.TimeOfDay.TotalSeconds % period);
        target.BeginAnimation(property, Motion.Frugal(new DoubleAnimation(from, to, TimeSpan.FromSeconds(backAndForth ? period / 2 : period)) { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = backAndForth, BeginTime = -alreadyRunning }));
    }
}
