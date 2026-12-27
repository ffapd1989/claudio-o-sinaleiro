# Sinaleiro

A Windows program that shows Claude Code notices as cards in the corner of the screen.

| What | Where |
| --- | --- |
| Product behavior (source of truth) | `docs/spec/notices.md` |
| Why C# and WPF built by the Windows `csc.exe` | `docs/adr/0001-csharp-built-by-the-windows-compiler.md` |
| Why the program may write its hook entries | `docs/adr/0002-hook-entries-written-on-request.md` |
| Why a standalone executable is released | `docs/adr/0003-standalone-executable-in-releases.md` |
| Why a standalone copy updates only on a click | `docs/adr/0004-standalone-copy-updates-on-a-click.md` |
| Why the name is "Sinaleiro" and the identifiers kept the old one | `docs/adr/0005-the-name-is-sinaleiro.md` |
| Why GitHub builds the releases | `docs/adr/0006-github-builds-the-releases.md` |
| Why the hook entries are not a Claude Code plugin | `docs/adr/0007-no-claude-code-plugin-for-the-hook-entries.md` |
| Terms (notice, card, stack, expiry…) | `GLOSSARY.md` |
| Throwaway prototype whose look was approved | `prototype/CardPrototype.cs` |
| The cards as they look today | `docs/screenshot.png` |
| What does not work, and why | `LIMITS.md` |
| What is planned, as work packages | `docs/roadmap/README.md` |

## Public project

This repository is public. In every change:

- Code, identifiers, file names, commit messages and documentation in English.
- Interface in Portuguese, English and Spanish, with every text in one table per language
  (`docs/spec/notices.md`, "Texts"), never inline in the logic.
- `README.md` in English as the base, with `README.pt-BR.md` and `README.es.md` beside it, each
  opening with the language selector line. `CONTRIBUTING`, `PRIVACY`, `SECURITY` and
  `CODE_OF_CONDUCT` come in English and Portuguese (`.pt-BR.md`).
- The program's name is "Sinaleiro" (`Texts.Name`) in every language; the repository,
  folders, scheduled tasks and other identifiers keep `claudio-o-sinaleiro`.
- Nothing from the author's machines, network, accounts or routine in versioned files, examples
  included: no host names, personal paths, internal project names or organization names. What is
  specific to the author's setup lives outside this repository.

## Project rules

- The card's default look (colors, border, stripe, icons, sliding entrance, pulse) follows the
  prototype; the other looks are in the spec, "Appearance".
  The prototype's code is a reference for appearance, not the base of the program, and its sample
  texts are placeholders.
- The rules for when a notice enters and leaves come from the Claude Usage Stream Deck plugin:
  `src/claude-alerts.ts` and `test/claude-alerts.test.ts` in
  <https://github.com/saeedkolivand/claude-usage-streamdeck-plugin>. Their test cases are ported with
  the rules.
- The default sounds are the tones synthesized by `synthSound` in the same plugin file (Knock =
  knock, Chime = chime, Ping = ping, Alarm = alarm, Bubble = bubble).
- The program writes to Claude Code's settings only when the user clicks Connect to Claude Code,
  Repair, Remove hooks or Uninstall, and then only its own hook entries, with a backup (spec, "Hook
  entries"; ADR 0002).
- The release asset is always named `Sinaleiro.exe`: the updater and links outside the repository
  depend on that name.
- The plugin listens on port 47821 with hooks of its own. The two programs do not depend on each
  other.

## Build and verify

- `powershell -File build.ps1 -Test` builds `out\Sinaleiro.exe` and `out\Tests.exe` with the
  Windows `csc.exe` and runs the tests; the compiler flags and references are in `build.ps1`. Only
  C# 5 compiles, and `/codepage:65001` keeps accented characters in the source intact. Scripts run
  on Windows PowerShell 5.1.
- In C# with WPF, `Path` is ambiguous between `System.IO` and `System.Windows.Shapes`: import only
  what you use from `System.IO`.
- Tests: an executable of their own built by the same `csc.exe`, with no third-party framework.
  Every rule in the spec's event table has a case.
- To simulate notices, run `out\Sinaleiro.exe` and then `powershell -File walkthrough.ps1`, which
  posts a sequence of fake events covering every kind of card; `walkthrough.ps1 -Clear` ends the
  fake sessions. A `claude -p` session is dropped as headless, unless it inherits the VS Code
  entrypoint (see the spec).
- A visible change is checked with a screenshot, on a display scaled above 100%.
- `out\Sinaleiro.exe --screenshot <folder>` draws the cards, the sessions panel in each layout, the history, each settings section, each
  connection state, each update status and the welcome into image files at 150%, from placeholder samples, without the running program or the port
  (`src/Screenshots.cs`); `--language pt|en|es` and `--theme dark|light` choose the variant. A new
  screen is added there. `powershell -File build.ps1 -Pictures` runs it and replaces
  `docs\screenshot.png`, the picture in the READMEs.
- To see what Claude Code really sends, `powershell -File capture.ps1` takes the port while the
  Sinaleiro is closed and saves each event's body to a folder outside the repository. To capture
  without closing the program, give it another `-Port` and run `claude -p` with a `--settings`
  file whose hook entries point to that port. A body becomes a fixture in `tests/events` only after
  every path, name and text in it is replaced by a placeholder.
- On a machine where `install.ps1` ran, every push to `main` reaches the installed program within 10
  minutes, after its tests pass there. While developing, quit the installed copy from its tray icon
  before running `out\Sinaleiro.exe`: both use port 47822. A copy outside the installation hands over
  to the installed one after a minute with no card waiting.
- A change to what is on screen is worked on a branch. Its screenshots go to the maintainer, and it
  reaches `main` after a yes, because a push to `main` shows up on the maintainer's screen within
  minutes.
- The settings window's look is in `src/SettingsTheme.cs`: the control styles as XAML text and one
  palette each for light, dark and high contrast. A color a style or the window asks for must exist
  in the three palettes, and a test checks it. New controls take their look from there, never from
  colors set in `SettingsWindow`. The window's background stays opaque: over Windows 11's translucent
  backdrop (Mica), WPF draws text without ClearType outside the cards and with wrong colors inside
  them.
- An animation that repeats or lasts goes through `Motion.Frugal`, which limits its frames: at WPF's
  default of 60 a second, one pulsing card or one working session in window mode took over 10% of a
  processor core. Short movements, such as a card's entrance, stay out of it.
- To see the settings window with hooks missing, start `out\Sinaleiro.exe` with `CLAUDE_CONFIG_DIR`
  pointing to an empty folder: the window opens by itself on Connection. The welcome opens only while
  the Sinaleiro has no settings file of its own; `out\Sinaleiro.exe --welcome` shows it again.
- A release: `powershell -File release.ps1 vX.Y.Z` from a clean clone whose `main` is pushed and
  green on GitHub. It only pushes the tag; `.github/workflows/release.yml` builds, tests, attests
  and publishes `Sinaleiro.exe` (ADR 0006). Only the maintainer asks for a release. It refuses a
  version with no section in `CHANGELOG.md`, and that section becomes the release notes: a change
  the user notices adds its line under Unreleased in the same commit. Running the workflow by hand
  from the Actions page is a trial: it builds and tests but publishes nothing. If a release run
  fails, delete the tag before trying again.
- GitHub runs `build.ps1 -Test` on every push to `main` and every pull request
  (`.github/workflows/test.yml`).
