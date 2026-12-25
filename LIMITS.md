# Limits

What the Sinaleiro does not do, or does only partly, and why.

- **Windows only.** It is a WPF program on .NET Framework 4.8, which ships with Windows 10 and 11.
- **On Windows 10, the settings window has a plain background** and the corners Windows 10 gives
  every window. The translucent background and the rounded corners come from Windows 11. Not
  confirmed on a Windows 10 machine.
- **The downloaded executable is not signed.** SmartScreen asks for confirmation the first time, and
  some corporate antivirus or application control policies block unsigned programs. Installing from
  source avoids the warning, because the program is built on the machine.
- **A downloaded copy updates only when you click.** It says a new release is out, and Update now
  installs it. Copies of v1.0.0 have no updater: download a newer release once by hand. A copy kept in
  a folder without write permission (such as Program Files) can only say a new release is out.
- **Only sessions in VS Code are opened by a click.** A terminal session's card only goes away when
  clicked: there is no reliable way to bring a given terminal tab to the front.
- **The VS Code window is found by its title.** It must show the folder name (`${rootName}`, VS Code's
  default). Two windows with folders of the same name count as none, so nothing opens in the wrong
  window. `.code-workspace` files are not recognized.
- **The card shows even if the session's tab is already in front.** VS Code does not say from outside
  which tab is open.
- **Do not disturb turned on by hand is not detected.** Windows offers no documented way to read it.
  Full screen, games and presentation mode are detected.
- **Hook entries need a Claude Code that has `http` hooks**, and sessions open before the entries were
  written may need to be reopened.
- **One settings file.** The status and the Reinstall hooks button use Claude Code's user settings
  (`%CLAUDE_CONFIG_DIR%` or `%USERPROFILE%\.claude`). Entries in project or managed settings work, but
  are not counted.
- **With the Sinaleiro closed**, each event leaves a non-blocking hook error in the session history,
  and a terminal session may print it.
- **Port 47822 is fixed.** If another program holds it, the Sinaleiro says so on its icon and tries
  again every minute.
- **Cards, reminders and the history live in memory.** If the program closes, crashes or updates, the
  history starts empty; after a crash, the cards on screen and the reminders are lost too. The sessions
  still wait in VS Code.
- **Tall cards mean fewer cards.** With many lines or a large minimum height, a small screen may hold
  two or three cards instead of four; the others count in "+N".
