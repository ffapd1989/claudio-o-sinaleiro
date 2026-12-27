using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

public enum PanelLayout { ByProject, ByState, List, Together }

public sealed class PanelColors
{
    static readonly Color Stopped = Color.FromRgb(0xEF, 0x44, 0x44);
    static readonly Color Sky = Color.FromRgb(0x38, 0xBD, 0xF8);
    static readonly Color Idle = Color.FromRgb(0x80, 0x88, 0x94);

    public readonly bool Light;
    public readonly Brush Back;
    public readonly Brush Edge;
    public readonly Brush Surface;
    public readonly Brush Ink;
    public readonly Brush Quiet;
    public readonly Brush Accent;
    public readonly Brush AccentInk;

    public PanelColors(bool light)
    {
        Light = light;
        Back = new SolidColorBrush(light ? Color.FromRgb(0xE9, 0xEC, 0xF1) : Color.FromRgb(0x1D, 0x21, 0x28));
        Edge = new SolidColorBrush(light ? Color.FromRgb(0xCB, 0xD0, 0xD8) : Color.FromRgb(0x36, 0x3C, 0x46));
        Surface = new SolidColorBrush(Palette.SurfaceOf(light));
        Ink = new SolidColorBrush(light ? Color.FromRgb(0x11, 0x18, 0x27) : Color.FromRgb(0xE5, 0xE7, 0xEB));
        Quiet = new SolidColorBrush(light ? Color.FromRgb(0x5B, 0x64, 0x72) : Color.FromRgb(0xA1, 0xA8, 0xB3));
        Accent = new SolidColorBrush(light ? Color.FromRgb(0x03, 0x69, 0xA1) : Sky);
        AccentInk = new SolidColorBrush(light ? Colors.White : Color.FromRgb(0x06, 0x20, 0x2C));
    }

    public static NoticeKind Asked(Notice asked)
    {
        return asked == null ? NoticeKind.Permission : asked.Kind;
    }

    public Color Of(SessionState state, Notice asked)
    {
        switch (state)
        {
            case SessionState.Waiting: return Palette.Accent(Asked(asked));
            case SessionState.Stopped: return Stopped;
            case SessionState.Working: return Sky;
            default: return Idle;
        }
    }
}

public static class SessionsPanel
{
    static readonly FontFamily CodeFont = new FontFamily("Cascadia Mono, Consolas");
    const double LineOfDetail = 16;
    const int LinesOfRequest = 2;
    const int LinesOfAnswer = 3;
    const int LinesOfSubagents = 6;
    const double SubagentIndent = 14;
    const double SubagentIcon = 13;
    const double CardIcon = 40;

    public static string Lasted(TimeSpan time)
    {
        if (time.TotalMinutes < 1) return "< 1 min";
        return time.TotalHours < 1 ? (int)time.TotalMinutes + " min" : (int)time.TotalHours + " h " + time.Minutes.ToString("00") + " min";
    }

