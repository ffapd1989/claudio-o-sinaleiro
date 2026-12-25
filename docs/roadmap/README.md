# Roadmap

What is planned for the Sinaleiro, as work packages. Each package is a brief for one working session:
what to build, what is already decided, what to ask the maintainer and what to measure before
building. `docs/spec/notices.md` stays the source of truth for what the program does today.

## Packages, in the order to work them

| # | Package | Size |
| --- | --- | --- |
| 04 | [Claude Code plugin: measure, then decide](04-claude-code-plugin.md) | small |
| 05 | [First run and connection](05-first-run-and-connection.md) | medium |
| 08 | [Plan card, stopped card, risk mark](08-plan-stopped-risk.md) | medium |
| 10 | [Sessions panel and history](10-sessions-panel-and-history.md) | large |
| 11 | [Launch kit](11-launch-kit.md) | medium |
| 07 | [Card: reading and acting](07-card-reading-and-acting.md) | large |
| 09 | [Windows Terminal click](09-windows-terminal-click.md) | medium |
| 06 | [Settings options](06-settings-options.md) | medium |

Size: small is one working session, medium is two to four, large is more. The numbers only name the
packages; the order is the table's, from the top down.

The launch comes as soon as the program shows what Claude Code's own notification does not: a first
run that explains itself (05), the card for a session that stopped (08) and the sessions panel (10).
What sits below the launch waits for it, and may change places with what the first users ask for.

One package at a time. Each builds on the ones above it, most of them edit the same files (`Texts`,
`UserSettings`, `Program`, the spec), and only one copy of the program runs per Windows session, on
one port, so two packages cannot be checked on the same machine at once.

What was considered and is not planned now is in [later.md](later.md), with the facts already
gathered about it.

## How to work a package

1. Read the brief, `AGENTS.md` and the spec sections the brief names.
2. Settle "Ask the maintainer" before designing, with options and a recommendation. Product
   decisions are the maintainer's; code decisions are yours.
3. Run "Measure first" before building on it. What cannot be confirmed becomes a line in `LIMITS.md`,
   never a guess in the code.
4. Change the spec, the Texts table and `GLOSSARY.md` in the same commit that changes the behavior.
   Change `PRIVACY.md` when what the program reads, writes or sends changes.
5. Check every visible change with screenshots on a display scaled above 100%, in each language
   whose text changed. `Sinaleiro.exe --screenshot` draws them without the running program
   (`AGENTS.md`, "Build and verify"); each package adds its new screens to it.
6. When the package is done, delete its file and its row here.

## Measuring with real sessions

Several briefs ask for real Claude Code events. The program logs only an event's name and session,
so the body is captured with `capture.ps1` (`AGENTS.md`, "Build and verify"). A `claude -p` run
sends the same events and is enough for the shape of most of them. What needs a
person (a permission in VS Code, a plan to approve, a session in Windows Terminal) is asked of the
maintainer, with the exact steps. A captured body becomes a fixture in `tests/events` only after
every path, name and text in it is replaced by a placeholder.

## Decisions that hold for every package

- The display name is "Sinaleiro", and identifiers keep `claudio-o-sinaleiro` (ADR 0005).
- Nothing a card shows goes to disk. The history stays in memory.
- The click is validated on VS Code and on Windows Terminal. Other editors, other terminals and other
  agents are not planned, because the maintainer cannot test them.
- The card neither approves nor denies (spec, "Out of scope").
- ADR 0001 holds: C# 5, the Windows `csc.exe`, no third-party library, one executable.
- A change to the hook entry (a new event, a new header) makes every existing installation count as
  needing repair. Packages 08 and 10 may each bring one, and no release is cut between the two, so a
  downloaded copy asks once. Package 09 brings its own later. A copy installed from a clone asks for
  the repair after each of them, which is expected.
- A package that changes what is on screen is worked on a branch. Its screenshots go to the
  maintainer, and it reaches `main` after a yes: every push to `main` installs itself on the
  maintainer's machines within minutes, before anyone looked at it.
- A look the spec does not define is chosen by the maintainer from three to five real variants,
  built with the program's own components and sent as screenshots.
