*Language: **English** · [Português](PRIVACY.pt-BR.md)*

# Privacy

The Sinaleiro sends nothing about you or your sessions anywhere. It has no telemetry and no account.
It listens on `127.0.0.1:47822`, which only programs on the same machine can reach.

A downloaded copy (a release) also asks GitHub for the latest release at start, every 6 hours and
when you click Check for updates.
GitHub sees your IP address and a generic client name, as with any visit. The new version is
downloaded only when you click Update now. Copies installed from source never make that request.

## What it reads

- The events Claude Code sends to that port: the session id, folder, tool, its input and the start of
  the last answer, to draw the card, and the names and reports of the session's subagents.
- The session's history file (`<session_id>.jsonl` inside Claude Code's `projects` folder), only for
  the lines with the session title.
- Claude Code's user settings (`settings.json`), to show whether its hook entries are there and
  whether hooks are turned off.
- Claude Code's managed settings, where an organization set them (the files in
  `%ProgramFiles%\ClaudeCode`, `remote-settings.json` in Claude Code's folder and the `Settings` value
  under `SOFTWARE\Policies\ClaudeCode` in the registry), only to tell whether they block its hook
  entries.

The panel shows the active sessions and the last 50 notices from memory. They are never written to
disk and are gone when the program closes.

## What it writes

- `%APPDATA%\claudio-o-sinaleiro\settings.json`: your choices of sound, expiry, kinds shown,
  appearance and language, and where the panel and its window sit on the screen.
- `%LOCALAPPDATA%\claudio-o-sinaleiro\sinaleiro.log`: start, stop, event names and session ids. Never
  the command, question, answer or title shown on a card.
- Claude Code's `settings.json`, only when you click Connect to Claude Code, Repair, Remove hooks or
  Uninstall, and only its own entries. The previous file stays as `settings.json.bak`.
- The clipboard, only when you click Copy beside the hook entries, and only those entries.
- With Start with Windows checked, one value named `Claudio-O-Sinaleiro` under
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.
- When you click Update now, the new `Sinaleiro.exe` in place of the old one, which stays as
  `Sinaleiro.exe.old` until the next start.

Uninstall removes all of the above, except the `.bak` copy of Claude Code's settings.

Clicking a card opens a `vscode://` link on your own machine. The links in the About section and
How to install Claude Code open in your browser only when you click them. Show test cards sends one
event from the program to its own port, on the same machine.
