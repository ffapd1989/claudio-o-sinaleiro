# Cláudio-O-Sinaleiro Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the Windows program that shows Claude Code notices as cards in the corner of the screen, with an installer that builds it on the machine and keeps it up to date.

**Architecture:** A resident WPF executable (`Sinaleiro.exe`) receives hook events over HTTP on `127.0.0.1:47822`, applies the rules ported from the Stream Deck plugin to an in-memory state and draws the card stack. The pure logic (texts, rules, stack, title, detail, sounds, settings) is kept apart from the windows and tested by a `Tests.exe` built by the same compiler. An installer in the repository builds from `main`, tests, registers the sign-in start and a 10-minute updater; the program switches versions by itself when it holds no notice.

**Tech Stack:** C# 5, WPF and WinForms (tray icon only) on .NET Framework 4.8, built by the Windows `csc.exe`. `HttpListener` and `JavaScriptSerializer` from the Framework. Windows PowerShell 5.1 and Pester for the scripts.

**Spec:** [docs/spec/notices.md](../../spec/notices.md). Read also [ADR 0001](../../adr/0001-csharp-built-by-the-windows-compiler.md), [GLOSSARY.md](../../../GLOSSARY.md), [AGENTS.md](../../../AGENTS.md) and `prototype/`.

## Global Constraints

- Publishable project: code, identifiers, file names, commit messages and docs in English; nothing from the author's machines, network, accounts or routine in versioned files (AGENTS.md, "Publishable project").
- Every interface text comes from `Texts` (Task 3), with the values of the spec's "Texts" table. No text literal in windows, cards or notices.
- Compiler: `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` with `/codepage:65001`. C# 5 only: no `$"..."`, `?.`, `nameof`, tuples or expression-bodied members.
- References: `WPF\PresentationFramework.dll`, `WPF\PresentationCore.dll`, `WPF\WindowsBase.dll`, `System.Xaml.dll`, `System.Web.Extensions.dll`, `System.Windows.Forms.dll` and `System.Drawing.dll`, from the compiler's folder.
- `Path` is ambiguous between `System.IO` and `System.Windows.Shapes`: import only what you use from `System.IO` (e.g. `using File = System.IO.File;`).
- Scripts run on Windows PowerShell 5.1 (`powershell.exe`), which every Windows has: no PowerShell 7 syntax (`??`, ternary, `&&`).
- Hook: `POST http://127.0.0.1:47822/notices`, header `X-Claude-Entrypoint`, answer `200` with `{}` before any work.
- Kinds: Permission `#facc15` (triangle with `!`), Question `#f97316` (circle with `?`), Done `#22c55e` (circle with a check mark).
- Expiry: never, 5 s, 10 s, 15 s, 30 s, 1 min, 2 min or 5 min. Defaults: Permission never, Question never, Done 15 s.
- Sounds: Knock, Chime, Ping, Alarm, Bubble or none. Defaults: Knock, Chime and Ping.
- Stack: up to 4 cards, bottom-right corner of the primary monitor's work area.
- User settings in `%APPDATA%\claudio-o-sinaleiro\settings.json`. Program versions, state and log in `%LOCALAPPDATA%\claudio-o-sinaleiro\`.
- Never write to disk or log the command, question, answer or title a card shows. The log holds time, event name, session id and errors (type and stack trace, without the message).
- No comments in code.
- Card look: the prototype's (`prototype/CardPrototype.cs`): width 384, corner radius 14, 7-pixel stripe, glow that pulses on permission and question.
- Visual checks on a display scaled above 100%.

## Review Focus

1. A huge event: a `Write` of a multi-megabyte file arrives whole in `tool_input`. The server still answers `200` and does not stall. Test in Task 9.
2. A burst of events from parallel subagents: dozens of `PostToolUse` per second, all answered within the 2-second hook timeout, with no flickering card. Test in Task 9.
3. A history file being written while it is read: open with `FileShare.ReadWrite`, with no error and no lost title. Test in Task 4.
4. A VS Code window title with an emoji, mixed case, or a folder name contained in another ("sinaleiro" inside "claudio-o-sinaleiro"). Titles compare by whole segment. Test in Task 11.
5. Huge text without spaces (a 100,000-character command) must not stall card layout: the detail arrives cut. Test in Task 4.

---

### Task 1: Spike what could break the design

Throwaway code in `spike/` (git-ignored), deleted at the end. The results go into the spec. Steps 3 and 5 need the user at the machine.

**Files:**

- Create: `spike/Click.cs`, `spike/Quiet.cs`, `spike/Capture.ps1` (throwaway)
- Modify: `docs/spec/notices.md` ("To verify during construction"), `.gitignore` (`spike/`)

- [ ] **Step 1: Port 47822 on each machine the Sinaleiro will be installed on**

Run on each one:

```powershell
netsh interface ipv4 show excludedportrange protocol=tcp; Get-NetTCPConnection -LocalPort 47822 -ErrorAction SilentlyContinue
```

Expected: no range containing 47822 and nothing listening. If a machine reserves the port, pick another port free on all of them and change it in the spec, `AGENTS.md` and this plan before going on.

- [ ] **Step 2: Real event shapes, and the hook with the port closed**

`spike/Capture.ps1` creates `%TEMP%\sinaleiro-spike\.claude\settings.json` with the spec's hook entry for every event in the spec's table, pointing at `http://127.0.0.1:47898/notices`. It starts an `HttpListener` on that port that saves each body to `%TEMP%\sinaleiro-spike\events\<n>-<event>.json`. Then it runs, in that folder, `claude -p "Read README.md and answer ok" --output-format stream-json --verbose`. The prompt is harmless and carries no user content.

Copy one sample of each received event to `tests/events/` (fixtures for Task 2), with paths and ids replaced by neutral values (`C:\work\demo`, `00000000-…`). Then stop the listener, run the same `claude -p`, and check in the output and in the session's `.jsonl` that no hook error is shown to the user. Expected: answer "ok" both times and no hook error entry shown.

- [ ] **Step 3: The click brings the right window and opens the session's tab**

