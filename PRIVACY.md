*Language: **English** · [Português](PRIVACY.pt-BR.md)*

# Privacy

The Sinaleiro sends nothing about you or your sessions anywhere. It has no telemetry and no account.
It listens on `127.0.0.1:47822`, which only programs on the same machine can reach.

A downloaded copy (a release) also asks GitHub for the latest release at start and every 6 hours.
GitHub sees your IP address and a generic client name, as with any visit. The new version is
downloaded only when you click Update now. Copies installed from source never make that request.

## What it reads

- The events Claude Code sends to that port: the session id, folder, tool, its input and the start of
  the last answer, to draw the card.
- The session's history file (`<session_id>.jsonl` inside Claude Code's `projects` folder), only for
  the lines with the session title.
- Claude Code's user settings (`settings.json`), to show whether its hook entries are there.

The history panel shows the last 50 notices from memory. They are never written to disk and are gone
when the program closes.

## What it writes

- `%APPDATA%\claudio-o-sinaleiro\settings.json`: your choices of sound, expiry, kinds shown,
  appearance and language.
- `%LOCALAPPDATA%\claudio-o-sinaleiro\sinaleiro.log`: start, stop, event names and session ids. Never
  the command, question, answer or title shown on a card.
- Claude Code's `settings.json`, only when you click Reinstall hooks or Uninstall, and only its own
  entries. The
  previous file stays as `settings.json.bak`.
- With Start with Windows checked, one value named `Claudio-O-Sinaleiro` under
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.
- When you click Update now, the new `Sinaleiro.exe` in place of the old one, which stays as
  `Sinaleiro.exe.old` until the next start.

Uninstall removes all of the above, except the `.bak` copy of Claude Code's settings.

Clicking a card opens a `vscode://` link on your own machine. The links in the About section open in your
browser only when you click them.
