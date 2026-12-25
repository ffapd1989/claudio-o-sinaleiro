# 09 — Windows Terminal click

**Goal.** Clicking the card of a session that runs in Windows Terminal brings that window and that
tab to the front.

## Why

Clicking a terminal session's card only removes it, and its card in the history does nothing. Notifiers
for Windows that focus anything focus only VS Code windows.

## Approaches, in the order to measure

1. Forward Windows Terminal's `WT_SESSION` in a header of the hook entry, to know the session runs
   there; find its tab by title through UI Automation and select it.
2. `wt.exe -w <window> focus-tab -t <index>`
   (<https://learn.microsoft.com/en-us/windows/terminal/command-line-arguments>). It needs a window
   id and a tab index, which the hook does not give.
3. Bring the Windows Terminal window to the front, without choosing a tab, when exactly one window is
   a candidate.

## Constraints

- Never the wrong window: without a certain match, the click only removes the card, as with VS Code.
- A new header changes the hook entry (roadmap README, "Decisions").
- The pure matching logic is tested apart from the windows, as `SessionLink.FindProjectWindow` is.

## Ask the maintainer

- To run a session in Windows Terminal for the measurements, with the steps: one window, then two
  windows, then split panes.
- After measuring, if only approach 3 works: is "the window, not the tab" worth shipping?

## Measure first

- Which environment variables Claude Code resolves in an `http` hook's headers. The documentation
  does not say which environment it reads.
- What Claude Code writes in the tab title, and whether it identifies the session.
- Whether Windows Terminal exposes its tabs to UI Automation from a program without administrator
  rights, with several windows and with split panes.

## Done when

- The spec's "The click" says what was measured, in the "Measured:" style it already uses, and its
  "Out of scope", "History" and "Hook entries" sections agree with it.
- Tests for the matching logic.
- A terminal session's card in the history, and its row in the sessions panel, lead to the session.
- `LIMITS.md` and `PRIVACY.md` say what the program now reads and what still does not work.
- The maintainer clicked a card of a session in their own Windows Terminal, with two windows open.
