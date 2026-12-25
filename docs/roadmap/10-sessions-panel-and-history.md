# 10 — Sessions panel and history

**Goal.** One look shows every Claude Code session on the machine and what each is doing, and the
history can be searched.

## Why

- With several sessions open, the user knows about one only when it calls. Which are working, which
  wait and which are idle is not shown anywhere.
- The history is a flat list of 50 cards with no filter.
- The session title is read from lines of the session's history file whose format Claude Code does
  not document.

## Scope

- **Now**: a panel listing every watched session with its project, title, state and how long it has
  been in it. Clicking a row leads to the session as a card does.

  | State | From |
  | --- | --- |
  | Working | a prompt was sent or a tool ran, and no stop came after |
  | Waiting for you | a permission or a question was raised and the events that end it have not come |
  | Stopped | the stopped notice of package 08 |
  | Idle | the turn ended |

  The state follows the events, not the cards: dismissing, snoozing or letting a card expire leaves
  the session waiting until Claude Code says it moved on. A session that started before the Sinaleiro
  shows only after its next event; the empty panel says so.
- **History**: filter by kind and by project, search in the text, clear.
- **Time waited**: how long sessions waited for the user since the program started, as one line at
  the foot of the panel.
- **Title from Claude Code**: `session_title`, which `SessionStart` carries, with the history file as
  the fallback.

## Constraints

- Everything stays in memory.
- `SessionStart` is a new hook entry: the count of events changes (roadmap README, "Decisions").
- A row leads to its session as a card does (spec, "The click"). A terminal session's row leads
  nowhere until package 09.

## Ask the maintainer

- What a left click on the notification area icon opens: Now, with the history one step away, or the
  history as today. Build the variants.
- After how long a silent session leaves the panel. A session killed without `SessionEnd` never says
  goodbye.
- The state names in the three languages.

## Measure first

- `SessionStart` in a VS Code session and in a terminal session: its fields, and whether a resumed or
  forked session sends it (<https://code.claude.com/docs/en/hooks.md>).
- Whether the events already received tell "working" from "idle" in a session full of subagents.

## Done when

- The state rules are a table in the spec, with a test per row, including a card dismissed while its
  session still waits.
- Tests for the filter, the search, clearing, the time waited and the title's fallback.
- Screenshots of the panel with sessions in each state, of the empty panel and of the filtered
  history, at 150%.
- `GLOSSARY.md` has the state names, and the spec's "History", "Settings", "How a notice arrives" and
  "Hook entries" sections agree with the panel.