`spike/Click.cs` builds `Click.exe <session_id> <cwd>`. It shows a window like the prototype's card (topmost, `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`). On click, it finds among the visible `Code.exe` windows the one whose title has the folder name, brings it to the front and opens `vscode://anthropic.claude-code/open?session=<id>`. To bring it to the front it calls `SetForegroundWindow`; if that fails, it holds Alt down with `keybd_event` around a second call. It prints whether `SetForegroundWindow` worked and the front window's title 2 s later.

With two VS Code windows open on different folders (A and B), run:

1. A in front, a session of B with its tab open: B comes to the front with the session's tab, not duplicated.
2. A in front, a session of B with its tab closed: the tab opens in B, not in A.
3. The user typing in Notepad when the card appears: focus stays in Notepad.

Expected: all three pass, with a screenshot of each sent to the user. Measure the delay needed between bringing the window and opening the link (start at 0 and go up by 100 ms until case 2 passes). If case 1 or 2 fails even with a delay, the spec's fallback applies: the click only brings the window and removes the card (Task 11).

- [ ] **Step 4: Read Windows quiet mode**

`spike/Quiet.cs` prints every second the value of `SHQueryUserNotificationState` and the Do not disturb profile read from the WNF state `WNF_SHEL_QUIETHOURS_ACTIVE_PROFILE_CHANGED` (`0x0D83063EA3BF1C75`, through `NtQueryWnfStateData` in `ntdll.dll`).

- [ ] **Step 5: The user turns Do not disturb on and off and plays a full-screen video**

Do not disturb through Win+N, then a full-screen browser video (F11). Expected: the WNF value changes with Do not disturb, and `SHQueryUserNotificationState` returns `QUNS_BUSY` in full screen. If WNF does not change or fails, Task 12 uses `SHQueryUserNotificationState` only, as the spec says.

- [ ] **Step 6: Record and clean up**

In the spec, replace each item of "To verify during construction" measured here with the measured fact, in the section it belongs to. Leave there only what depends on remote desktop. Record also the click delay and the quiet-mode source. Delete `spike/`.

```bash
git add docs/spec/notices.md .gitignore tests/events
git commit -m "Spike: click, port, closed hook and quiet mode measured"
```

---

### Task 2: Build script, test runner and hook event

**Files:**

- Create: `build.ps1`, `src/HookEvent.cs`, `tests/Tests.cs`, `tests/HookEventTests.cs`
- Modify: `AGENTS.md` ("Build and verify"), `.gitignore` (`out/`)

**Interfaces:**

- Produces:
  - `build.ps1 [-Output <folder>] [-Test]`: compiles `src\*.cs` into `<Output>\Sinaleiro.exe` (`/target:winexe`, `/win32manifest:src\app.manifest` when it exists) and `src\*.cs` minus `src\Program.cs`, plus `tests\*.cs`, into `<Output>\Tests.exe` (`/target:exe`). With `-Test`, runs `Tests.exe` from the repository root and fails when it returns non-zero. Default `-Output`: `out`. A `csc` error becomes a `throw` carrying its output.
  - `tests/Tests.cs`: `CaseAttribute(string name)` on static methods; `static int Main()` finds them by reflection, runs each, prints `ok     <name>` or `FAILED <name>: <reason>` and returns the number of failures; `Check.Equal(object expected, object actual)`, `Check.True(bool condition, string what)`, `Check.Null(object value)`.
  - `src/HookEvent.cs`: `public sealed class HookEvent` with `string Name` (`hook_event_name`), `Session` (`session_id`), `Agent` (`agent_id`, `null` when empty), `Cwd` (`cwd`), `Transcript` (`transcript_path`), `Tool` (`tool_name`), `LastMessage` (`last_assistant_message`), `Message` (`message`) and `Entrypoint`; `object Input` (`tool_input`, as `JavaScriptSerializer` returns it); `bool FromVsCode` (`Entrypoint == "claude-vscode"`); `bool Headless` (`Entrypoint` starts with `sdk-`); `static HookEvent Parse(string json, string entrypoint)`.

- [ ] **Step 1: Write the event tests**

```csharp
[Case("parses the captured PermissionRequest")]
static void ParsesPermission() {
    var hookEvent = HookEvent.Parse(File.ReadAllText(@"tests\events\PermissionRequest.json"), "claude-vscode");
    Check.Equal("PermissionRequest", hookEvent.Name);
    Check.True(hookEvent.Session.Length > 0, "session");
    Check.True(hookEvent.FromVsCode, "from VS Code");
    Check.True(hookEvent.Input is IDictionary<string, object>, "input as a dictionary");
}
[Case("a session_id that is not text drops the event")]
static void SessionOfWrongType() { Check.Null(HookEvent.Parse("{\"hook_event_name\":\"Stop\",\"session_id\":42}", null)); }
[Case("JSON that is not an object drops the event")]
static void NotAnObject() { Check.Null(HookEvent.Parse("[1,2]", null)); Check.Null(HookEvent.Parse("junk", null)); }
[Case("an sdk- entrypoint is headless; a missing or empty one is a watched session")]
static void Entrypoint() {
    var json = "{\"hook_event_name\":\"Stop\",\"session_id\":\"a\"}";
    Check.True(HookEvent.Parse(json, "sdk-cli").Headless, "sdk-cli");
    Check.True(!HookEvent.Parse(json, null).Headless, "missing");
    Check.Null(HookEvent.Parse(json, "").Entrypoint);
}
[Case("a text field of the wrong type becomes null")]
static void WrongField() { Check.Null(HookEvent.Parse("{\"session_id\":\"a\",\"tool_name\":7}", null).Tool); }
```

If Task 1 captured no sample of an event, write its fixture by hand with the fields the spec uses.

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error, `HookEvent` does not exist.

- [ ] **Step 3: Implement `build.ps1`, `tests/Tests.cs` and `src/HookEvent.cs`**

- [ ] **Step 4: Run and see it pass**

Run: `powershell -File build.ps1 -Test`
Expected: five `ok` lines, exit code 0.

- [ ] **Step 5: Document and commit**

