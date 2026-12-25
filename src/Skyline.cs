using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

public static class Skyline
{
    const string PortoAlegre = "F1 M0,68 L0,64 L118,64 L118,68 Z M10,84 L10,68 L13,68 L13,84 Z M96,84 L96,68 L99,68 L99,84 Z M112,84 L112,68 L115,68 L115,84 Z M29,84 L29,22 L37,22 L37,84 Z M69,84 L69,22 L77,22 L77,84 Z M27,23 L27,18 L39,18 L39,23 Z M67,23 L67,18 L79,18 L79,23 Z M37,64 L37,56 L69,56 L69,64 Z M130,84 L130,58 L188,58 L188,84 Z M136,58 L136,53 L182,53 L182,58 Z M168,84 L171,6 L177,6 L180,84 Z M170,7 L170,3 L178,3 L178,7 Z M198,84 L198,44 L214,44 L214,84 Z M214,84 L214,32 L230,32 L230,84 Z M232,84 L232,14 L250,14 L250,84 Z M240,14 L240,3 L242,3 L242,14 Z M252,84 L252,36 L268,36 L268,84 Z M268,84 L268,48 L286,48 L286,84 Z M286,84 L286,60 L300,60 L300,84 Z M304,84 L304,58 L370,58 L370,84 Z M304,58 L304,32 L316,32 L316,58 Z M358,58 L358,32 L370,32 L370,58 Z M304,32 L310,23 L316,32 Z M358,32 L364,23 L370,32 Z M323,58 L323,44 L351,44 L351,58 Z M321,45 A16,16 0 0 1 353,45 Z M334,30 L334,22 L340,22 L340,30 Z M336.4,22 L336.4,13 L337.6,13 L337.6,22 Z M334,17.2 L334,16 L340,16 L340,17.2 Z M374,84 L374,46 L390,46 L390,84 Z M390,84 L390,56 L408,56 L408,84 Z M412,84 L412,52 L454,52 L454,84 Z M414,52 L414,26 L424,26 L424,52 Z M442,52 L442,26 L452,26 L452,52 Z M414,26 L419,9 L424,26 Z M442,26 L447,9 L452,26 Z M424,52 L424,40 L433,32 L442,40 L442,52 Z M458,84 L458,60 L474,60 L474,84 Z M474,84 L474,48 L492,48 L492,84 Z M492,84 L492,64 L506,64 L506,84 Z M506,84 L506,56 L520,56 L520,84 Z";
    const double Ground = 84;
    const double Span = 520;
    public static FrameworkElement Drawing(string caption)
    {
        var outline = new GeometryGroup();
        outline.Children.Add(Geometry.Parse(PortoAlegre).GetOutlinedPathGeometry());
        outline.Children.Add(new LineGeometry(new Point(0, Ground), new Point(Span, Ground)));
        var column = new StackPanel();
        var buildings = new Path { Data = outline, StrokeThickness = 1.4, Width = Span, Height = Ground + 2 };
        buildings.SetResourceReference(Shape.StrokeProperty, SettingsTheme.Skyline);
        var signature = new TextBlock { Text = caption, FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
        signature.SetResourceReference(TextBlock.ForegroundProperty, SettingsTheme.Skyline);
        column.Children.Add(new Viewbox { Width = 400, Child = buildings });
        column.Children.Add(signature);
        return column;
    }
}
