using System;
using System.Runtime.InteropServices;
using Directory = System.IO.Directory;
using File = System.IO.File;
using FileAccess = System.IO.FileAccess;
using FileMode = System.IO.FileMode;
using FileShare = System.IO.FileShare;
using FileStream = System.IO.FileStream;

static class SessionTitlesTests
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool CreateSymbolicLink(string link, string target, int flags);

    static string NewFolder(string name)
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-tests-" + Guid.NewGuid().ToString("N"), name);
        Directory.CreateDirectory(folder);
        return folder;
    }

    static string Transcript(string folder, string session, params string[] lines)
    {
        Directory.CreateDirectory(folder);
        var file = System.IO.Path.Combine(folder, session + ".jsonl");
        File.WriteAllText(file, string.Join("\n", lines) + "\n");
        return file;
    }

    const string AiOld = "{\"type\":\"ai-title\",\"aiTitle\":\"Old\"}";
    const string AiNewer = "{\"type\":\"ai-title\",\"aiTitle\":\"Newer\"}";
    const string CustomMine = "{\"type\":\"custom-title\",\"customTitle\":\"Mine\"}";
    const string User = "{\"type\":\"user\"}";

    [Case("a custom title wins over the AI title")]
    static void CustomWins()
    {
        var root = NewFolder("projects");
        var file = Transcript(root, "t0", AiOld, CustomMine, AiNewer);
        Check.Equal("Mine", new SessionTitles(new[] { root }).Of(file, System.IO.Path.Combine(root, "proj"), "t0"));
    }

    [Case("the last AI title wins")]
    static void LastAiWins()
    {
        var root = NewFolder("projects");
        var file = Transcript(root, "t1", AiOld, User, AiNewer);
        Check.Equal("Newer", new SessionTitles(new[] { root }).Of(file, System.IO.Path.Combine(root, "proj"), "t1"));
    }

    static string At(string cwd)
    {
        return "{\"type\":\"user\",\"cwd\":\"" + cwd.Replace(@"\", @"\\") + "\"}";
    }

    [Case("a session that moved to another folder still belongs to the one it started in")]
    static void StartingFolder()
    {
        var root = NewFolder("projects");
        var file = Transcript(System.IO.Path.Combine(root, "c--work-demo-app"), "f1", User, At(@"C:\work\demo-app"), At(@"C:\Temp\scratch"));
        Check.Equal(@"C:\work\demo-app", new SessionTitles(new[] { root }).FolderOf(file, @"C:\Temp\scratch", "f1"));
    }

    [Case("a project folder renamed midway counts by its new name")]
    static void RenamedFolder()
    {
        var root = NewFolder("projects");
        var file = Transcript(System.IO.Path.Combine(root, "C--work-Kit---Tools"), "f2", At(@"C:\work\old"), At(@"C:\work\Kit - Tools"));
        Check.Equal(@"C:\work\Kit - Tools", new SessionTitles(new[] { root }).FolderOf(file, @"C:\work\old", "f2"));
    }

    [Case("with no starting folder in the history, the event's folder counts")]
    static void NoStartingFolder()
    {
        var root = NewFolder("projects");
        var file = Transcript(System.IO.Path.Combine(root, "C--work-demo"), "f3", User);
        var titles = new SessionTitles(new[] { root });
        Check.Equal(@"C:\work\demo\src", titles.FolderOf(file, @"C:\work\demo\src", "f3"));
        Check.Equal(@"C:\work\demo", titles.FolderOf(null, @"C:\work\demo", "f3"));
    }

    [Case("a session in a Claude Code worktree belongs to the project the worktree is of")]
    static void WorktreeProject()
    {
        Check.Equal("demo", SessionTitles.ProjectName(@"C:\work\demo\.claude\worktrees\pinned-panel"));
        Check.Equal("demo", SessionTitles.ProjectName(@"C:\work\demo\.claude\worktrees\pinned-panel\src"));
        Check.Equal("demo", SessionTitles.ProjectName("/home/you/demo/.Claude/Worktrees/fix"));
        Check.Equal("src", SessionTitles.ProjectName(@"C:\work\demo\src"));
        Check.Equal("", SessionTitles.ProjectName(null));
        var done = new NoticeState(() => Texts.For(Locale.En)).Apply(HookEvent.Parse("{\"hook_event_name\":\"Stop\",\"session_id\":\"w1\",\"cwd\":\"C:\\\\work\\\\demo\\\\.claude\\\\worktrees\\\\fix\"}", null), DateTime.Now, null, key => false);
        Check.Equal("demo", done.Project);
        Check.Equal("demo", new SessionTitles(new string[0]).Of(null, @"C:\work\demo\.claude\worktrees\fix", "w1"));
    }

    [Case("no title falls back to the folder")]
    static void FolderFallback()
    {
        var root = NewFolder("projects");
        var file = Transcript(root, "t2", User);
        var titles = new SessionTitles(new[] { root });
        Check.Equal("my-proj", titles.Of(file, System.IO.Path.Combine(root, "my-proj"), "t2"));
        Check.Equal("repo", titles.Of(file, @"C:\work\repo\", "t2"));
    }

    [Case("missing transcript and no folder fall back to Claude Code")]
    static void ClaudeCodeFallback()
    {
        var root = NewFolder("projects");
        var titles = new SessionTitles(new[] { root });
        Check.Equal("Claude Code", titles.Of(System.IO.Path.Combine(root, "nope.jsonl"), null, "nope"));
        Check.Equal("Claude Code", titles.Of(null, null, "x"));
    }

    [Case("a transcript outside Claude Code's projects folder is never read")]
    static void OutsideProjects()
    {
        var projects = NewFolder("projects");
        var inside = Transcript(System.IO.Path.Combine(projects, "p"), "s", "{\"type\":\"ai-title\",\"aiTitle\":\"Titled\"}");
        var outside = Transcript(System.IO.Path.GetDirectoryName(projects), "elsewhere", "{\"type\":\"ai-title\",\"aiTitle\":\"Titled\"}");
        var titles = new SessionTitles(new[] { projects });
        Check.Equal("Titled", titles.Of(inside, @"C:\repo", "s"));
        Check.Equal("repo", titles.Of(outside, @"C:\repo", "elsewhere"));
        Check.Equal("repo", titles.Of(@"\\evil@80\x.jsonl", @"C:\repo", "x"));
    }

    [Case("only the session's own transcript is read")]
    static void OwnTranscriptOnly()
    {
        var projects = NewFolder("projects");
        var other = Transcript(System.IO.Path.Combine(projects, "p"), "other-session", "{\"type\":\"ai-title\",\"aiTitle\":\"Someone else\"}");
        var titles = new SessionTitles(new[] { projects });
        Check.Equal("repo", titles.Of(other, @"C:\repo", "my-session"));
        Check.Equal("Someone else", titles.Of(other, @"C:\repo", "other-session"));
    }

    [Case("a transcript linked from outside projects is not read")]
    static void LinkedFromOutside()
    {
        var projects = NewFolder("projects");
        Directory.CreateDirectory(System.IO.Path.Combine(projects, "p"));
        var secret = Transcript(System.IO.Path.GetDirectoryName(projects), "secret", "{\"type\":\"ai-title\",\"aiTitle\":\"Outside\"}");
        var link = System.IO.Path.Combine(projects, "p", "s.jsonl");
        if (!CreateSymbolicLink(link, secret, 2)) return;
        Check.Equal("repo", new SessionTitles(new[] { projects }).Of(link, @"C:\repo", "s"));
    }

    [Case("a title that arrives later is read at the next event")]
    static void LaterTitle()
    {
        var root = NewFolder("projects");
        var transcript = Transcript(System.IO.Path.Combine(root, "p"), "s", User);
        var titles = new SessionTitles(new[] { root });
        Check.Equal("repo", titles.Of(transcript, @"C:\repo", "s"));
        File.AppendAllText(transcript, CustomMine + "\n");
        Check.Equal("Mine", titles.Of(transcript, @"C:\repo", "s"));
    }

    [Case("a shortened history is read again from the start")]
    static void Shortened()
    {
        var root = NewFolder("projects");
        var transcript = Transcript(System.IO.Path.Combine(root, "p"), "s", User, User, User, CustomMine);
        var titles = new SessionTitles(new[] { root });
        Check.Equal("Mine", titles.Of(transcript, @"C:\repo", "s"));
        File.WriteAllText(transcript, AiOld + "\n");
        Check.Equal("Old", titles.Of(transcript, @"C:\repo", "s"));
    }

    [Case("a history held open for writing by another process is read")]
    static void HeldOpen()
    {
        var root = NewFolder("projects");
        var transcript = Transcript(System.IO.Path.Combine(root, "p"), "s", AiNewer);
        using (new FileStream(transcript, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
            Check.Equal("Newer", new SessionTitles(new[] { root }).Of(transcript, @"C:\repo", "s"));
    }

    [Case("a half-written last line waits for its end")]
    static void HalfLine()
    {
        var root = NewFolder("projects");
        var transcript = Transcript(System.IO.Path.Combine(root, "p"), "s", User);
        var titles = new SessionTitles(new[] { root });
        File.AppendAllText(transcript, "{\"type\":\"custom-title\",\"custom");
        Check.Equal("repo", titles.Of(transcript, @"C:\repo", "s"));
        File.AppendAllText(transcript, "Title\":\"Mine\"}\n");
        Check.Equal("Mine", titles.Of(transcript, @"C:\repo", "s"));
    }
}