In `AGENTS.md`, "Build and verify", replace the compiler description with `powershell -File build.ps1 -Test`, which builds and runs the tests, and point at `build.ps1` as the source of the references.

```bash
git add build.ps1 .gitignore src/HookEvent.cs tests AGENTS.md
git commit -m "Build with the Windows csc, test runner and hook event parsing"
```

---

### Task 3: Interface texts in three languages

**Files:**

- Create: `src/Texts.cs`, `tests/TextsTests.cs`

**Interfaces:**

- Produces: `public enum Locale { Pt, En, Es }`; `public sealed class Texts` with one `string` field per row of the spec's "Texts" table (`PermissionWord`, `QuestionWord`, `DoneWord`, `AgeNow`, `AgeMinutes`, `AgeHours`, `FileEdit`, `OneMoreQuestion`, `MoreQuestions`, `MenuSettings`, `MenuTest`, `MenuQuit`, `TooltipListening`, `TooltipPortTaken`, `RowPermission`, `RowQuestion`, `RowDone`, `ColumnShow`, `ColumnSound`, `ColumnExpiry`, `Play`, `Never`, `CrashNotice`, `UpdateFailedNotice`) and `string[] SoundNames` in the order of the `Sound` enum (Task 8: `None, Knock, Chime, Ping, Alarm, Bubble`); `static Texts For(Locale locale)`; `static Locale LocaleOf(string cultureName)`; `static Texts Current { get; }` (from `CultureInfo.CurrentUICulture.Name`). Placeholders use `{0}` (`AgeMinutes`, `AgeHours`, `FileEdit`, `MoreQuestions`).

- [ ] **Step 1: Write the tests**

```csharp
[Case("the language follows the Windows culture, English as the last resort")]
static void LocaleFromCulture() {
    Check.Equal(Locale.Pt, Texts.LocaleOf("pt-BR"));
    Check.Equal(Locale.Pt, Texts.LocaleOf("pt-PT"));
    Check.Equal(Locale.Es, Texts.LocaleOf("es-AR"));
    Check.Equal(Locale.En, Texts.LocaleOf("fr-FR"));
    Check.Equal(Locale.En, Texts.LocaleOf(""));
}
[Case("every text exists in every language, with its placeholder")]
[Case("the words match the spec")]
static void Words() {
    Check.Equal("PERMISSÃO", Texts.For(Locale.Pt).PermissionWord);
    Check.Equal("DONE", Texts.For(Locale.En).DoneWord);
    Check.Equal("hace {0} min", Texts.For(Locale.Es).AgeMinutes);
    Check.Equal("Batida", Texts.For(Locale.Pt).SoundNames[1]);
}
```

The second case walks every `string` field by reflection for the three locales and checks it is non-empty, and that the four placeholder fields contain `{0}`.

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error.

- [ ] **Step 3: Implement `Texts` with the values of the spec's table**

- [ ] **Step 4: Run and see it pass**

Run: `powershell -File build.ps1 -Test`
Expected: all `ok`.

- [ ] **Step 5: Commit**

```bash
git add src/Texts.cs tests/TextsTests.cs
git commit -m "Interface texts in Portuguese, English and Spanish"
```

---

### Task 4: Session title and card detail

**Files:**

- Create: `src/SessionTitles.cs`, `src/Detail.cs`, `tests/SessionTitlesTests.cs`, `tests/DetailTests.cs`

**Interfaces:**

- Consumes: `HookEvent`, `Texts`.
- Produces:
  - `public sealed class SessionTitles`: `SessionTitles(IList<string> roots)`, `static IList<string> MachineRoots()` (`%USERPROFILE%\.claude\projects` and, when set, `%CLAUDE_CONFIG_DIR%\projects`), `string Of(string transcript, string cwd, string session)`, `static string FolderName(string cwd)`.
  - `public sealed class Detail { public string Text; public string Code; public string Gray; }` with `static Detail From(HookEvent hookEvent, Texts texts)` and `static string Plain(string markdown)`.

- [ ] **Step 1: Write the tests**

Port from `test/claude-alerts.test.ts` of the Stream Deck plugin the `sessionName` cases at lines 185-207, 529-541 and 597-620, replacing `sessionName(file, folder, roots, session)` with `new SessionTitles(roots).Of(file, folder, session)` and comparing the text only. The symbolic link case passes when creating a link needs a right the session lacks. Add:

```csharp
[Case("a title that arrives later is read at the next event")]
static void LaterTitle() {
    var titles = new SessionTitles(new[] { root });
    Check.Equal("repo", titles.Of(transcript, @"C:\repo", "s"));
    File.AppendAllText(transcript, "{\"type\":\"custom-title\",\"customTitle\":\"Mine\"}\n");
    Check.Equal("Mine", titles.Of(transcript, @"C:\repo", "s"));
}
[Case("a shortened history is read again from the start")]
[Case("a history held open for writing by another process is read")]
```

`root` is a temporary `projects` folder and `transcript` is `<root>\p\s.jsonl`. The last case opens the file with `FileShare.ReadWrite` before calling `Of`. For the detail, one case per row of the spec's "Detail" table, in English texts:

| Event | Expected |
| --- | --- |
| `PermissionRequest` `Bash`, `description` "Runs the tests", `command` "npm test" | `Text` "Runs the tests", `Code` "npm test" |
| `PermissionRequest` `PowerShell` without `description` | `Text` null, `Code` the command |
| `PermissionRequest` `Edit`/`Write` with `file_path` `C:\work\demo\src\a.cs` | `Text` "Edit a.cs", `Gray` `C:\work\demo\src` |
| `PermissionRequest` `NotebookEdit` with `notebook_path` | same as `Edit` |
| `WebFetch` `url` / `WebSearch` `query` | `Text` the address / what it searches |
| `mcp__chrome-devtools__click` | `Text` "chrome-devtools · click" |
| `Task` | `Text` "Task" |
| `PreToolUse` `AskUserQuestion`, 1 question "Which database?" with options A and B | `Text` "Which database?", `Gray` "A · B" |
| the same with 3 questions / with 2 questions | `Gray` "A · B · +2 questions" / "A · B · +1 question" |
| `Elicitation` `message` "Enter the token" | `Text` "Enter the token" |
| `Stop` `last_assistant_message` "## Done\n\nChanged **three** files in `src/`, see [the log](http://x)." | `Text` "Done Changed three files in src/, see the log." |
| `Bash` with a 100,000-character `command` without spaces | `Code` at most 500 characters |

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error.