    public static IList<IGrouping<string, SessionRow>> ByProject(IEnumerable<SessionRow> rows)
    {
        return rows.GroupBy(row => row.Project ?? "", StringComparer.OrdinalIgnoreCase).OrderBy(project => project.Min(row => row.State)).ThenBy(project => project.Key, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static string Shown(IEnumerable<SessionRow> rows, Texts texts, DateTime now)
    {
        return string.Join("\n", rows.Select(row => row.Session + "|" + row.State + "|" + row.Title + "|" + row.Project + "|" + (row.Asked == null ? "" : row.Asked.Id) + "|" + (row.Answered == null ? "" : row.Answered.Id) + "|" + string.Join(", ", Subagents(row, texts)) + "|" + Age.Since(row.Since, now, texts)));
    }

    public static IList<string> Subagents(SessionRow row, Texts texts)
    {
        var names = row.Subagents.GroupBy(subagent => subagent.Name ?? texts.RowSubagent).ToList();
        var fit = names.Count <= LinesOfSubagents ? names.Count : LinesOfSubagents - 1;
        var lines = names.Take(fit).Select(same => same.Count() == 1 ? same.Key : same.Key + " ×" + same.Count()).ToList();
        if (fit < names.Count) lines.Add("+" + names.Skip(fit).Sum(same => same.Count()));
        return lines;
    }

    public static IEnumerable<FrameworkElement> List(PanelLayout layout, IList<SessionRow> rows, Texts texts, DateTime now, PanelColors colors, Action<SessionRow> clicked, bool pinned, double scale)
    {
        if (layout == PanelLayout.Together)
        {
            var compact = new StackPanel();
            foreach (var row in rows) compact.Children.Add(Clickable(new Border { Padding = new Thickness(8, 5, 8, 5), Background = Brushes.Transparent, Child = Line(row, colors, null, StateAndAge(row, texts, now), texts, pinned, scale) }, row, clicked));
            yield return new Border { CornerRadius = new CornerRadius(10), Background = colors.Surface, Padding = new Thickness(2, 4, 2, 4), Child = compact };
        }
        else if (layout == PanelLayout.ByState)
        {
            foreach (var state in rows.GroupBy(row => row.State))
            {
                var color = colors.Of(state.Key, null);
                yield return Heading(texts.StateGroupNames[(int)state.Key].ToUpper() + " · " + state.Count(), new SolidColorBrush(colors.Light && state.Key != SessionState.Idle ? Darker(color) : color), 11.5 * scale);
                foreach (var row in state) yield return Boxed(Line(row, colors, row.Title == null || row.Title == row.Project ? null : row.Project, Age.Since(row.Since, now, texts), texts, pinned, scale), row, colors, clicked);
            }
        }
        else if (layout == PanelLayout.ByProject)
        {
            foreach (var project in ByProject(rows))
            {
                yield return Heading(project.Key + " · " + project.Count(), colors.Quiet, 12.5 * scale);
                foreach (var row in project) yield return Boxed(Line(row, colors, StateAndAge(row, texts, now), null, texts, pinned, scale), row, colors, clicked);
            }
        }
        else
        {
            foreach (var row in rows) yield return Boxed(Line(row, colors, (row.Title == null || row.Title == row.Project ? "" : row.Project + " · ") + StateAndAge(row, texts, now), null, texts, pinned, scale), row, colors, clicked);
        }
    }

    static Color Darker(Color color)
    {
        return Color.FromRgb((byte)(color.R * 0.55), (byte)(color.G * 0.55), (byte)(color.B * 0.55));
    }

    static string StateAndAge(SessionRow row, Texts texts, DateTime now)
    {
        return texts.StateNames[(int)row.State] + " · " + Age.Since(row.Since, now, texts);
    }

    static TextBlock Heading(string text, Brush color, double size)
    {
        return new TextBlock { Text = text, FontSize = size, FontWeight = FontWeights.SemiBold, Foreground = color, Margin = new Thickness(4, 6, 0, 6), TextTrimming = TextTrimming.CharacterEllipsis };
    }

    static FrameworkElement Boxed(FrameworkElement content, SessionRow row, PanelColors colors, Action<SessionRow> clicked)
    {
        return Clickable(new Border { CornerRadius = new CornerRadius(10), Background = colors.Surface, Padding = new Thickness(12, 9, 12, 10), Margin = new Thickness(0, 0, 0, 6), Child = content }, row, clicked);
    }

    static FrameworkElement Clickable(FrameworkElement element, SessionRow row, Action<SessionRow> clicked)
    {
        if (!row.FromVsCode) return element;
        element.Cursor = Cursors.Hand;
        element.MouseLeftButtonUp += (sender, args) => clicked(row);
        return element;
    }

    static FrameworkElement Child(string subagent, PanelColors colors, double scale)
    {
        var drawn = new Grid { Width = CardIcon, Height = CardIcon };
        CardView.DrawIcon(drawn, NoticeKind.Subagent, new SolidColorBrush(Palette.Accent(NoticeKind.Subagent)), new SolidColorBrush(Palette.Ink(NoticeKind.Subagent)));
        var line = new DockPanel { Margin = new Thickness(SubagentIndent * scale, 3, 0, 0) };
        line.Children.Add(new Viewbox { Child = drawn, Width = SubagentIcon * scale, Height = SubagentIcon * scale, Margin = new Thickness(0, 0, 7 * scale, 0), VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(new TextBlock { Text = subagent, FontSize = 12 * scale, Foreground = colors.Quiet, TextTrimming = TextTrimming.CharacterEllipsis });
        return line;
    }

    static FrameworkElement Line(SessionRow row, PanelColors colors, string below, string beside, Texts texts, bool pinned, double scale)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(StateMark.Build(row, colors, scale));
        var words = new StackPanel();
        words.Children.Add(new TextBlock { Text = row.Title ?? row.Project, FontSize = 13.5 * scale, FontWeight = FontWeights.SemiBold, Foreground = colors.Ink, TextTrimming = TextTrimming.CharacterEllipsis });
        if (below != null) words.Children.Add(new TextBlock { Text = below, FontSize = 12 * scale, Foreground = colors.Quiet, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 1, 0, 0) });
        var shown = row.Asked ?? (pinned ? row.Answered : null);
        var detail = shown == null ? null : shown.Detail;
        if (detail != null)
        {
            var whole = pinned && row.Asked != null;
            var wrapping = whole ? TextWrapping.Wrap : TextWrapping.NoWrap;
            var tallest = whole ? double.PositiveInfinity : LineOfDetail * scale * (row.Asked == null ? LinesOfAnswer : LinesOfRequest);
            if (!string.IsNullOrEmpty(detail.Text)) words.Children.Add(new TextBlock { Text = detail.Text, FontSize = 12 * scale, Foreground = colors.Ink, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, LineHeight = LineOfDetail * scale, MaxHeight = tallest, Margin = new Thickness(0, 5, 0, 0) });
            if (!string.IsNullOrEmpty(detail.Code)) words.Children.Add(new TextBlock { Text = detail.Code, FontSize = 12 * scale, FontFamily = CodeFont, Foreground = colors.Ink, TextWrapping = wrapping, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 4, 0, 0) });
            if (!string.IsNullOrEmpty(detail.Gray)) words.Children.Add(new TextBlock { Text = detail.Gray, FontSize = 12 * scale, Foreground = colors.Quiet, TextWrapping = wrapping, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 0) });
        }
        foreach (var subagent in Subagents(row, texts)) words.Children.Add(Child(subagent, colors, scale));
        Grid.SetColumn(words, 1);
        Grid.SetColumnSpan(words, beside == null ? 2 : 1);
        grid.Children.Add(words);
        if (beside != null)
        {
            var aside = new TextBlock { Text = beside, FontSize = 12 * scale, Foreground = colors.Quiet, Margin = new Thickness(12, 2, 0, 0) };
            Grid.SetColumn(aside, 2);
            grid.Children.Add(aside);
        }
        return grid;
    }
}
