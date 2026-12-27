# Notices on screen

## What it is

The Sinaleiro is a Windows program that shows Claude Code notices as
cards in the bottom-right corner of the screen. Each card says the kind of notice, which session called and what it wants.
Clicking the card takes the user to that session's tab in VS Code.

The program starts with Windows and stays in the background, with an icon in the notification area,
next to the clock. It needs no Stream Deck and no VS Code extension besides Claude Code itself.

## Why

Existing notifiers for Claude Code show the standard Windows notification: system look, little
detail, and the notification ends up buried in the notification center. The Sinaleiro shows a card
of its own design, with the colors and sounds of the Claude Usage Stream Deck plugin
(<https://github.com/saeedkolivand/claude-usage-streamdeck-plugin>), more about what the session
asks, and a click that leads to the session.

## Goals

- Show permission, question and done notices from every Claude Code session on the machine.
- Say, on the card, which session called and what it asks, without opening VS Code.
- Lead to the session's tab with one click.
- Let the user choose, per kind, the expiry (including "never"), the sound and whether the kind
  shows at all, and, for every card, its look and size.
- Bring a notice back later, by a reminder set on the card or from the history.
- Run from a single downloaded executable, with the hook entries installed from its own settings
  window, or install with one command from a clone and keep itself up to date.
- Speak the user's language: Portuguese, Spanish or English, chosen in the settings or taken from
  Windows.

## Out of scope

- Approving or denying a permission from the card. Claude Code would accept the answer, but it would
  be a shortcut to let commands through without looking at the session.
- macOS and Linux.
- Sessions on other machines or in the cloud.
- Leading to a session that runs in a terminal: clicking those cards only removes them.
- A pause of the Sinaleiro's own. Windows' own quiet mode applies, as "Windows quiet mode" says.
- Hiding the card when the session's tab is already in front. The VS Code window title does not say
  which session tab is open (measured: with the Claude Code tab in front, the title says
  "Welcome"), so there is no way to know from outside.
- Editing anything in Claude Code's settings besides the Sinaleiro's own hook entries, or editing
  them without the user asking (see "Hook entries").
- A standalone copy updating without the user's click.

## Must not happen

- Slowing Claude Code down or showing an error in its VS Code panel, with the Sinaleiro running or
  not.
- Taking focus away from what the user is typing when a card appears.
- A card staying on screen after Claude Code said the session moved on (answered in VS Code,
  interrupted with Esc, ended).
- Writing to disk or to a log the command, question, answer or title the card shows.
- Opening a session in the wrong VS Code window, where it would run twice.

## How a notice arrives

Claude Code sends each session event through an `http` hook to `http://127.0.0.1:47822/notices`.
Port 47821 belongs to the Stream Deck plugin, which keeps receiving the same events through its own
hooks. Each entry:

```json
{
  "type": "http",
  "url": "http://127.0.0.1:47822/notices",
  "timeout": 2,
  "headers": { "X-Claude-Entrypoint": "$CLAUDE_CODE_ENTRYPOINT" },
  "allowedEnvVars": ["CLAUDE_CODE_ENTRYPOINT"]
}
```

The entry goes under each event of the table below, with the matcher `AskUserQuestion` on
`PreToolUse` and no matcher on the others. The settings window can write them (see "Hook entries").

With the Sinaleiro closed, Claude Code records a non-blocking hook error in the session history for
each event and prints it in headless runs. Tool results stay unchanged, and the VS Code panel does
not show it (measured on Claude Code 2.1.353); a terminal session may.

The Sinaleiro:

- listens only on `127.0.0.1`, accepts only `POST` on that path with
  `content-type: application/json`, and answers `200` with `{}` before any work. The empty answer
  approves and denies nothing;
- takes an event of the session `sinaleiro-test` as its own test: it shows the test cards and nothing
  else (see "Connection");
- drops events from headless runs (the header starts with `sdk-`). An event without the header
  counts as a watched session. A `claude -p` started from inside a VS Code session inherits
  `CLAUDE_CODE_ENTRYPOINT=claude-vscode` from it, so it is not recognized as headless and its
  notices show;
- reads the session title from the session's history file (`transcript_path`): the last
  `custom-title` line, else the last `ai-title`, else the project folder. It reads only the
  session's own file (`<session_id>.jsonl`) inside the `projects` folder of a Claude Code profile. A
  session that gets a title later is read again at its next event;
- takes as the project folder the one the session started in, also from the history file: the first
  `cwd` in it that matches the name of the folder the file is in, where Claude Code writes the path
  with `-` in place of every character that is not a letter or a digit. The event's own `cwd` follows
  the session's `cd` commands, often out of the project, and counts only while the history does not
  say;
- names the project after that folder. A session inside a Claude Code worktree
  (`<project>\.claude\worktrees\<name>`) is named after the project the worktree is of, not after
  the worktree;
- with the port taken by another program, stays deaf, says so on the icon and tries again every 60
  seconds.

### Events

The rules are the Stream Deck plugin's, measured on Claude Code 2.1.348.

| Event | Filter | Effect |
| --- | --- | --- |
| `PermissionRequest` | any | pending permission for the agent; for `AskUserQuestion`, which also asks for permission right after its `PreToolUse`, the pending question stays a question |
| `PreToolUse` | `AskUserQuestion` | pending question for the agent |
| `Elicitation` | any | pending question (an MCP server asks for data) |
| `PostToolUse`, `PostToolUseFailure` | any | removes the agent's pending permission with the same tool and the same input, and the pending `AskUserQuestion` question |
| `ElicitationResult` | any | removes the agent's pending question |
| `UserPromptSubmit` | any | removes the main conversation's pending notice and the session's done notice |
| `Stop` | any | removes the main conversation's pending notice and shows a done notice |
| `SubagentStop` | any | removes that subagent's pending notice and, unless its `agent_type` is empty, as in Claude Code's own helpers, shows a subagent notice |
| `Interrupt`, `StopFailure` | any | removes everything from the session (Esc; API error) |
| `SessionEnd` | any | removes everything from the session |

`Notification` is left out: it repeats the permission about 6 seconds later and the done notice a
minute later.

Each agent (the main conversation or a subagent, by `agent_id`) has at most one pending notice. A new
notice from the same agent replaces its card in place, with the kind's sound. Each session has at
most one done notice: a new one replaces the previous. So does each subagent with its subagent
notice, which `UserPromptSubmit` and `Stop` leave alone: the subagent's report reaches the main
conversation as a prompt, right after `SubagentStop`.

## The card

By default, a dark card with the border and the left stripe in the kind's color, as in the approved
prototype (`prototype/CardPrototype.cs`) and in `docs/screenshot.png`. The look can be changed (see
"Appearance").

| Kind | Color | Icon |
| --- | --- | --- |
| Permission | `#facc15` | triangle with `!` |
| Question | `#f97316` | circle with `?` |
| Done | `#22c55e` | circle with a check mark |
| Subagent | `#a78bfa` | a robot's head |

Content, top to bottom:

1. The kind's word, in its color; the project folder, in gray; and, on the right, how long ago the
   notice arrived ("now", "3 min ago"), refreshed every minute.
2. The session title, emphasized, on one line, cut with an ellipsis.
3. The detail, in up to three lines, or as many as the settings say:

| Notice | Detail |
| --- | --- |
| Permission for `Bash` or `PowerShell` | the explanation Claude gave the command (`description`), if any, and the command in code font, in all the lines but one |
| Permission for `Edit`, `Write` or `NotebookEdit` | "Edit" and the file name, with the folder in gray |
| Permission for `WebFetch` | the address |
| Permission for `WebSearch` | what it will search |
| Permission for an MCP server tool (`mcp__server__tool`) | "server · tool" |
| Permission for another tool | the tool name |
| Question (`AskUserQuestion`) | the first question's text and, on the line below, the options separated by " · ". With more than one question, " · +N questions" at the end |
| MCP server question (`Elicitation`) | the server's message |
| Done | the start of the last answer (`last_assistant_message`), without formatting symbols |
| Subagent | the start of the subagent's report (`last_assistant_message`), without formatting symbols, and, in gray, the subagent's name: its task when the event lists it in `background_tasks`, else its type |

With a single line of detail, the command or the text stays, and the gray part (folder, options) goes
away. With four or more, the gray part may take two.

Every detail field is cut at 1,500 characters before layout. The card has little empty space above
and below and grows only as much as the text needs, from the minimum height up.

Permission and question cards pulse the glow while on screen. Done and subagent cards do not pulse.

### Appearance

The **Appearance** section of the settings changes every card at once. While it is open, one sample
card of each kind that is turned on stays in the stack, without sound or expiry, and follows each change. Real notices
of the same urgency go before the samples.

| Setting | Values | Default |
| --- | --- | --- |
| Theme | Automatic (Windows' app theme), Dark, Light | Dark |
| Highlight | Thin border; Full color (the whole card in the kind's color, dark text); Blinking frame (a thick border that pulses on permission and question); Tinted background | Thin border |
| Glow around the card | on or off, with any highlight | on |
| Icon | Large, Medium, Small; a smaller icon gives its width to the text | Large |
| Font | Segoe UI, Arial, Bahnschrift, Calibri, Cambria, Consolas, Georgia, Tahoma, Trebuchet MS, Verdana: ten that ship with Windows. Commands stay in code font | Segoe UI |
| Text size | 100% to 200%; header, title, detail, command, clock and "×" grow together, in the same proportion, and the icon keeps its own setting | 100% |
| Lines of text | 1 to 10 lines of detail, at most | 3 |
| Width | 384 to 800 px | 384 px |
| Minimum height | the text's, or 90 to 300 px; a card grows past it when the text needs | the text's |

The card is opaque, and its text uses ClearType when Windows has it on. Sizes are in Windows' scaled
pixels.

## The stack

- Cards sit in the bottom-right corner of the primary monitor's work area, above the taskbar. When
  the screen changes (a monitor plugged or unplugged, a remote desktop session starting or ending),
  the cards move to the new corner.
- The newest enters at the bottom, sliding in from the right, and pushes the others up.
- Up to four cards show, or fewer when tall cards would not fit the screen's height; one always
  shows. With more notices, pending ones go first: the newest pending ones, then the
  newest done ones, then the newest subagent ones, up to that number. The chosen ones stay in arrival order, and a "+N" label above them
  counts the hidden ones. When a card leaves, the next in line enters.
- A subagent card is indented, because a subagent belongs to a session: it starts 30 pixels to the
  right of the others and is that much narrower, in the stack and in the history. A connector in its
  color comes down on its left and turns into it. It reaches the card above only when that card is
  of the same session, so that it never ties a subagent to another session's card; otherwise it
  starts at the subagent card's own top. Subagents of one session in a row share one trunk.
- When a card leaves, the ones above move down to fill its place.
- A new pending notice from the same agent changes its card's content without moving it, if the
  card is on screen. If it is hidden, the new notice counts as just arrived.
- A new done notice from the same session removes the previous one and enters at the bottom, as just
  arrived.
- Cards live only in the program's memory. If it closes or crashes, the cards on screen are lost,
  and later notices appear when it comes back (see "Crash").
- A card appears without taking focus from the window in use and does not show on the taskbar or in
  Alt+Tab.

## The click

- Clicking the card of a VS Code session (header `claude-vscode`):
  1. brings to the front the VS Code window that has the project folder open: the folder the session
     started in (see "How a notice arrives") or the closest one above it. The window is recognized by
     the root folder name in its title, which VS Code puts there by default (`${rootName}` in
     `window.title`); folders, not `.code-workspace` files. Two windows with folders of the same name
     count as none;
  2. opens the link `vscode://anthropic.claude-code/open?session=<session_id>`, which the Claude
     Code extension handles by bringing the session's tab to the front;
  3. removes the card.

  Measured: Windows lets the program bring the window to the front right after a click on a card
  that never takes focus, and the link, opened right after, goes to that window, whether the
  session's tab is already open there or not.
- With no VS Code window for that folder, the click only removes the card, so the session never
  opens in the wrong window.
- On a terminal session's card, the click only removes the card.
- An "×" appears in the card's corner on hover and removes the card without opening anything.
- A clock appears in the bottom-right corner, away from the "×" (see "Remind me again").
- Removing the card answers nothing to the session: the notice stays in VS Code.

## Remind me again

Hovering a card shows a clock in its bottom-right corner. Clicking it opens four choices to its left,
over the text: 3, 5, 10 or 15 minutes; clicking it again closes them. Choosing one takes the card off the screen; when the time is up, the card
comes back at the bottom of the stack, with its kind's sound and a new expiry. Its age still counts
from the notice's arrival.

- If the session moves on in the meantime (answered in VS Code, interrupted, ended, a new prompt),
  the reminder is cancelled, by the same rules that remove a card.
- A new request from the same agent shows at once.
- A card waiting to come back does not count in "+N", but the program does not switch to a new version
  until it does.
- If Windows quiet mode is on when the time is up, the card comes back when the quiet ends.

## Active sessions

A left click on the notification area icon, or **Active sessions** in its menu, opens a panel in the
corner of the screen with every watched session the Sinaleiro heard from: its title, its project,
its state and how long it has been in that state. With cards on screen, the panel opens beside them.
**A click on the icon opens**, in the General section of the settings, makes the left click open the
History instead.

| State | When |
| --- | --- |
| Waiting for you | a permission or a question of the session, from the main conversation or a subagent, was raised, and the events that end it (see "Events") have not come |
| Stopped | the session's last event of its own was `StopFailure` |
| Working | a prompt was sent, a tool ran, or the turn ended with a background task still running: `Stop` lists it as running in `background_tasks` |
| Idle | the turn ended with no background task running, or the user interrupted it |

Waiting for you wins over the other three.

Each row opens with the mark of its state:

| Row | Mark |
| --- | --- |
| Waiting for a permission | the permission card's icon, in its yellow, pulsing |
| Waiting for an answer | the question card's icon, in its orange, pulsing |
| Stopped | a red circle (`#ef4444`) with an "×" |
| Working | a sky blue ring (`#38bdf8`) with an arc that turns |
| Idle, while the session's last done notice holds | the done card's icon, in its green |
| Idle otherwise (interrupted, or never finished a turn) | a gray ring (`#808894`) with a pause sign |

The marks keep still while Windows has its animation effects turned off.

The panel has one set of colors, the cards': its rows have the card's surface and its text the
card's ink, for the theme in use, and a waiting row is marked in the color of what it asks, as the
card and the icon's lamps are. Its button, its tabs and its check boxes use sky blue (`#38bdf8` on
dark, `#0369a1` on light), not the Windows accent color.

- The state follows the events, not the cards: a card dismissed, set to come back later or expired
  leaves its session waiting until Claude Code says it moved on.
- A session enters at its first event, so one that was open before the Sinaleiro started shows at its
  next event; the empty panel says so. It leaves on `SessionEnd`, or after 4 hours without an event:
  a session killed without `SessionEnd` never says goodbye. Headless runs are not listed.
- The title and the project are the cards' (see "How a notice arrives"), read again at each prompt
  of the session. The rows use the cards' font and grow with the cards' text size (see
  "Appearance"): title, state, request and command together, in the same proportion.
- While a session has subagents running, its row ends with them, in every layout: one line each,
  indented under the session, with the subagent card's robot and the subagent's name in gray. See
  "Subagents in a row", below.
- The row of a waiting session carries what it asks, as its card does: the detail of the oldest
  request the session still has open, in up to two lines of text, one of command and one of gray.
- Clicking the row of a VS Code session leads to it, as "The click" says, and closes the panel. A
  terminal session's row does nothing.
- While a VS Code session waits, a button above the rows leads to the one that has waited the
  longest.
- The foot says how long sessions waited for the user since the program started: the sum of the time
  each one spent waiting.
- The panel refreshes every 2 seconds while open. Esc, the "×" or a click anywhere else closes it.
- The panel can be dragged by its bar, or by any empty part of it, and resized by its edges. From
  then on it opens where it was left and at that size, with its rows and cards as wide as it is,
  instead of in the corner at the size of its content. A double click on its bar sends it back to
  the corner. A place that is on no screen anymore gives way to the corner too.
- A button on the bar, **Open in window mode**, turns the panel into a regular window that stays
  open (see "Window mode").

**Sessions panel**, in the General section of the settings, chooses how the sessions are laid out:

- **By project**, the default: one group for each project folder, with its count. Projects with a
  waiting session come first, then the ones with a stopped, a working and an idle one, and by name
  within each. Each row says its state.
- **By state**: one group for each state, in the order of the table above, with its count.
- **List**: one row after the other, in the order of the table above; within a state, the longest
  wait first, and for the other states the latest change first.
- **Sessions and history together**: the sessions as compact lines, and the history under them in the
  same panel.

The first three have two tabs at the bottom, Active sessions and History. Together has no tabs, only
its title at the top.

Measured on Claude Code 2.1.355, with headless sessions: a `Stop` that leaves a background subagent
running lists it in `background_tasks`, and the `Stop` after its report lists none; a subagent
handing its report back fires `UserPromptSubmit`; and `SessionStart` does not arrive through an
`http` hook, so the panel needs no hook entry of its own and cannot take the title from that event.

### Subagents in a row

A subagent is named by the task Claude gave it (`description`), when an event has told it, else by its
type (`agent_type`), else "Subagent". Those of the same name share a line: "Explore ×2". Past six
lines, the first five stay and the last one counts the rest: "+7".

| Event | Effect on the session's subagents |
| --- | --- |
| `PostToolUse` of `Agent`, with the status `async_launched` | the background subagent it launched enters, with its task |
| any other event with an `agent_id` | that subagent enters, with its type, if it was not there |
| `PostToolUse` of `SubagentHandback` | nothing: it arrives after the subagent has stopped |
| `SubagentStop` | that subagent leaves |
| `Stop` | only the ones listed as running in `background_tasks` stay |
| `Interrupt`, `StopFailure` | all leave; one that still runs comes back at its next event |

A subagent with no event for 15 minutes leaves too, unless it waits for the user: by default no command
runs that long, and one that was stopped says nothing.

Measured on Claude Code 2.1.355, with headless sessions: a subagent stopped by `TaskStop` fires no
`SubagentStop`, and the next `Stop` no longer lists it. A foreground subagent is announced only by
`SubagentStart`, which the Sinaleiro does not ask for, so it enters at its first tool.

## Window mode

The panel has two forms. As it opens from the icon it is passing: it closes at a click anywhere
else. In window mode it is a regular Windows window that stays open, for keeping the sessions in
sight all day: it shows on the taskbar and in Alt+Tab, can be resized, minimized and maximized, and
fits Windows' Snap and tools such as FancyZones like any other window. It lays the sessions out as
**Sessions panel** says, with the same tabs.

Its title bar is the Sinaleiro's own, in the panel's colors and flush with the rest of the window:
the icon and the name on the left, and Minimize, Maximize or Restore, and Close on the right. It
behaves as Windows' does: dragging it moves the window, a double click maximizes it, and a right
click opens the window's menu. Hovering Maximize does not show Windows 11's snap layouts (see
`LIMITS.md`).

Three things turn window mode on and off, and they are always in step: the button on the panel's
bar (**Open in window mode**, and **Leave window mode** once in it), **Window mode** in the General
section of the settings, and **Window mode** in the icon's menu. Leaving by the button opens the
passing panel in its place.

The two forms keep a place and a size each. The first time the button turns window mode on, the
window opens where the panel is; after that it opens where the window was last left, and the
passing panel keeps opening in its own place.

- While the window is open and not minimized, the cards stay off the screen. A notice still
  plays its sound when it arrives, enters the history and counts its expiry from then, as if its
  card were on screen, and the icon keeps telling what waits.
- With the window closed or minimized, the cards come back at once, without sound: the pending
  notices and the done ones whose expiry has not run out. This is the safety rule: a notice is never
  left with neither a panel nor a card to show it.
- A window behind another one, or on another virtual desktop, still counts as in sight: the
  sound and the icon are what tell then. **Always on top**, on the bar that holds the tabs or the
  title, keeps it above the other windows.
- The test cards and the Appearance samples show regardless, and while one of them is on screen the
  other cards show too.
- The row of a waiting session carries its whole request: the detail of "The card", with no limit of
  lines.
- The row of a session that finished its turn carries the start of its last answer, in up to three
  lines, until the session moves on (a new prompt, an interruption, its end).
- Its text is the size of the cards' until **Customize the window mode too**, in the Appearance
  section of the settings, is checked. Then **Text size in window mode**, from 100% to 200%,
  starts at the cards' size and changes the session rows of the window alone, and **Apply to
  the History cards too** takes the cards of its History tab along. Unchecked again, the window
  follows the cards. The passing panel always follows the cards.
- The rows and the history cards take the window's width. Clicking one leads to the session, as "The
  click" says, and leaves the panel open.
- In window mode, a left click on the icon brings the window to the front on the tab it
  was showing, opening it again if it was closed and restoring it if it was minimized. **Active
  sessions** and **History** in the menu bring it on their tab. The passing panel does not open.
- Closing the window leaves window mode on: the cards come back, and the icon brings the window
  back. Leaving window mode closes it.
- The window remembers its place, its size, whether it was minimized or maximized and whether it was
  closed, and comes back the same way at the next start. A place that is on no screen anymore gives
  way to the middle of the primary monitor.

## History

The History tab of the panel, or **History** in the icon's menu, shows the last 50 notices, newest
first, as the same cards, without glow or pulse.

- A notice enters the history when it arrives, even if Windows quiet mode holds it. Kinds turned off
  in the settings do not enter.
- Above the cards: a search box, which looks for its text in the title, the project and the detail
  of each notice, whatever the case; one check box for each kind, the subagent's only while the
  history has one; a list of the projects in the
  history; and **Clear history**, which empties it. With notices in the history and none matching,
  the panel says so.
- Clicking the card of a VS Code session leads to the session, as "The click" says, closes the panel
  and removes that notice's card if it is still on screen. A terminal session's card does nothing.
- Esc, the "×" or a click anywhere else closes the panel.
- The history and the sessions live only in memory: they start empty each time the program starts,
  updates included.

## Expiry

Each kind has its own: never, 5 s, 10 s, 15 s, 30 s, 1 min, 2 min or 5 min. It starts counting
when the card enters the screen. With the mouse over the card, the count stops and resumes when the
mouse leaves.

A card that will expire shows the time it has left as a thin bar under its text, over a faint track
of the same color: the color of the card's icon. The bar starts full, shrinks to the left at an even
pace, stands still with the mouse over the card, and the card leaves when it empties. A card that
never expires has no bar, and neither do the cards of the history and the samples of the Appearance
section.

While window mode keeps the cards off the screen, the count starts when the notice arrives (see
"Window mode").

"Never" holds even for a session that died without saying so (terminal killed, VS Code frozen):
its card stays until clicked. The Stream Deck plugin drops a pending notice after two hours; the
Sinaleiro does not.

| Kind | Default |
| --- | --- |
| Permission | never |
| Question | never |
| Done | 15 s |
| Subagent | 15 s |

## Sound

One sound per kind, played when the card enters: Knock (permission), Chime (question), Ping (done)
and Bubble (subagent), the same tones as the Stream Deck plugin, or Alarm or none. The sounds are
built into the program. A kind turned off in the settings shows no card and plays no sound. The
subagent's starts turned off, because a session may run dozens; the others start on.

One volume holds for every kind, from 0% (silent) to 100% (the loudest the program can play), in
steps of 5; it starts at 75%, about as loud as the plugin. The scale follows the ear, close to
Windows' own: half the slider is 12 dB below the loudest, and 10% is 40 dB below. It applies on top of
the volume Windows gives the program, which the Sinaleiro never changes.

## Windows quiet mode

While Windows tells programs that the user is busy (an app in full screen, a full-screen game or
presentation mode), the Sinaleiro shows no card and plays no sound. Do not disturb turned on by hand
is left out: Windows offers no documented way to read it. Cards on screen leave it. Notices keep arriving and leaving by the usual
rules.

When the quiet ends, the pending notices and the last done notice of each session that still hold
enter by the stack rules, with one sound only: the most urgent card's (permission, then question,
then done, then subagent). Each card's expiry counts from then, and the age shown on it is the notice's arrival.

## Crash

If the Sinaleiro crashes, it reopens itself within a few seconds, without the cards that were on
screen. On the third crash within 10 minutes, it gives up until the next sign-in and says so in a
Windows notification. "Quit" in the menu and ending it in Task Manager do not count as crashes.

## Settings

The notification area icon has a menu, in the panel's colors for the cards' theme, with a symbol
beside each entry and, where Windows has them, rounded corners. Its first line says what the
icon's tooltip says, in the color of what the icon tells: green while it listens, the yellow or the
orange of what the sessions ask, red with the port taken. Clicking that line does what a left click
on the icon does. Then:

- **Active sessions** opens the panel of sessions. A left click on the icon opens it too, unless
  the settings say History (see "Active sessions").
- **History** opens the same panel on the history (see "History").
- **Window mode** turns window mode on or off, with a check mark while it is on (see "Window
  mode").
- **Settings…** opens the settings window.
- **Test cards** shows a sample card of each kind that is turned on, with its sound.
- **Quit** closes the program until the next sign-in.

The icon's tooltip says whether the Sinaleiro is listening or the port is taken. While sessions wait
for the user (see "Active sessions"), the tooltip says how many, and the traffic light keeps lit only
the lamps of what they ask: the yellow one for a permission, the orange one for a question. The other
lamps go dark until no session waits.

The settings window follows Windows: light or dark with Windows' app theme and the Windows accent
color on its controls. Its title bar is the Sinaleiro's own, as window mode's is (see "Window
mode"), in the window's colors, and so is the welcome's, which has no Maximize. Its background is opaque, so its text uses
ClearType when Windows has it on, as the cards' does. It changes with Windows while open, and in a
high contrast theme it uses that theme's colors. It carries the program's icon, can be resized down to a minimum size and
scrolls when its content is taller than the window, which never opens taller than the screen's work
area.

A list on the left leads to five sections; each change applies at once.

**Notifications**:

- one row per kind: show (yes or no), sound (list and a play button) and expiry (list);
- **Volume** of the sounds (see "Sound"). When the slider rests, the first kind's sound plays at the
  new volume: the permission's or, if it is None, the question's, then the done's.

**Appearance**: theme, highlight, glow, icon, font, text size, lines, width and minimum height of the
cards (see "Appearance" under "The card"), and, apart from them, the window mode's own text size
(see "Window mode").

**Connection**: whether Claude Code's events reach the Sinaleiro, what to do when they do not, and
the test cards (see "Connection" below).

**General**:

- **Language**: Automatic (Windows), Português, English or Español (see "Language");
- **Sessions panel**: how the active sessions are laid out (see "Active sessions");
- **Window mode**: the sessions in a regular window, in place of the cards (see "Window mode");
- **A click on the icon opens**: Active sessions, the default, or History;
- **Start with Windows**, only on a standalone copy (see "Installation and updates"). Checked, the
  program starts at sign-in from where it is. Unchecking it takes the program out of the sign-in;
- **Keep the icon in sight**, with a button that opens the taskbar page of Windows' settings, where
  the icon can be taken out of the overflow. Windows 11 keeps a new icon there, and a program cannot
  pin its own;
- at the end and apart from the rest, **Uninstall…** (see "Uninstall").

**About**: the icon, the name, the line that names the traffic light (Claudio), the version and build
date, the update status (see "Installation and updates"), one sentence
on what the program does, the repository link, "Made by Felipe Drummond · devensor.dev" and, below,
the Porto Alegre skyline (the Guaíba bridge, the Gasômetro, the Santa Cruz building, the Cathedral
and the Dores church) drawn in lines, with no shading, dark gray (`#3b3b3b`) in the light theme and white in
the dark one, and "made in Porto Alegre" under it.

The first start on a Windows account opens the welcome (see "Welcome"). On a later start with hook
entries missing, or with a file that cannot be read, the settings window opens by itself on
Connection.

Settings live in `%APPDATA%\claudio-o-sinaleiro\settings.json`, one per Windows user. The first
start writes that file. The places and sizes of the panel and of its window are kept there too.

Only one Sinaleiro runs in a Windows session. Starting the executable while one runs closes the new
one and makes the running one open its settings window: that is the way to the settings when the
icon is out of sight. A start at sign-in and a version taking over from another open nothing. The
sign-in start is told by the `--startup` argument, which the Start with Windows value and the
installed copy's sign-in task carry, and the takeover by `--succeeds`.

### Welcome

The first start on a Windows account (the Sinaleiro has no settings file yet) opens a window of its
own with three numbered steps:

1. **Connect to Claude Code**: the status and the buttons of the Connection section;
2. **See the test cards**: the test of the Connection section;
3. **Keep the icon in sight**: where the icon lives, why Windows hides it, and the button that opens
   the taskbar page of Windows' settings.

**Done** closes it, and so does the window's close button at any step. It does not come back: a user
who already has a settings file never sees it.

### Connection

The section says in one sentence whether Claude Code's events reach the Sinaleiro, with a dot beside
it: green when connected, yellow when the next step is the user's, red otherwise. Each state has at
most one main button. The first row of this table that applies is the state:

| State | When | Main button |
| --- | --- | --- |
| Settings cannot be read | Claude Code's user settings are not a JSON object, or their `hooks` is not an object | Open file |
| Claude Code not found | the folder of that file does not exist | How to install Claude Code, which opens its setup page |
| Blocked by the organization | Claude Code's managed settings turn on `allowManagedHooksOnly`, or list `allowedHttpHookUrls` and no pattern there or in the user's own list matches the Sinaleiro's address | none; the hint says whom to ask |
| Not connected | no entry in the file points to the Sinaleiro's address | Connect to Claude Code |
| Needs repair | fewer than the 12 events count as installed (see "Hook entries") | Repair |
| Hooks turned off | the file has `"disableAllHooks": true` | Open file |
| Port taken | the Sinaleiro is not listening | none; it tries again every minute |
| Connected, events arriving | an event arrived since the program started | none; it says how long ago the last event arrived and the folder of the session that sent it |
| Connected, no event yet | none of the above | none; the hint says to reopen sessions that were already open, and that `http` hooks need Claude Code 2.1.63 or newer |

An event from a headless run counts as arrived, and the Sinaleiro's own test does not. The status
refreshes every 2 seconds while the window is open.

The managed settings are read from `managed-settings.json` and `managed-settings.d\*.json` in
`%ProgramFiles%\ClaudeCode`, from `remote-settings.json` beside the user settings, and from the
`Settings` value of `HKLM\SOFTWARE\Policies\ClaudeCode`, or of the same key under `HKCU` when none of
the others exists. Claude Code skips in silence an `http` hook whose address is not allowed (measured
on 2.1.355), so without this state the window would say connected while no notice arrived.

Below the status:

- **See what will be written**, while not connected or in need of repair, shows the entries and the
  file they go into, with **Copy** for a user who prefers to paste them by hand;
- **Open file**, when the file exists, opens Claude Code's user settings in the program Windows uses
  for `.json` files, or in Notepad when there is none;
- **Remove hooks**, when the file has an entry of the Sinaleiro, removes them and leaves the program
  installed (see "Hook entries");
- **Details** shows how many of the 12 events are installed and the path of the file.

A second card has **Show test cards**. It posts a test event to the Sinaleiro's own port, as Claude
Code does, and the sample cards of each kind, with their sounds, show when that event arrives: the
test proves the listener, and not only the drawing. With the port taken the test is not sent, and the
window says so; it also says when the event could not be sent, with the reason, or did not arrive
within 3 seconds. **Test cards** in the icon's menu shows the same cards without going through the
port.

### Hook entries

The file is Claude Code's user settings: `settings.json` in `%CLAUDE_CONFIG_DIR%`, or in
`%USERPROFILE%\.claude` without that variable. An event counts as installed when one of its groups
fires for it (no matcher or `*`; on `PreToolUse`, also a matcher that lists `AskUserQuestion`) and
holds an `http` entry to the Sinaleiro's address with the entrypoint header and its allowed variable.

**Connect to Claude Code** and **Repair** read the file and, for each event:

- an entry to the Sinaleiro's address that is wrong is replaced in place by the right one;
- an event with no entry gets a group of its own at the end of its list;
- everything else stays as it was: other hooks, other keys, the order of the groups.

**Remove hooks** takes the Sinaleiro's entries out, along with any group or event they leave empty,
and leaves everything else as it was. Uninstall does the same (see "Uninstall").

Each of them writes only when something changed. Before writing, it keeps the previous file as
`settings.json.bak`; the new file is indented with two spaces, in UTF-8 without a byte order mark. A
file that is not a JSON object, or whose `hooks` is not an object, is never rewritten: the window
says so. Sessions already open may need to be reopened to send the events. No button restores the
`.bak`: every write replaces it, so after a second write it no longer holds the user's original.

## Language

The interface speaks Portuguese, English or Spanish. On Automatic, the default, it follows the
Windows display language: Portuguese for `pt-*`, Spanish for `es-*` and English for everything else.
The Language list in the settings fixes one of the three. The menu, the tooltip and the window change
at once; cards already on screen keep the language they arrived in. All interface text comes from one
table per language (see "Texts"); the program's name is the same in all three.

## Installation and updates

There are two ways to have the Sinaleiro, both for the current Windows user and without
administrator rights.

**Standalone copy.** `Sinaleiro.exe` from the repository's Releases page, run from wherever it was
saved. It is not signed, so Windows SmartScreen asks for confirmation the first time ("More info",
then "Run anyway"). It offers new releases (see below). The first time it
runs on a Windows account (no settings file yet), it turns Start with Windows on and shows the
welcome.

**Installed copy.** One command, run from a clone of the repository:

- builds the program from the repository's `main` on GitHub and runs its tests. A build or a test
  that fails leaves the previous version running;
- makes the Sinaleiro start at sign-in;
- every 10 minutes, fetches `main` again and, when it changed, builds and tests the new version.
  Work that has not been pushed never goes live. The new version takes over when the Sinaleiro holds
  no notice, neither on screen, nor held by Windows quiet mode, nor waiting to come back, so a waiting request is never lost.

A copy counts as installed when the installation's version pointer
(`%LOCALAPPDATA%\claudio-o-sinaleiro\current.txt`) exists. Its settings window does not offer Start
with Windows: the installation already starts it at sign-in. Its first start shows the welcome too,
and its About section says "This copy updates by itself, every 10 minutes".

Under that sentence, the About section of an installed copy says what the last check found: "You
have the latest version", with how long ago the check ran; "A new version is installed", while it
waits to take over; that the new version failed its tests; or "Could not check", when GitHub did not
answer. **Check for updates** runs the same check at once, without waiting for the 10 minutes. The
button is off and the line says "Checking…" until the check ends, which takes a few minutes when
there is a new version to build and test. Each check, by the clock or by the button, leaves its
result and its time in `%LOCALAPPDATA%\claudio-o-sinaleiro\last-check.txt`. If the update task no
longer exists, the line says so and tells to run `install.ps1` again.

### Updates of a standalone copy

A standalone copy whose version is a release (`vX.Y.Z`) asks GitHub for the latest release at start
and every 6 hours. When the latest is newer, a Windows notification says "Version X of the Sinaleiro
is available"; clicking it opens the About section, which shows "New version: X" and **Update now**.
Nothing is downloaded before that click. Then the program:

1. downloads the release's `Sinaleiro.exe` beside its own file and checks that its version is the
   one offered;
2. renames its own file to `Sinaleiro.exe.old` and puts the download in its place, or puts its own
   file back if that fails;
3. starts the new version and closes as soon as no card is waiting, as the installed copy does; the
   new version deletes the `.old` file.

A failure (no network, a folder without write permission) shows "Could not update" with the reason,
and the old version keeps running. Builds that are not releases (installed copies, development
builds) never ask GitHub.

While no newer release is known, the About section of such a copy has **Check for updates**, which
asks GitHub at once. The button is off and the line above it says "Checking…" until the answer
comes. Then the line says "You have the latest version", with how long ago GitHub last answered, or
"Could not check", with the reason: no network, GitHub's limit of 60 such requests per hour for each
address, or an answer that is not a release with `Sinaleiro.exe`. The automatic checks write the same
line, so a check that failed at start is told there. When a newer release is found, the offer takes
the place of the button.

### Uninstall

**Uninstall…** asks for confirmation and then:

- takes the program out of Start with Windows;
- removes the Sinaleiro's hook entries from Claude Code's user settings, keeping the previous file as
  `settings.json.bak`, along with any group or event they leave empty;
- deletes `%APPDATA%\claudio-o-sinaleiro`;
- on an installed copy, deletes the two scheduled tasks and `%LOCALAPPDATA%\claudio-o-sinaleiro`; on a
  standalone copy, deletes its own file and, when no installed copy shares the machine,
  `%LOCALAPPDATA%\claudio-o-sinaleiro`;
- closes. Files in use are deleted a few seconds after it closes.

The clone an installed copy was built from stays.

**Releases.** `release.ps1 vX.Y.Z`, run from a clean clone whose `main` matches GitHub's and whose
tests passed there, pushes the tag `vX.Y.Z`. GitHub then builds the program with that version on a
hosted Windows machine, runs the tests and, only if they pass, creates the release with
`Sinaleiro.exe`, a `SHA256SUMS.txt` with its checksum, a build attestation saying which commit and
workflow produced the file, and that version's section of `CHANGELOG.md` as its notes. A version
without a section is not released. The version shown in About is the release tag, or the commit for
an installed copy.

## Texts

| Text | pt | en | es |
| --- | --- | --- | --- |
| Program name | Sinaleiro | Sinaleiro | Sinaleiro |
| Permission word | PERMISSÃO | PERMISSION | PERMISO |
| Question word | PERGUNTA | QUESTION | PREGUNTA |
| Done word | CONCLUÍDO | DONE | LISTO |
| Subagent word | SUBAGENTE | SUBAGENT | SUBAGENTE |
| Age under a minute | agora | now | ahora |
| Age in minutes | há {n} min | {n} min ago | hace {n} min |
| Age in hours | há {n} h | {n} h ago | hace {n} h |
| File edit | Editar {arquivo} | Edit {file} | Editar {archivo} |
| More questions | +1 pergunta / +{n} perguntas | +1 question / +{n} questions | +1 pregunta / +{n} preguntas |
| Menu | Sessões ativas · Histórico · Modo janela · Ajustes… · Testar cartões · Sair | Active sessions · History · Window mode · Settings… · Test cards · Quit | Sesiones activas · Historial · Modo ventana · Ajustes… · Probar tarjetas · Salir |
| Clock's tooltip | Lembrar de novo em… | Remind me again in… | Recordar de nuevo en… |
| Empty history | Nenhum aviso desde que o Sinaleiro abriu. | No notice since the Sinaleiro started. | Ningún aviso desde que se abrió el Sinaleiro. |
| History search | Buscar no histórico | Search the history | Buscar en el historial |
| History, every project | Todos os projetos | All projects | Todos los proyectos |
| Clear button | Limpar histórico | Clear history | Borrar historial |
| History, nothing matches | Nenhum aviso com esse filtro. | No notice matches this filter. | Ningún aviso con ese filtro. |
| Sessions panel | Sessões ativas | Active sessions | Sesiones activas |
| Session states | Esperando você · Parada · Trabalhando · Ociosa | Waiting for you · Stopped · Working · Idle | Esperándole · Detenida · Trabajando · Inactiva |
| Session states, as groups | Esperando você · Paradas · Trabalhando · Ociosas | Waiting for you · Stopped · Working · Idle | Esperándole · Detenidas · Trabajando · Inactivas |
| No session | Nenhuma sessão por enquanto. Uma sessão que já estava aberta aparece no próximo evento dela. | No session yet. A session that was already open shows at its next event. | Ninguna sesión por ahora. Una sesión que ya estaba abierta aparece en su próximo evento. |
| Button to the longest wait | Ir para a que espera há mais tempo | Go to the one waiting the longest | Ir a la que más tiempo lleva esperando |
| Time waited | Espera por você desde que o Sinaleiro abriu: {tempo} | Time waiting for you since the Sinaleiro started: {time} | Espera por usted desde que se abrió el Sinaleiro: {tiempo} |
| Tooltip, listening | Sinaleiro: ligado | Sinaleiro: on | Sinaleiro: encendido |
| Tooltip, port taken | Sinaleiro: porta 47822 ocupada por outro programa | Sinaleiro: port 47822 is in use by another program | Sinaleiro: puerto 47822 en uso por otro programa |
| Tooltip, sessions waiting | Sinaleiro: {n} esperando você | Sinaleiro: {n} waiting for you | Sinaleiro: {n} esperándole |
| Settings rows | Permissão · Pergunta · Concluído · Subagente | Permission · Question · Done · Subagent | Permiso · Pregunta · Listo · Subagente |
| Settings columns | Mostrar · Som · Expira em | Show · Sound · Expires after | Mostrar · Sonido · Caduca tras |
| Play button | Ouvir | Play | Escuchar |
| Sounds | Batida · Sino · Ping · Alarme · Bolha · Nenhum | Knock · Chime · Ping · Alarm · Bubble · None | Golpe · Campana · Ping · Alarma · Burbuja · Ninguno |
| Volume label | Volume | Volume | Volumen |
| Expiry "never" | Nunca | Never | Nunca |
| Crash notice | O Sinaleiro caiu três vezes em 10 minutos e fica fechado até o próximo login. | The Sinaleiro crashed three times in 10 minutes and stays closed until the next sign-in. | El Sinaleiro falló tres veces en 10 minutos y queda cerrado hasta el próximo inicio de sesión. |
| Update failed notice | A versão nova do Sinaleiro não passou nos testes; a anterior continua. | The new version of the Sinaleiro failed its tests; the previous one keeps running. | La nueva versión del Sinaleiro no pasó las pruebas; sigue la anterior. |
| Test card question | Qual opção fica? | Which option stays? | ¿Qué opción queda? |
| Test card answer | Tudo pronto: os cartões funcionam. | All set: the cards work. | Todo listo: las tarjetas funcionan. |
| Sections | Notificações · Aparência · Conexão · Geral · Sobre | Notifications · Appearance · Connection · General · About | Notificaciones · Apariencia · Conexión · General · Acerca de |
| Appearance rows | Tema · Destaque · Brilho em volta do cartão · Ícone · Fonte · Tamanho da letra · Linhas de texto · Largura · Altura mínima | Theme · Highlight · Glow around the card · Icon · Font · Text size · Lines of text · Width · Minimum height | Tema · Resalte · Brillo alrededor de la tarjeta · Icono · Fuente · Tamaño de la letra · Líneas de texto · Ancho · Altura mínima |
| Themes | Automático (Windows) · Escuro · Claro | Automatic (Windows) · Dark · Light | Automático (Windows) · Oscuro · Claro |
| Highlights | Borda fina · Cor cheia · Moldura que pisca · Fundo tingido | Thin border · Full color · Blinking frame · Tinted background | Borde fino · Color pleno · Marco parpadeante · Fondo teñido |
| Icon sizes | Grande · Médio · Pequeno | Large · Medium · Small | Grande · Mediano · Pequeño |
| Minimum height unset | a do texto | fits the text | la del texto |
| Appearance note | Os cartões de exemplo no canto da tela mudam junto com os ajustes. | The sample cards in the corner of the screen follow these settings. | Las tarjetas de ejemplo en la esquina de la pantalla cambian con los ajustes. |
| Long sample text | `SampleLong` in `src/Texts.cs` | same | same |
| Language label | Idioma | Language | Idioma |
| Language list | Automático (Windows) · Português · English · Español | Automatic (Windows) · Português · English · Español | Automático (Windows) · Português · English · Español |
| Start with Windows | Iniciar com o Windows | Start with Windows | Iniciar con Windows |
| Panel layout row | Painel de sessões | Sessions panel | Panel de sesiones |
| Panel layouts | Por projeto · Por estado · Lista · Sessões e histórico juntos | By project · By state · List · Sessions and history together | Por proyecto · Por estado · Lista · Sesiones e historial juntos |
| Window mode row | Modo janela: as sessões numa janela comum, no lugar dos cartões | Window mode: the sessions in a regular window, in place of the cards | Modo ventana: las sesiones en una ventana común, en lugar de las tarjetas |
| Window mode, the panel's button | Abrir em modo janela · Sair do modo janela | Open in window mode · Leave window mode | Abrir en modo ventana · Salir del modo ventana |
| Title bar buttons | Minimizar · Maximizar · Restaurar · Fechar | Minimize · Maximize · Restore · Close | Minimizar · Maximizar · Restaurar · Cerrar |
| Window mode, above the others | Sempre no topo | Always on top | Siempre encima |
| Window mode, own size | Customizar também o modo janela · Tamanho da letra no modo janela · Aplicar também aos cartões do Histórico | Customize the window mode too · Text size in window mode · Apply to the History cards too | Personalizar también el modo ventana · Tamaño de la letra en modo ventana · Aplicar también a las tarjetas del Historial |
| Icon's click row | O clique no ícone abre | A click on the icon opens | El clic en el icono abre |
| Icon row and its button | Manter o ícone à vista · Abrir ajustes da barra de tarefas | Keep the icon in sight · Open taskbar settings | Mantener el icono a la vista · Abrir ajustes de la barra de tareas |
| Hooks count | {n} de 12 eventos no settings.json | {n} of 12 events in settings.json | {n} de 12 eventos en settings.json |
| Settings file unreadable | O settings.json não é um JSON válido, e o Sinaleiro não mexe nele. | settings.json is not valid JSON, and the Sinaleiro leaves it alone. | settings.json no es un JSON válido, y el Sinaleiro no lo toca. |
| Settings file unreadable, hint | Corrija o arquivo. O Sinaleiro confere de novo sozinho. | Fix the file. The Sinaleiro checks again by itself. | Corrija el archivo. El Sinaleiro vuelve a comprobarlo solo. |
| Last event | Último evento recebido: {idade}. | Last event received: {age}. | Último evento recibido: {edad}. |
| Last event, with its session | Último evento recebido: {idade}, da sessão em {pasta}. | Last event received: {age}, from the session in {folder}. | Último evento recibido: {edad}, de la sesión en {carpeta}. |
| Not connected | O Sinaleiro ainda não está conectado ao Claude Code. | The Sinaleiro is not connected to Claude Code yet. | El Sinaleiro todavía no está conectado a Claude Code. |
| Not connected, hint | Conectar grava as entradas de hook do Sinaleiro no settings.json do Claude Code, uma para cada evento, e não mexe no resto do arquivo. O arquivo anterior fica guardado como settings.json.bak. | Connecting writes the Sinaleiro's hook entries to Claude Code's settings.json, one for each event, and leaves the rest of the file alone. The previous file is kept as settings.json.bak. | Conectar escribe las entradas de hook del Sinaleiro en el settings.json de Claude Code, una por evento, y no toca el resto del archivo. El archivo anterior queda guardado como settings.json.bak. |
| Needs repair | A conexão com o Claude Code está incompleta. | The connection to Claude Code is incomplete. | La conexión con Claude Code está incompleta. |
| Needs repair, hint | Faltam entradas do Sinaleiro no settings.json, ou as que estão lá são de uma versão anterior. Reparar regrava só as entradas dele. | Some of the Sinaleiro's entries are missing from settings.json, or the ones there come from an earlier version. Repair rewrites only its own entries. | Faltan entradas del Sinaleiro en settings.json, o las que hay son de una versión anterior. Reparar reescribe solo sus entradas. |
| Connected, no event yet | Conectado ao Claude Code. Nenhum evento chegou ainda. | Connected to Claude Code. No event has arrived yet. | Conectado a Claude Code. Todavía no llegó ningún evento. |
| Connected, no event yet, hint | O primeiro evento chega quando uma sessão do Claude Code pedir algo ou terminar. Se nada chegar, reabra as sessões que já estavam abertas e confira se o Claude Code é da versão 2.1.63 ou mais nova. | The first event arrives when a Claude Code session asks for something or finishes. If nothing arrives, reopen the sessions that were already open and check that Claude Code is version 2.1.63 or newer. | El primer evento llega cuando una sesión de Claude Code pide algo o termina. Si no llega nada, reabra las sesiones que ya estaban abiertas y compruebe que Claude Code sea de la versión 2.1.63 o posterior. |
| Connected, events arriving | Conectado ao Claude Code e recebendo eventos. | Connected to Claude Code and receiving events. | Conectado a Claude Code y recibiendo eventos. |
| Claude Code not found | O Claude Code não foi encontrado neste computador. | Claude Code was not found on this computer. | No se encontró Claude Code en este equipo. |
| Claude Code not found, hint | A pasta de configuração dele ({pasta}) não existe. Instale o Claude Code e abra-o uma vez. | Its configuration folder ({folder}) does not exist. Install Claude Code and open it once. | Su carpeta de configuración ({carpeta}) no existe. Instale Claude Code y ábralo una vez. |
| Hooks turned off | Os hooks estão desligados no Claude Code. | Hooks are turned off in Claude Code. | Los hooks están desactivados en Claude Code. |
| Hooks turned off, hint | O settings.json tem "disableAllHooks": true. Enquanto essa linha estiver lá, nenhum aviso chega. | settings.json has "disableAllHooks": true. While that line is there, no notice arrives. | settings.json tiene "disableAllHooks": true. Mientras esa línea esté ahí, no llega ningún aviso. |
| Blocked by the organization | Sua organização não deixa o Claude Code usar os hooks do Sinaleiro. | Your organization does not let Claude Code use the Sinaleiro's hooks. | Su organización no deja que Claude Code use los hooks del Sinaleiro. |
| Blocked by the organization, hint | As configurações gerenciadas por ela só aceitam os hooks que ela escolheu. Fale com quem administra o Claude Code na sua organização. | Its managed settings accept only the hooks it chose. Talk to whoever administers Claude Code in your organization. | Su configuración administrada solo acepta los hooks que ella eligió. Hable con quien administra Claude Code en su organización. |
| Port taken | A porta 47822 está em uso por outro programa. | Port 47822 is in use by another program. | El puerto 47822 está en uso por otro programa. |
| Port taken, hint | Sem ela, os eventos do Claude Code não chegam. O Sinaleiro tenta de novo a cada minuto. | Without it, Claude Code's events do not arrive. The Sinaleiro tries again every minute. | Sin él, los eventos de Claude Code no llegan. El Sinaleiro lo intenta de nuevo cada minuto. |
| Connection buttons | Conectar ao Claude Code · Reparar · Como instalar o Claude Code · Abrir arquivo · Remover hooks | Connect to Claude Code · Repair · How to install Claude Code · Open file · Remove hooks | Conectar a Claude Code · Reparar · Cómo instalar Claude Code · Abrir archivo · Quitar hooks |
| Connection links | Ver o que será gravado · Detalhes | See what will be written · Details | Ver lo que se escribirá · Detalles |
| Entries introduction | Estas entradas entram na chave "hooks" de {arquivo}. Quem preferir pode copiá-las e colar no arquivo à mão. | These entries go under the "hooks" key of {file}. You can also copy them and paste them into the file by hand. | Estas entradas van en la clave "hooks" de {archivo}. También puede copiarlas y pegarlas en el archivo a mano. |
| Copy button, before and after | Copiar / Copiado | Copy / Copied | Copiar / Copiado |
| Hooks not written | Não deu para gravar o settings.json: {erro} | Could not write settings.json: {error} | No se pudo guardar settings.json: {error} |
| Test hint | Envia um evento de teste pela porta 47822, como o Claude Code faz, e mostra um cartão de cada tipo, com o som. | Sends a test event through port 47822, as Claude Code does, and shows a card of each kind, with its sound. | Envía un evento de prueba por el puerto 47822, como hace Claude Code, y muestra una tarjeta de cada tipo, con su sonido. |
| Test button | Mostrar cartões de teste | Show test cards | Mostrar tarjetas de prueba |
| Test arrived | O evento de teste chegou, e os cartões estão no canto da tela. | The test event arrived, and the cards are in the corner of the screen. | El evento de prueba llegó, y las tarjetas están en la esquina de la pantalla. |
| Test not sent | O teste não foi enviado: a porta 47822 está em uso por outro programa. | The test was not sent: port 47822 is in use by another program. | La prueba no se envió: el puerto 47822 está en uso por otro programa. |
| Test failed | O teste não chegou: {erro} | The test did not arrive: {error} | La prueba no llegó: {error} |
| Test lost | O teste foi enviado, mas não chegou ao Sinaleiro. | The test was sent, but it did not reach the Sinaleiro. | La prueba se envió, pero no llegó al Sinaleiro. |
| Welcome title | Boas-vindas ao Sinaleiro | Welcome to the Sinaleiro | Le damos la bienvenida al Sinaleiro |
| Welcome introduction | Ele mostra um cartão no canto da tela quando uma sessão do Claude Code pede permissão, faz uma pergunta ou termina o que fazia. São três passos. | It shows a card in the corner of the screen when a Claude Code session asks for permission, asks a question or finishes what it was doing. There are three steps. | Muestra una tarjeta en la esquina de la pantalla cuando una sesión de Claude Code pide permiso, hace una pregunta o termina lo que estaba haciendo. Son tres pasos. |
| Welcome steps | Conecte ao Claude Code · Veja os cartões de teste · Deixe o ícone à vista | Connect to Claude Code · See the test cards · Keep the icon in sight | Conecte a Claude Code · Vea las tarjetas de prueba · Deje el icono a la vista |
| Welcome, the icon step | O Sinaleiro fica na área de notificação, ao lado do relógio, e é por ali que se abrem o histórico e os ajustes. O Windows guarda ícones novos atrás da seta: arraste o do Sinaleiro para fora dela, ou ligue-o nos ajustes da barra de tarefas. | The Sinaleiro lives in the notification area, beside the clock, and that is where the history and the settings open from. Windows keeps new icons behind the arrow: drag the Sinaleiro's out of it, or turn it on in the taskbar settings. | El Sinaleiro vive en el área de notificación, junto al reloj, y desde ahí se abren el historial y los ajustes. Windows guarda los iconos nuevos detrás de la flecha: arrastre el del Sinaleiro fuera de ella, o actívelo en los ajustes de la barra de tareas. |
| Welcome's last button | Concluir | Done | Listo |
| Traffic light's name | O sinaleiro atende por Claudio. | The traffic light answers to Claudio. | El semáforo responde al nombre de Claudio. |
| About sentence | Mostra, em cartões no canto da tela, quando uma sessão do Claude Code pede permissão, faz uma pergunta ou termina o que fazia. | Shows, as cards in the corner of the screen, when a Claude Code session asks for permission, asks a question or finishes what it was doing. | Muestra, en tarjetas en la esquina de la pantalla, cuando una sesión de Claude Code pide permiso, hace una pregunta o termina lo que estaba haciendo. |
| Version | Versão {versão} | Version {version} | Versión {versión} |
| Made by | Feito por Felipe Drummond | Made by Felipe Drummond | Hecho por Felipe Drummond |
| Skyline caption | feito em Porto Alegre | made in Porto Alegre | hecho en Porto Alegre |
| New version | Versão nova: {versão} | New version: {version} | Nueva versión: {versión} |
| Update button | Atualizar agora | Update now | Actualizar ahora |
| Update notification | A versão {versão} do Sinaleiro está disponível. Clique para atualizar. | Version {version} of the Sinaleiro is available. Click to update. | La versión {versión} del Sinaleiro está disponible. Haga clic para actualizar. |
| Downloading | Baixando… | Downloading… | Descargando… |
| Update ready | Pronto. A versão nova abre assim que nenhum cartão estiver esperando. | Done. The new version opens as soon as no card is waiting. | Listo. La nueva versión se abre en cuanto ninguna tarjeta esté esperando. |
| Update failed | Não deu para atualizar: {erro} | Could not update: {error} | No se pudo actualizar: {error} |
| Check button | Verificar atualizações | Check for updates | Buscar actualizaciones |
| Checking | Verificando… | Checking… | Comprobando… |
| Up to date | Você está na versão mais recente. Verificado {idade}. | You have the latest version. Checked {age}. | Tiene la versión más reciente. Comprobado {edad}. |
| Check failed | Não deu para verificar: {erro} | Could not check: {error} | No se pudo comprobar: {error} |
| Check failed, answer not understood | o GitHub deu uma resposta inesperada. | GitHub gave an unexpected answer. | GitHub dio una respuesta inesperada. |
| Installed copy's updates | Esta cópia se atualiza sozinha, a cada 10 minutos. | This copy updates by itself, every 10 minutes. | Esta copia se actualiza sola, cada 10 minutos. |
| Installed copy, new version waits | Versão nova instalada. Ela assume assim que nenhum cartão estiver esperando. | A new version is installed. It takes over as soon as no card is waiting. | Nueva versión instalada. Toma el relevo en cuanto ninguna tarjeta esté esperando. |
| Installed copy, no answer | o GitHub não respondeu. | GitHub did not answer. | GitHub no respondió. |
| Installed copy, no update task | a tarefa de atualização não existe mais. Rode o install.ps1 de novo. | the update task is gone. Run install.ps1 again. | la tarea de actualización ya no existe. Ejecute install.ps1 de nuevo. |
| Uninstall button | Desinstalar… | Uninstall… | Desinstalar… |
| Uninstall confirmation | Desinstalar o Sinaleiro? Ele sai do Iniciar com o Windows, tira os hooks dele do settings.json do Claude Code (guardando um .bak), apaga as configurações e o próprio programa e fecha. | Uninstall the Sinaleiro? It leaves Start with Windows, removes its hooks from Claude Code's settings.json (keeping a .bak), deletes its settings and the program itself, and closes. | ¿Desinstalar el Sinaleiro? Sale del inicio de Windows, quita sus hooks del settings.json de Claude Code (guardando un .bak), borra su configuración y el propio programa, y se cierra. |

## To verify during construction

- That cards appear and the sound plays inside a remote desktop session.