- [ ] **Step 3: Implement**

`SessionTitles` keeps, per session, how many bytes it has read and the last `custom-title` and `ai-title` found, and reads only what grew. If the file shrank, it reads again from the start. It reads only `<session>.jsonl` whose real path lies inside one of the roots, as `isTranscript` does (`src/claude-alerts.ts:262` in the plugin). `Plain` strips `#`, `*`, `_`, backticks, quote `>` and list markers at line start, turns `[text](address)` into `text` and joins spaces and line breaks into one space. Every `Detail` field is cut at 500 characters.

- [ ] **Step 4: Run and see it pass**

Run: `powershell -File build.ps1 -Test`
Expected: all `ok`.

- [ ] **Step 5: Commit**

```bash
git add src/SessionTitles.cs src/Detail.cs tests/SessionTitlesTests.cs tests/DetailTests.cs
git commit -m "Session title from the history file and card detail per tool"
```

---

### Task 5: Notice rules

**Files:**

- Create: `src/Notices.cs`, `tests/NoticesTests.cs`

**Interfaces:**

- Consumes: `HookEvent`, `Detail`, `Texts`, `SessionTitles.FolderName`.
- Produces:
  - `public enum NoticeKind { Permission, Question, Done }`
  - `public sealed class Notice { public string Id, Key, Session, Agent, Tool, Mark, Cwd, Project, Title; public NoticeKind Kind; public Detail Detail; public DateTime Arrival; public long Order; public bool FromVsCode; }`
  - `public sealed class NoticeState`: `NoticeState(Texts texts)`, `IList<Notice> All { get; }`, `void Apply(HookEvent hookEvent, DateTime now, string title, Func<string, bool> onScreen)`, `bool Remove(string key)`.
  - `Key`: `"p|" + session + "|" + (agent ?? "")` for pending, `"d|" + session` for done. `Id` changes when a key's notice changes kind, tool or mark, as `raise` does (`src/claude-alerts.ts:30` in the plugin). `Mark` is `tool + "\0" + new JavaScriptSerializer().Serialize(Input)`.

- [ ] **Step 1: Write the tests**

Port from the plugin's `test/claude-alerts.test.ts` the cases at lines 65, 82, 88, 113, 124, 159, 168, 510, 518, 577 (with `Remove(key)` in place of `dismissById`), 683, 692, 702 and 711, reading `All` in place of `alertView`. The `Stop` case at 100 becomes the first case below. The two-hour cases (142 and 558) and the `kinds` case (133) are not ported: the Sinaleiro never drops a pending notice by time, and a kind turned off is filtered in the stack (Task 6). Add:

```csharp
[Case("Stop removes the main conversation's pending notice and adds the session's done notice")]
[Case("one done notice per session: a new Stop replaces it with a new Order")]
[Case("a pending notice does not leave by time: three hours later it is still there")]
[Case("a new notice on a key on screen keeps its Order; on a hidden key it gets a new one")]
static void OrderOnReplace() {
    var state = new NoticeState(Texts.For(Locale.En));
    On(state, 0, Event("PermissionRequest", "a", "Bash"), onScreen: false);
    var order = state.All[0].Order;
    On(state, 1, Event("PreToolUse", "a", "AskUserQuestion"), onScreen: true);
    Check.Equal(order, state.All[0].Order);
    On(state, 2, Event("PermissionRequest", "a", "Write"), onScreen: false);
    Check.True(state.All[0].Order > order, "new Order");
}
[Case("the notice carries folder, project, title, detail and whether it comes from VS Code")]
```

`Event(name, session, tool = null, input = null, agent = null, entrypoint = null)` builds the `HookEvent`. `On(state, seconds, hookEvent, onScreen = false)` applies it at `T0` plus the seconds, with the title `session.ToUpper()`.

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error.

- [ ] **Step 3: Implement `NoticeState`**

The `switch` of `applyHookEvent` (`src/claude-alerts.ts:56-99` in the plugin), without `pruneAlerts` and with one done notice per session. A `Headless` event changes nothing.

- [ ] **Step 4: Run and see it pass**

Run: `powershell -File build.ps1 -Test`
Expected: all `ok`.

- [ ] **Step 5: Commit**

```bash
git add src/Notices.cs tests/NoticesTests.cs
git commit -m "Rules for notices entering and leaving, ported from the Stream Deck plugin"
```

---

### Task 6: Stack, age, expiry and crash rules

**Files:**

- Create: `src/StackRules.cs`, `tests/StackRulesTests.cs`

**Interfaces:**

- Consumes: `Notice`, `NoticeKind`, `Texts`.
- Produces:
  - `public sealed class Selection { public IList<Notice> Visible; public int Hidden; }`
  - `public static class StackRules`: `const int Max = 4`, `static Selection Select(IEnumerable<Notice> notices, Func<NoticeKind, bool> show)` and `static NoticeKind? MostUrgent(IEnumerable<Notice> notices)`.
  - `public static class Age`: `static string Since(DateTime arrival, DateTime now, Texts texts)`.
  - `public sealed class Expiry`: `Expiry(TimeSpan? limit)`, `void Start(DateTime now)`, `void Pause(DateTime now)`, `void Resume(DateTime now)`, `bool Expired(DateTime now)`.
  - `public static class Crashes`: `static bool Reopen(IList<DateTime> earlierCrashes, DateTime now)`.

- [ ] **Step 1: Write the tests**

