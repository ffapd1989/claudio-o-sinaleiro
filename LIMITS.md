# Limits

What the Sinaleiro does not do, or does only partly, and why.

- **Windows only.** It is a WPF program on .NET Framework 4.8, which ships with Windows 10 and 11.
- **The downloaded executable is not signed.** SmartScreen asks for confirmation the first time, and
  some corporate antivirus or application control policies block unsigned programs. Installing from
  source avoids the warning, because the program is built on the machine.
- **A downloaded copy updates only when you click.** It says a new release is out, and Update now
  installs it. Copies of v1.0.0 have no updater: download a newer release once by hand. A copy kept in
  a folder without write permission (such as Program Files) can only say a new release is out.
- **The Maximize button does not show Windows 11's snap layouts.** The title bars of window mode
  and of the settings are drawn by the Sinaleiro, and Windows shows that menu only over its own
  button. Win+Z opens it, and
  dragging the window to an edge or to the top of the screen snaps as usual.
- **Only sessions in VS Code are opened by a click.** A terminal session's card only goes away when
  clicked: there is no reliable way to bring a given terminal tab to the front.
- **The VS Code window is found by its title.** It must show the folder name (`${rootName}`, VS Code's
  default). Two windows with folders of the same name count as none, so nothing opens in the wrong
  window. `.code-workspace` files are not recognized.
- **The card shows even if the session's tab is already in front.** VS Code does not say from outside
  which tab is open.
- **A subagent in the foreground shows only after its first tool.** Claude Code announces its start in
  an event the Sinaleiro does not ask for, because asking for it would make every installation repair
  its hook entries. One stopped by force says nothing: it leaves the row at the end of the turn, or
  after 15 minutes without an event.
- **Do not disturb turned on by hand is not detected.** Windows offers no documented way to read it.
  Full screen, games and presentation mode are detected.
- **Hook entries need Claude Code 2.1.63 or newer**, the first with `http` hooks, and sessions open
  before the entries were written may need to be reopened. An older Claude Code is not detected: the
  Connection section stays on "no event has arrived yet".
- **One settings file.** The connection status and its buttons use Claude Code's user settings
  (`%CLAUDE_CONFIG_DIR%` or `%USERPROFILE%\.claude`). Entries in project or managed settings work, but
  are not counted.
- **Blocked hooks are detected only in part.** The Sinaleiro reads `allowManagedHooksOnly` and
  `allowedHttpHookUrls` from Claude Code's managed settings. It does not read
  `strictPluginOnlyCustomization`, nor a project's own settings, so with those the Connection section
  may say connected while no notice arrives. A `httpHookAllowedEnvVars` list without
  `CLAUDE_CODE_ENTRYPOINT` lets the events through without saying where the session runs, and then
  headless runs show cards too.
- **Check for updates may fail on a shared network.** GitHub answers 60 such requests per hour for
  each address, and the About section says so when the limit is reached.
- **With the Sinaleiro closed**, each event leaves a non-blocking hook error in the session history,
  and a terminal session may print it.
- **Port 47822 is fixed.** If another program holds it, the Sinaleiro says so on its icon and tries
  again every minute.
- **A session shows in the panel only after it sends an event.** One that was open before the
  Sinaleiro started appears at its next prompt, tool or stop. A session killed without Claude Code
  saying it ended stays listed for 4 hours.
- **The session title comes from the session's history file.** Claude Code's session start event,
  which carries the title, does not go through the kind of hook the Sinaleiro uses.
- **Cards, reminders, the sessions and the history live in memory.** If the program closes, crashes or updates, the
  sessions and the history start empty; after a crash, the cards on screen and the reminders are lost too. The sessions
  still wait in VS Code.
- **Tall cards mean fewer cards.** With many lines or a large minimum height, a small screen may hold
  two or three cards instead of four; the others count in "+N".
