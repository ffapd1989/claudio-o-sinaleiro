# 03 — Settings window shell

**Goal.** The settings window looks and behaves like a Windows 11 settings page, in light and dark,
and has room for the settings the next packages add.

## Why

- The window is built from default WPF controls, which .NET Framework draws in the Windows 8 theme:
  square tabs, gradient buttons, and a white window while Windows is in dark mode.
- Its size comes from its content and it cannot scroll (`SizeToContent`, `NoResize` in
  `SettingsWindow`), so a small or highly scaled screen cuts it.
- Uninstall sits on the first tab, one button below Reinstall hooks.

## Scope

- Own styles for the controls the window uses (button, list, check box, slider, navigation, scroll
  bar), following Windows' app theme and accent color, and changing with them while the window is
  open.
- Dark title bar and rounded corners through the window attributes Windows 11 offers.
- Five sections, with today's settings distributed so:

  | Section | Holds |
  | --- | --- |
  | Notices | the row of each kind, the volume |
  | Appearance | what the Appearance tab holds |
  | Connection | the Claude Code hooks block |
  | General | language, Start with Windows and, at the end and apart, Uninstall |
  | About | what the About tab holds |

- The window scrolls when its content is taller than the screen's work area, and has a minimum size.
- The title bar icon is sharp at 16 px.
- Tab order and accessible names survive the rebuild (`AutomationProperties.SetLabeledBy` today).

## Constraints

- No XAML compiler: styles are code or `XamlReader.Parse` strings, as `HistoryWindow.ThinScrollBar`.
- No third-party UI library (ADR 0001).
- `Sinaleiro.exe --smoke` and the screenshot start must still build the window.
- No setting changes meaning: an existing `settings.json` loads and saves as before.

## Ask the maintainer

- The look and how one moves between sections: build three to five variants of the Notices section
  with the real controls (for example translucent background against solid, a list of sections on
  the side against restyled tabs on top), send the screenshots and apply the chosen one.
- The section names in the three languages.

## Measure first

- A translucent (Mica) background on a WPF window on .NET Framework 4.8. Windows applies it only when
  the window's client area is transparent to the compositor, which may cost the opaque background
  ClearType needs. If text gets blurry or the work passes half a session, use a solid themed
  background.

## Done when

- Screenshots of every section, light and dark, in the three languages, at 150%, and one of the title
  bar showing the icon.
- Switching Windows between light and dark with the window open changes it without reopening.
- With the window's height forced below its content, it scrolls instead of being cut.
- A pass with the keyboard alone reaches every control in reading order, and each has a name for a
  screen reader.
- `powershell -File build.ps1 -Test` passes, with the settings round-trip tests untouched.
- The spec's "Settings" section describes the new window, and the sentence saying the settings window
  keeps the Windows look is gone.
- `LIMITS.md` says what Windows 10 does not get, as unconfirmed if no Windows 10 machine was at hand.