```csharp
[Case("up to four: newest pending, then done, in arrival order")]
static void Selects() {
    var notices = new[] { D(1), P(2), P(3), P(4), D(5), P(6) };
    var selection = StackRules.Select(notices, kind => true);
    Check.Equal("2,3,4,6", Orders(selection.Visible));
    Check.Equal(2, selection.Hidden);
}
[Case("with few pending, the newest done ones fill in")]
static void FillsIn() { Check.Equal("1,2,4,5", Orders(StackRules.Select(new[] { P(1), P(2), D(3), D(4), D(5) }, kind => true).Visible)); }
[Case("a kind turned off neither shows nor counts in +N")]
static void TurnedOff() {
    var selection = StackRules.Select(new[] { P(1), D(2), D(3), D(4), D(5), D(6) }, kind => kind != NoticeKind.Done);
    Check.Equal("1", Orders(selection.Visible));
    Check.Equal(0, selection.Hidden);
}
[Case("the most urgent is permission, then question, then done")]
static void Urgent() {
    Check.Equal(NoticeKind.Question, StackRules.MostUrgent(new[] { D(1), Q(2) }));
    Check.Equal(NoticeKind.Permission, StackRules.MostUrgent(new[] { D(1), P(2), Q(3) }));
    Check.Null(StackRules.MostUrgent(new Notice[0]));
}
[Case("age: now, N min ago, N h ago")]
static void Since() {
    var texts = Texts.For(Locale.En);
    Check.Equal("now", Age.Since(T0, T0.AddSeconds(59), texts));
    Check.Equal("3 min ago", Age.Since(T0, T0.AddMinutes(3), texts));
    Check.Equal("59 min ago", Age.Since(T0, T0.AddMinutes(59.9), texts));
    Check.Equal("2 h ago", Age.Since(T0, T0.AddMinutes(125), texts));
}
[Case("expiry counts from entering and stops with the mouse over the card")]
static void Expires() {
    var expiry = new Expiry(TimeSpan.FromSeconds(15));
    expiry.Start(T0);
    Check.True(!expiry.Expired(T0.AddSeconds(14)), "14 s");
    expiry.Pause(T0.AddSeconds(10));
    expiry.Resume(T0.AddSeconds(40));
    Check.True(!expiry.Expired(T0.AddSeconds(44)), "44 s with 30 s paused");
    Check.True(expiry.Expired(T0.AddSeconds(45)), "45 s");
    var never = new Expiry(null);
    never.Start(T0);
    Check.True(!never.Expired(T0.AddDays(3)), "never");
}
[Case("crash: reopen on the first and second, give up on the third within 10 min")]
static void Reopens() {
    Check.True(Crashes.Reopen(new DateTime[0], T0), "first");
    Check.True(Crashes.Reopen(new[] { T0 }, T0.AddMinutes(1)), "second");
    Check.True(!Crashes.Reopen(new[] { T0, T0.AddMinutes(1) }, T0.AddMinutes(2)), "third");
    Check.True(Crashes.Reopen(new[] { T0, T0.AddMinutes(1) }, T0.AddMinutes(11)), "the first one left the window");
}
```

`P`, `Q` and `D` build a permission, question or done `Notice` with the given `Order`. `Orders` joins the orders with commas.

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error.

- [ ] **Step 3: Implement**

- [ ] **Step 4: Run and see it pass**

Run: `powershell -File build.ps1 -Test`
Expected: all `ok`.

- [ ] **Step 5: Commit**

```bash
git add src/StackRules.cs tests/StackRulesTests.cs
git commit -m "Stack of up to four cards, age since arrival, expiry and crash rule"
```

---

### Task 7: Sounds

**Files:**

- Create: `src/Sounds.cs`, `tests/SoundsTests.cs`

**Interfaces:**

- Produces: `public enum Sound { None, Knock, Chime, Ping, Alarm, Bubble }`; `public static class Sounds`: `static byte[] Wav(Sound sound)` (`null` for `None`) and `static void Play(Sound sound)` (`SoundPlayer` over a `MemoryStream`, without blocking).

- [ ] **Step 1: Write the tests**

Port the case at line 497 of the plugin's `test/claude-alerts.test.ts` for every `Sound` except `None` (`RIFF`/`WAVE` header, size at byte 4, duration between 0.1 and 1.5 s). Add `Check.Null(Sounds.Wav(Sound.None))`.

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error.

- [ ] **Step 3: Implement `Sounds.Wav`**

Port `TONES` and `synthSound` (`src/claude-alerts.ts:189-246` in the plugin) with the same numbers.

- [ ] **Step 4: Run, see it pass, and listen**

Run: `powershell -File build.ps1 -Test`
Expected: all `ok`. Save the five WAVs to a temporary folder, compare their byte sizes with the plugin's `synthSound` (`npx tsx` in the plugin's clone) and delete them.

- [ ] **Step 5: Commit**

```bash
git add src/Sounds.cs tests/SoundsTests.cs
git commit -m "Sounds synthesized with the Stream Deck plugin's tones"
```

---

### Task 8: User settings

**Files:**

- Create: `src/UserSettings.cs`, `tests/UserSettingsTests.cs`

**Interfaces:**

- Consumes: `Sound`, `NoticeKind`.
- Produces: `public sealed class KindSettings { public bool Show; public Sound Sound; public TimeSpan? Expiry; }` (`null` is "never"); `public sealed class UserSettings`: `KindSettings Permission, Question, Done`, `KindSettings Of(NoticeKind kind)`, `static UserSettings Defaults()`, `static UserSettings Load(string path)`, `void Save(string path)`, `static readonly TimeSpan?[] ExpiryOptions`, `static string DefaultPath()` (`%APPDATA%\claudio-o-sinaleiro\settings.json`). Format: `{"permission":{"show":true,"sound":"Knock","expirySeconds":null}, "question":{…}, "done":{…}}`.

- [ ] **Step 1: Write the tests**

```csharp
[Case("defaults: every kind shows; Knock, Chime and Ping; never, never and 15 s")]
[Case("a missing or invalid file gives the defaults")]
[Case("a value outside the list falls back to the default for that field only")]
static void OutsideTheList() {
    File.WriteAllText(path, "{\"done\":{\"show\":false,\"sound\":\"Trumpet\",\"expirySeconds\":7}}");
    var settings = UserSettings.Load(path);
    Check.True(!settings.Done.Show, "show read");
    Check.Equal(Sound.Ping, settings.Done.Sound);
    Check.Equal(TimeSpan.FromSeconds(15), settings.Done.Expiry);
}
[Case("save then load returns the same, and the folder is created")]
```

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error.

