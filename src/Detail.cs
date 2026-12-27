using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

public sealed class Detail
{
    const int MaxLength = 1500;

    public string Text;
    public string Code;
    public string Gray;

    public static Detail From(HookEvent hookEvent, Texts texts)
    {
        var detail = Build(hookEvent, texts);
        detail.Text = Cut(detail.Text);
        detail.Code = Cut(detail.Code);
        detail.Gray = Cut(detail.Gray);
        return detail;
    }

    static Detail Build(HookEvent hookEvent, Texts texts)
    {
        if (hookEvent.Tool == "AskUserQuestion" && (hookEvent.Name == "PermissionRequest" || hookEvent.Name == "PreToolUse")) return Question(hookEvent.Input, texts);
        switch (hookEvent.Name)
        {
            case "PermissionRequest": return Permission(hookEvent, texts);
            case "PreToolUse": return new Detail();
            case "Elicitation": return new Detail { Text = hookEvent.Message };
            case "Stop": return new Detail { Text = Plain(hookEvent.LastMessage) };
            case "SubagentStop": return new Detail { Text = Plain(hookEvent.LastMessage), Gray = hookEvent.AgentName };
            default: return new Detail();
        }
    }

    static Detail Permission(HookEvent hookEvent, Texts texts)
    {
        var tool = hookEvent.Tool ?? "";
        var input = hookEvent.Input;
        switch (tool)
        {
            case "Bash":
            case "PowerShell":
                return new Detail { Text = EmptyAsNull(Field(input, "description")), Code = Field(input, "command") };
            case "Edit":
            case "Write":
            case "NotebookEdit":
                var path = Field(input, "file_path") ?? Field(input, "notebook_path") ?? "";
                var cut = path.LastIndexOfAny(new[] { '\\', '/' });
                return new Detail { Text = string.Format(texts.FileEdit, path.Substring(cut + 1)), Gray = cut > 0 ? path.Substring(0, cut) : null };
            case "WebFetch":
                return new Detail { Text = Field(input, "url") };
            case "WebSearch":
                return new Detail { Text = Field(input, "query") };
        }
        if (tool.StartsWith("mcp__", StringComparison.Ordinal))
        {
            var parts = tool.Substring(5).Split(new[] { "__" }, 2, StringSplitOptions.None);
            if (parts.Length == 2) return new Detail { Text = parts[0] + " · " + parts[1] };
        }
        return new Detail { Text = tool };
    }

    static Detail Question(object input, Texts texts)
    {
        var questions = Items(Value(input, "questions")).ToList();
        if (questions.Count == 0) return new Detail();
        var first = questions[0];
        var line = Items(Value(first, "options")).Select(option => Field(option, "label")).Where(label => !string.IsNullOrEmpty(label)).ToList();
        var more = questions.Count - 1;
        if (more == 1) line.Add(texts.OneMoreQuestion);
        if (more > 1) line.Add(string.Format(texts.MoreQuestions, more));
        return new Detail { Text = Field(first, "question"), Gray = line.Count == 0 ? null : string.Join(" · ", line) };
    }

    public static string Plain(string markdown)
    {
        if (string.IsNullOrEmpty(markdown)) return markdown;
        if (markdown.Length > MaxLength * 4) markdown = markdown.Substring(0, MaxLength * 4);
        var text = Regex.Replace(markdown, @"!?\[([^\[\]]*)\]\((?>[^)]*)\)", "$1");
        text = Regex.Replace(text, @"^[ \t]*(#{1,6}[ \t]*|>[ \t]?|[-*+][ \t]+|\d+\.[ \t]+)", "", RegexOptions.Multiline);
        text = Regex.Replace(text, @"(?<!\w)_+|(?<!_)(?>_+)(?!\w)", "");
        text = text.Replace("*", "").Replace("`", "");
        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    static object Value(object container, string key)
    {
        var fields = container as IDictionary<string, object>;
        object value;
        return fields != null && fields.TryGetValue(key, out value) ? value : null;
    }

    static string Field(object container, string key)
    {
        return Value(container, key) as string;
    }

    static IEnumerable<object> Items(object list)
    {
        var items = list as IEnumerable;
        if (items == null || list is string) return Enumerable.Empty<object>();
        return items.Cast<object>();
    }

    static string EmptyAsNull(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    static string Cut(string value)
    {
        return value != null && value.Length > MaxLength ? value.Substring(0, MaxLength) : value;
    }
}

public sealed class DetailLines
{
    const int LinesThatSpareASecondGrayOne = 4;

    public int Text;
    public int Code;
    public int Gray;

    public static DetailLines Share(int lines, Detail detail)
    {
        var hasText = !string.IsNullOrEmpty(detail.Text);
        var hasCode = !string.IsNullOrEmpty(detail.Code);
        var share = new DetailLines();
        if (!string.IsNullOrEmpty(detail.Gray))
        {
            if (!hasText && !hasCode) share.Gray = lines;
            else if (lines > 1) share.Gray = lines >= LinesThatSpareASecondGrayOne ? 2 : 1;
        }
        if (hasCode) share.Code = lines - share.Gray - (hasText && lines > 1 ? 1 : 0);
        if (hasText) share.Text = lines - share.Gray - share.Code;
        return share;
    }
}
