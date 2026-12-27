# Changelog

What changed in each release of the Sinaleiro, newest first. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the versions follow
[Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.8.0] - 2026-12-27

### Added

- A card that will leave by itself shows how much time it has left: a thin bar under its text
  shrinks until the card goes, and stands still with the mouse over it.
- The active sessions list the subagents each session has running, indented under it.
- A card for each subagent that finishes, with the start of its report, indented and tied to its
  session's card when that one is right above. It starts turned off: check **Subagent** in the
  Notifications section to see it.

### Changed

- A card that waits for you takes about a quarter of the processor it did, and so does a working
  session in window mode.

## [1.7.0] - 2026-12-26

### Changed

- Window mode, the settings and the welcome have a title bar of their own, in the window's colors
  and flush with the rest of it, in place of the Windows one.

## [1.6.0] - 2026-12-26

### Added

- **Check for updates** on a copy installed from a clone too: About says what the last check found
  and how long ago, and the button runs the check at once instead of waiting for the 10 minutes.

### Changed

- **Window mode** is the new name of the pinned panel, and the panel can now turn into it: a button
  on its bar opens it as a window that stays, and the same button brings the panel back.
- The panel that opens from the icon can be dragged and resized, and opens again where it was left.
  A double click on its bar sends it back to the corner.
- The icon's menu has the panel's look: dark or light with the cards, a symbol beside each entry,
  rounded corners, and a first line that says what the icon tells.
- The Porto Alegre skyline in About is drawn in dark gray or in white, with the theme.

## [1.5.0] - 2026-12-26

### Added

- **Active sessions:** a left click on the icon opens a panel with every Claude Code session and its
  state: waiting for you, working, stopped or idle, and for how long. It can group the sessions by
  project or by state, list them, or show them above the history; the General section of the
  settings chooses. A click on a row leads to the session, a waiting session's row shows what it
  asks, and a button leads to the session that has waited the longest.
- **Pinned panel:** the sessions and the history in a regular window that you place, resize and snap
  like any other, and that comes back where you left it. While it is in sight the cards stay off the
  screen and the sounds still play; closed or minimized, the cards come back. A waiting session's
  row shows its whole request, and a finished one the start of its answer. General or the icon's
  menu turns it on, and Always on top keeps it above the other windows.
- The session rows grow with the cards' text size. The pinned panel can have a text size of its own:
  Appearance, Customize the pinned panel too.
- **State marks:** each session row opens with an icon of its state: the card's own icon for a
  permission, a question or a finished turn, a ring that turns while the session works, a red "×"
  when it stopped. The panel takes all its colors from the cards.
- **The icon tells:** while sessions wait for you, the traffic light keeps lit only the lamps of what
  they ask, and its tooltip says how many wait.
- General: what a click on the icon opens, Active sessions or History.
- **History:** search, filters by kind and by project, and Clear history. It is now a tab of the same
  panel.

### Fixed

- A session in a Claude Code worktree shows its project's name, not the worktree's.

## [1.4.0] - 2026-12-26

### Added

- **Welcome:** the first start shows three steps: connect to Claude Code, see the test cards and keep
  the icon in sight next to the clock.
- **Check for updates** in About, on a downloaded copy. It also says how long ago the last check ran,
  or why it failed.
- Starting `Sinaleiro.exe` while it already runs opens its settings, for when the icon is out of
  sight. General has a button to Windows' taskbar settings, where the icon can be kept visible.

### Changed

- **Connection** says in one sentence whether Claude Code's events arrive, with one button for the
  next step: Connect to Claude Code, Repair or Open file, in place of Reinstall hooks. It tells apart
  hooks turned off, hooks blocked by an organization, Claude Code not installed and a taken port,
  shows the entries before writing them, with a Copy button, and has Remove hooks.
- **Show test cards** in the settings sends a real event through the port, so it proves the
  connection and not only the drawing.
- Releases are built by GitHub from the published source and carry a checksum file and a build
  attestation. The READMEs say how to check a download.

## [1.3.0] - 2026-12-25

### Changed

- **Settings window:** a new look that follows Windows, light or dark, with the Windows accent color.
  Its sections (Notifications, Appearance, Connection, General, About) are in a list on the left,
  the window can be resized and scrolls on a small screen, and Uninstall moved to the end of General.
- The program is called **Sinaleiro** in its windows, tray tooltip and notifications. Claudio stays as
  the traffic light's name, in one line of About. Folders, the autostart entry and the
  repository address keep their names, so nothing needs to be reinstalled.

## [1.2.1] - 2026-12-24

### Fixed

- **Volume:** the slider now follows the ear, so low values are really quiet. In 1.2.0, 10% was still
  loud.

### Changed

- The volume starts at 75%, about as loud as before. If you saved your settings in 1.2.0, your number
  stays and sounds softer: raise the slider if you miss the old loudness.

## [1.2.0] - 2026-12-24

### Added

- **Volume:** a slider in the Settings tab sets how loud the sounds are, from 0% (silent) to 100%. It
  plays a sound at the new volume when you let it rest.

## [1.1.0] - 2026-12-24

### Added

- **Appearance tab:** dark, light or automatic theme; four highlights; glow on or off; icon size; ten
  fonts; text size; lines of text; width and minimum height. Sample cards on screen follow each
  change.
- **Remind me again:** hover a card, click the clock in its bottom corner and choose 3, 5, 10 or 15
  minutes. If the session moves on first, the reminder is cancelled.
- **History:** a left click on the traffic light next to the clock shows the last 50 notices, and the
  ones from VS Code still open their session. It is kept only in memory.
- **Updates on a click,** and **Uninstall…** in the settings.

### Changed

- The left click on the tray icon opens the history. The settings are in its right-click menu.
- Card text uses ClearType when Windows has it on.
- With tall cards, the stack shows only as many as the screen holds.

### Fixed

- Clicking a card opens the right VS Code window even after the session changes folder.

## [1.0.0] - 2026-12-20

### Added

- Cards in the corner of the screen when a Claude Code session asks for permission, asks a question
  or finishes its turn, each saying which session called and what it wants.
- A click on a card leads to the session's tab in VS Code.
- A sound, an expiry and an on/off switch per kind of notice.
- Portuguese, English and Spanish.
- A standalone `Sinaleiro.exe`, and an installation from a clone that keeps itself up to date.

This version has no updater: to leave it, download a newer `Sinaleiro.exe` once and replace the file
by hand.

[Unreleased]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.8.0...HEAD
[1.8.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.7.0...v1.8.0
[1.7.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.6.0...v1.7.0
[1.6.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.5.0...v1.6.0
[1.5.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.4.0...v1.5.0
[1.4.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.2.1...v1.3.0
[1.2.1]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/ffapd1989/claudio-o-sinaleiro/releases/tag/v1.0.0