- [ ] **Step 3: Implement**

`Save` writes `settings.json.tmp` and swaps it in (`File.Replace`, or `File.Move` when there is none), so a half-written file never exists.

- [ ] **Step 4: Run and see it pass**

Run: `powershell -File build.ps1 -Test`
Expected: all `ok`.

- [ ] **Step 5: Commit**

```bash
git add src/UserSettings.cs tests/UserSettingsTests.cs
git commit -m "Per-kind settings in settings.json, with defaults for invalid values"
```

---

### Task 9: Hook server

**Files:**

- Create: `src/HookServer.cs`, `tests/HookServerTests.cs`

**Interfaces:**

- Produces: `public sealed class HookServer : IDisposable`: `const int DefaultPort = 47822`, `HookServer(int port, Action<string, string> received)` (JSON and entrypoint, called off the UI thread), `bool Listening { get; }`, `event Action StateChanged`, `void Start()`, `void Dispose()`.

- [ ] **Step 1: Write the tests (port 47899)**

```csharp
[Case("POST to /notices with JSON: 200 {} and the body and entrypoint are delivered")]
[Case("wrong path 404, wrong method 405, wrong content-type 415")]
[Case("a 20 MB body: 200 {} and the event is dropped")]
[Case("200 simultaneous POSTs: all 200 within 2 s")]
[Case("a second server on the same port does not listen and raises StateChanged")]
[Case("listens only on 127.0.0.1")]
```

The last one checks through `IPGlobalProperties.GetActiveTcpListeners()` that port 47899 shows only on `127.0.0.1`.

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error.

- [ ] **Step 3: Implement**

`HttpListener` with the prefix `http://127.0.0.1:<port>/` and the path checked in code. It reads the body up to 8 MB and answers before calling `received`. Above 8 MB it answers `200 {}` and drops it. With the port taken, `Listening = false`, `StateChanged`, and it retries every 60 s.

- [ ] **Step 4: Run and see it pass**

Run: `powershell -File build.ps1 -Test`
Expected: all `ok`.

- [ ] **Step 5: Commit**

```bash
git add src/HookServer.cs tests/HookServerTests.cs
git commit -m "Hook server on 127.0.0.1:47822 that answers before working"
```

---

### Task 10: Cards on screen

**Files:**

- Create: `src/CardWindow.cs`, `src/CardStack.cs`, `src/Program.cs` (first version: stack and server wired), `src/app.manifest`, `walkthrough.ps1`
- Modify: `AGENTS.md` (the walkthrough in "Build and verify")

**Interfaces:**

- Consumes: `NoticeState`, `Notice`, `StackRules`, `Age`, `Expiry`, `UserSettings`, `Sounds`, `HookServer`, `SessionTitles`, `HookEvent`, `Texts`.
- Produces:
  - `public sealed class CardWindow : Window`: `CardWindow(Notice notice, Texts texts)`, `void Update(Notice notice)`, `void PlaceAt(int slot, bool animate)`, `void Enter()`, `void Leave(Action then)`, `event Action<CardWindow> Clicked`, `event Action<CardWindow> Closed` (the "×"), `event Action<CardWindow, bool> MouseInside`.
  - `public sealed class CardStack`: `CardStack(NoticeState state, Func<UserSettings> settings, Texts texts, Action<Notice> onClick)`, `bool OnScreen(string key)`, `void Sync()`, `void Test()`, `bool Quiet { get; set; }` (Task 12), `int Held { get; }` (notices in the state, shown or not).
  - `walkthrough.ps1 [-Clear]`: `POST`s a sequence of fake events that covers the three kinds, the rows of the spec's "Detail" table, a content change in place, the "+N" label and cards leaving, 2 s apart. `-Clear` sends `SessionEnd` for every fake session. Fake sessions use neutral folders (`C:\work\demo`).

- [ ] **Step 1: Implement `CardWindow`**

Start from the prototype's look, with the top line (kind word, folder in gray and age on the right), the title on one line and the detail in up to three lines, code in `Cascadia Mono, Consolas`. Height follows the text; width is 384. The "×" shows in the top-right corner on hover. The "+N" label is a small window above the stack, with the card's background and `#6B7280` text in Segoe UI. Both follow the approved card's style; say so when handing over. The window has `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`, stays out of Alt+Tab, and `ShowActivated = false`.

- [ ] **Step 2: Implement `CardStack.Sync`**

It asks `StackRules.Select` with `UserSettings.Of(kind).Show`. It creates a card for a new key, entering at the bottom and sliding in from the right, and calls `Update` in place when the `Id` changed. It animates out the cards that left the selection, and the ones above move down. It plays the kind's sound for a card that enters or whose `Id` changed. Expiry uses `Expiry`, paused with the mouse over the card. On expiry, or on "×", it calls `state.Remove(key)` and syncs again. A 1-second `DispatcherTimer` checks expiry and refreshes ages, and the position is recomputed on `SystemParameters.StaticPropertyChanged` (`WorkArea`) and `SystemEvents.DisplaySettingsChanged`. `Test` shows a sample notice of each kind, with sound, without touching the state.

- [ ] **Step 3: Wire it in `Program.Main`**

`HookServer` receives the event and dispatches it with `Dispatcher.BeginInvoke`. The title is read only for `PermissionRequest`, `PreToolUse`, `Elicitation` and `Stop`; the event is applied to the state with `stack.OnScreen`, then the stack syncs. The manifest declares `PerMonitorV2` and Windows 10/11.

- [ ] **Step 4: Check on screen**

Run: `powershell -File build.ps1 -Test`, then `out\Sinaleiro.exe` and `powershell -File walkthrough.ps1`
Expected: tests pass and the cards follow the spec at each step of the walkthrough. Capture the bottom-right corner of the screen at each step and send the screenshots to the user. Run `walkthrough.ps1 -Clear` at the end.

- [ ] **Step 5: Commit**

