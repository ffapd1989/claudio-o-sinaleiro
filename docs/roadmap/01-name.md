# 01 — The name becomes "Sinaleiro"

**Goal.** Wherever a person reads the product's name, it says "Sinaleiro".

## Why

- Another project in the same niche is called Claudio (<https://github.com/ctoth/claudio>) and is
  listed in awesome-claude-code, where package 11 submits this one.
- A product name built on a first name close to a third party's product name invites a request to
  rename it once the project is known, when renaming costs more.
- The executable is already `Sinaleiro.exe`, and the spec already calls the program "the Sinaleiro".

## Scope

- `Texts.Name` and every text built from it (window title, tray tooltip, notifications, uninstall
  confirmation), in the three languages, with the tests that assert them.
- The spec: title, "What it is" and the rows of the Texts table that carry the name.
- `AGENTS.md`: the rule that fixes the program's name.
- The three READMEs, `GLOSSARY.md`, `LIMITS.md`, `PRIVACY`, `SECURITY`, `CONTRIBUTING`.
- The assembly title and product written by `build.ps1`.
- A new ADR recording the choice and what stays unchanged.

## Stays as it is

Identifiers, in whatever case they are written (`claudio-o-sinaleiro`, `Claudio-O-Sinaleiro`): the
repository address, `Texts.Repository`, the updater's address, the folders under `%APPDATA%` and
`%LOCALAPPDATA%`, the `Run` value, the single-instance name and the scheduled tasks. Changing them
would orphan the settings, the autostart and the updater of every installed copy.

## Ask the maintainer

- Does Claudio stay as a character in the About section (a line, the traffic light's name), or leave
  entirely? Recommended: stay in About only.
- The one-line description that goes with the name everywhere. Recommended: "Claude Code
  notifications for Windows".
- The repository description on GitHub: show the new text and change it after a yes.

## Done when

- A search for "Claudio" in tracked files finds only identifiers, the ADR and what the maintainer
  kept in About.
- `powershell -File build.ps1 -Test` passes.
- Screenshots of the tray tooltip, the settings window title and About, in the three languages.
