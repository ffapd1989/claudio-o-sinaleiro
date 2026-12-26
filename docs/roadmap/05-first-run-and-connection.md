# 05 — First run and connection

**Goal.** A new user goes from the first start to a first real card without reading the README, and
anyone can tell at a glance whether the Sinaleiro is connected to Claude Code.

## Why

- The first start opens the settings on "N of 12 events in settings.json" and a button called
  Reinstall hooks. Nothing says what the program is, what the button writes, or that it worked.
- Windows 11 keeps a new notification area icon in the overflow, and a program cannot pin itself.
- Starting the executable while it already runs exits in silence (the single-instance check in
  `Program.Main`), so a user who lost the icon cannot reach the settings.

## Scope

- **Welcome**, shown at the first start on a Windows account (the Sinaleiro has no settings file
  yet): connect to Claude Code, see a test card, learn where the icon lives. It can be skipped and
  does not come back. A user who already has a settings file never sees it; with entries missing,
  the settings open on Connection, as today.
- **Connection states**, each with its own sentence and one main action:

  | State | Told by | Main action |
  | --- | --- | --- |
  | Not connected | no entry of the Sinaleiro in the file | Connect to Claude Code |
  | Needs repair | some entries missing or outdated | Repair |
  | Connected, no event yet | all entries, no event since start | none; a hint to reopen sessions already open |
  | Connected, events arriving | an event arrived | none; which session sent the last one |
  | Settings cannot be read | the file is not valid | Open file |
  | Claude Code not found | its configuration folder does not exist | a link to its installation page |
  | Hooks turned off | `disableAllHooks` in the file | Open file |
  | Hooks blocked by the organization | managed settings, if "Measure first" finds them readable | none; says who to ask |
  | Port taken | the listener could not start | none; says it keeps trying |

  The count of events and the file path move behind a "details" disclosure.
- **Before writing**, the window shows the entries it will add, with a button that copies them for
  a user who prefers to paste them into the file by hand (ADR 0007). After, it offers Open file and
  Remove hooks, which removes the entries without uninstalling the program.
- **Success moment**: after connecting, the window waits for the first event and names the session it
  came from.
- **Finding the icon**: how to keep it visible, with a button that opens Windows' taskbar settings.
- **Second start**: when the user starts the executable while a copy runs, the running copy opens its
  settings. A start by Windows at sign-in, by the updater or by a version handing over never does.
  Telling them apart is this package's design, and autostart entries that exist today keep working.
- **Test cards** inside the window, and a test that posts an event to the program's own port, so the
  listener is proven and not only the drawing.

## Constraints

- ADR 0002 holds: Claude Code's settings are written only on the user's click.
- The states and their actions live in the settings window's Connection section.
- No button restores `settings.json.bak`: every write replaces that file, so after a second write it
  no longer holds the user's original.

## Ask the maintainer

- The welcome: its own window, or the first page of the settings window. Build both as variants.
- The texts of the welcome and of each state, in Portuguese first; English and Spanish follow them.

## Measure first

- Where Claude Code's managed settings live on Windows, whether a standard user can read them, and
  the keys that block hooks (`allowManagedHooksOnly`, `allowedHttpHookUrls`):
  <https://code.claude.com/docs/en/settings.md>, <https://code.claude.com/docs/en/hooks.md>.
- A cheap way to learn that the installed Claude Code is too old for `http` hooks. Without one, the
  window gives a help line and no state.

## Done when

- With `CLAUDE_CONFIG_DIR` pointing to an empty folder and no settings file of the Sinaleiro, the
  welcome runs from start to finish by mouse and by keyboard alone.
- A test for each connection state the settings file decides, and for Remove hooks leaving the rest
  of the file as it was.
- The own-port test fails with a visible message when the port is taken.
- Screenshots of the welcome and of each state, in the three languages.
- Starting the executable by hand a second time opens the settings; signing in to Windows and an
  update do not.
- The spec's "Settings", "Hook entries" and "Installation and updates" sections, the Texts table,
  `PRIVACY.md` and the READMEs' steps describe the new flow.