```bash
git add src/CardWindow.cs src/CardStack.cs src/Program.cs src/app.manifest walkthrough.ps1 AGENTS.md
git commit -m "Cards on screen with stack, expiry, sound and a walkthrough script"
```

---

### Task 11: The click leads to the session

**Files:**

- Create: `src/SessionLink.cs`, `tests/SessionLinkTests.cs`
- Modify: `src/Program.cs` (passes `SessionLink.Open` as `onClick`)

**Interfaces:**

- Consumes: `Notice` (`Cwd`, `Session`, `FromVsCode`).
- Produces: `public sealed class OpenWindow { public IntPtr Handle; public string Title; }`; `public static class SessionLink`: `static IntPtr FindProjectWindow(IList<OpenWindow> windows, string cwd)`, `static IList<OpenWindow> VsCodeWindows()`, `static void Open(Notice notice)`.

- [ ] **Step 1: Write the `FindProjectWindow` tests**

```csharp
[Case("the session's folder wins over the folder above")]
static void Deepest() {
    var windows = new[] { W(1, "⚙️ WORK  —  a.ps1 - work"), W(2, "🚦 DEMO — Welcome - demo-app") };
    Check.Equal((IntPtr)2, SessionLink.FindProjectWindow(windows, @"C:\work\demo-app\src"));
}
[Case("with no window for the folder, the closest one above counts")]
[Case("a name contained in another does not count: 'app' does not find 'demo-app'")]
[Case("case does not matter")]
[Case("two windows with folders of the same name count as none")]
[Case("no window at all gives IntPtr.Zero")]
```

Titles compare by whole segment, split on " - " or " — ", trimmed.

- [ ] **Step 2: Run and see it fail**

Run: `powershell -File build.ps1 -Test`
Expected: compile error.

- [ ] **Step 3: Implement**

`Open` acts only on a `FromVsCode` notice. It finds the window, restores it if minimized, brings it to the front as in the spike (Task 1, step 3), waits the delay measured there and opens the link. With no window it does nothing. If the spike ended in the fallback, the link is not opened. In every case the caller removes the card.

- [ ] **Step 4: Run, see it pass, and click for real**

Run: `powershell -File build.ps1 -Test`
Expected: all `ok`. Repeat the three cases of Task 1, step 3, with the Sinaleiro and a real session (a permission requested in a VS Code session). Send a screenshot of each.

- [ ] **Step 5: Commit**

```bash
git add src/SessionLink.cs tests/SessionLinkTests.cs src/Program.cs
git commit -m "Clicking a card brings the project's window and opens the session tab"
```

---

### Task 12: Windows quiet mode

**Files:**

- Create: `src/QuietMode.cs`
- Modify: `src/CardStack.cs`, `src/Program.cs`

**Interfaces:**

- Produces: `public static class QuietMode`: `static bool IsOn()`, through the source Task 1 validated (WNF plus `SHQueryUserNotificationState` with `QUNS_BUSY`, `QUNS_RUNNING_D3D_FULL_SCREEN` and `QUNS_PRESENTATION_MODE`, or the latter only).

- [ ] **Step 1: Implement**

A 2-second `DispatcherTimer` in `Program` sets `stack.Quiet = QuietMode.IsOn()`. When `Quiet` turns on, the stack removes every card without touching the state. When it turns off, it syncs with one sound only, that of `StackRules.MostUrgent` among those that entered, and expiry starts again.

- [ ] **Step 2: Check**

Run: `powershell -File build.ps1 -Test`, `out\Sinaleiro.exe` and `powershell -File walkthrough.ps1`
Expected: with a full-screen video (and, if validated, with Do not disturb), no card and no sound. On leaving it, the pending notices and the last done notice of each session enter, with one sound. This needs the user for 2 minutes. Send the before and after screenshots.

- [ ] **Step 3: Commit**

```bash
git add src/QuietMode.cs src/CardStack.cs src/Program.cs
git commit -m "Cards and sounds hold while Windows silences its own notifications"
```

---

### Task 13: Tray icon, settings window and test cards

**Files:**

- Create: `src/TrayIcon.cs`, `src/SettingsWindow.cs`, `src/Variants.cs` (temporary, removed before the commit)
- Modify: `src/Program.cs`

**Interfaces:**

- Consumes: `UserSettings`, `Sounds`, `CardStack.Test`, `HookServer.Listening`, `HookServer.StateChanged`, `Texts`.
- Produces: `public sealed class TrayIcon : IDisposable`: `TrayIcon(HookServer server, Texts texts, Action openSettings, Action test, Action quit)`, with the tooltip `TooltipListening` or `TooltipPortTaken` and the menu `MenuSettings`, `MenuTest` and `MenuQuit`. `public sealed class SettingsWindow : Window`, with one row per kind: show (check box), sound (list and `Play` button) and expiry (list). Each change saves and applies at once.

- [ ] **Step 1: Visual variants**

The settings window and the tray icon have no pattern in the project. `Sinaleiro.exe --variants` opens 4 truly different variants of each, numbered. Capture them, send them to the user and ask which one stays. While waiting, go on with the behavior (steps 2 and 3).

- [ ] **Step 2: Implement the tray icon and the settings window**

WinForms `NotifyIcon`. The icon is drawn by the program itself.

- [ ] **Step 3: Check**

Run: `powershell -File build.ps1 -Test` and `out\Sinaleiro.exe`
Expected: the tooltip turns to "port taken" with another program on 47822 (a test `HookServer`) and back within 60 s after it leaves. "Test cards" shows the three kinds with sound. Turning a kind off in the settings hides its card in `walkthrough.ps1`. Changing a sound plays the new one. With the Windows display language in Spanish or English, the menu and the window follow it.

- [ ] **Step 4: Apply the chosen variant, delete `src/Variants.cs` and commit**

```bash
git add src/TrayIcon.cs src/SettingsWindow.cs src/Program.cs
git commit -m "Notification area icon with settings, test cards and quit"
```

---

### Task 14: Single instance, version switch, crash and log

**Files:**

- Create: `src/Log.cs`
- Modify: `src/Program.cs`

**Interfaces:**

- Consumes: `Crashes.Reopen`, `CardStack.Held`, `Texts`.
- Produces:
  - `public static class Log`: `static void Write(string line)` and `static void Write(Exception error)` (type and stack trace, without the message), into `%LOCALAPPDATA%\claudio-o-sinaleiro\sinaleiro.log`, which becomes `sinaleiro.log.1` above 1 MB.
  - `Sinaleiro.exe --succeeds <pid>`: waits up to 10 s for process `<pid>` to exit before taking the mutex and the port.
  - `Sinaleiro.exe --notify update-failed`: shows `UpdateFailedNotice` as a Windows notification and exits, without the mutex or the port.
  - `%LOCALAPPDATA%\claudio-o-sinaleiro\current.txt`: path of the newest `Sinaleiro.exe`, written by the updater (Task 15).

- [ ] **Step 1: Implement**

- Single instance: mutex `Local\claudio-o-sinaleiro`. Whoever does not get it exits silently.
- Version switch: every 60 s, if `current.txt` points to another existing `.exe` and `stack.Held == 0`, start it with `--succeeds <pid>` and exit.
- Crash: `DispatcherUnhandledException` and `AppDomain.UnhandledException` call `Log.Write(error)` and append the time to `crashes.txt`. With `Crashes.Reopen` true, start the own `.exe` and exit. Otherwise, show `CrashNotice` as a Windows notification and exit. "Quit" exits without reopening.
- Log: start, end, port state and, per event, its name and session id.

- [ ] **Step 2: Check**

Run: `powershell -File build.ps1 -Test`. Then, each with `out\Sinaleiro.exe` running:

- a second `Sinaleiro.exe` exits by itself;
- `current.txt` pointing to a copy in another folder switches the process within 60 s when no notice is held, and waits while one is;
- a crash forced by the environment variable `SINALEIRO_TEST_CRASH=1`, which throws on the first event, reopens the program twice and gives up on the third with the notice.

Expected: the three cases as described. Then `sinaleiro.log` holds none of the `walkthrough.ps1` texts (`Select-String` for them finds nothing).

- [ ] **Step 3: Commit**

```bash
git add src/Log.cs src/Program.cs
git commit -m "Single instance, version switch with no notice held, reopen after a crash and a log without content"
```

---

### Task 15: Installer and updater

**Files:**

- Create: `install.ps1`, `update.ps1`, `tests/Install.Tests.ps1`
- Modify: `README.md`, `README.pt-BR.md` (how to install), `AGENTS.md`

**Interfaces:**

- `install.ps1` (run from a clone, no administrator rights): copies `update.ps1` to `%LOCALAPPDATA%\claudio-o-sinaleiro\update.ps1`, registers the task "Cláudio-O-Sinaleiro (update)" every 10 minutes running it hidden (`conhost.exe --headless powershell.exe -NoProfile -File … -Source <clone>`), and runs it once.
- `update.ps1 -Source <clone>`: mutex `Global\claudio-o-sinaleiro-update`. `git -C <Source> fetch origin main`; if `origin/main` equals `installed.txt`, exit. Otherwise `git archive` to a temporary folder and `build.ps1 -Output %LOCALAPPDATA%\claudio-o-sinaleiro\versions\<commit> -Test`. On failure, `& <current exe> --notify update-failed` once per commit, and exit. On success, write `current.txt` (temporary file and swap), point the sign-in task "Cláudio-O-Sinaleiro" (`RunLevel Limited`) to the new `.exe` and write `installed.txt`. On the first install, start the Sinaleiro. Finally, delete versions beyond the newest two that are not in use.

- [ ] **Step 1: Write the Pester tests of the updater's decisions**

In `tests/Install.Tests.ps1`: exits without doing anything when the commit is already installed; does not change `current.txt` when the build fails; keeps the two newest versions and the one in use; starts the Sinaleiro only on the first install.

Run: `Invoke-Pester tests/Install.Tests.ps1`
Expected: fail before the implementation.

- [ ] **Step 2: Implement `install.ps1` and `update.ps1`**

- [ ] **Step 3: Run and see them pass**

Run: `Invoke-Pester tests/Install.Tests.ps1` and `powershell -File build.ps1 -Test`
Expected: all pass.

- [ ] **Step 4: Install on this machine and check**

The hook entries of the spec ("How a notice arrives") must be in the user's Claude Code settings on this machine, added through whatever manages that file there. Run: `powershell -File install.ps1`, then `Get-ScheduledTask 'Cláudio-O-Sinaleiro*'` and `powershell -File walkthrough.ps1`.
Expected: both tasks registered, the Sinaleiro running from `versions\<commit>`, the walkthrough cards on screen and a permission from a real VS Code session turning into a card. A trivial commit pushed to `main`, with the user's OK, switches the version within 10 minutes, with no card on screen.

- [ ] **Step 5: Document and commit**

`README.md` and `README.pt-BR.md` get "Install" (clone, run `install.ps1`, add the hook entries) and "Uninstall" (remove the two tasks and `%LOCALAPPDATA%\claudio-o-sinaleiro`). `AGENTS.md` notes that after installation every push to `main` reaches the installed machines within 10 minutes.

```bash
git add install.ps1 update.ps1 tests/Install.Tests.ps1 README.md README.pt-BR.md AGENTS.md
git commit -m "Installer and 10-minute updater that build and test main on the machine"
```

---

## After the build

Installing on the author's machines, the test period and switching away from the previous notifier are tracked outside this repository.

## Before publishing

Not tasks of this plan; the list of what stays between a working tool and a public one:

- Onboarding without a terminal: a release executable built by `build.ps1` on a Windows CI runner, and a "Connect to Claude Code" step inside the settings window that adds the hook entries (with a backup) when they are missing.
- Name checked against the Claude trademark ("Cláudio" is a given name with its own meaning, which should keep it clear).
- A history without the prototype's personal sample texts.
- `LICENSE`, `LIMITS.md`, `PRIVACY.md`, `SECURITY.md`, `CONTRIBUTING.md` and `CODE_OF_CONDUCT.md`, each with its pt-BR pair, and an install test from scratch following only the README.
