*Language: **English** · [Português](PRIVACY.pt-BR.md)*

# Privacy

The Sinaleiro sends nothing anywhere. It has no telemetry, no account and no network access beyond
listening on `127.0.0.1:47822`, which only programs on the same machine can reach.

## What it reads

- The events Claude Code sends to that port: the session id, folder, tool, its input and the start of
  the last answer, to draw the card.
- The session's history file (`<session_id>.jsonl` inside Claude Code's `projects` folder), only for
  the lines with the session title.
- Claude Code's user settings (`settings.json`), to show whether its hook entries are there.

## What it writes

- `%APPDATA%\claudio-o-sinaleiro\settings.json`: your choices of sound, expiry, kinds shown and
  language.
- `%LOCALAPPDATA%\claudio-o-sinaleiro\sinaleiro.log`: start, stop, event names and session ids. Never
  the command, question, answer or title shown on a card.
- Claude Code's `settings.json`, only when you click Reinstall hooks, and only its own entries. The
  previous file stays as `settings.json.bak`.
- With Start with Windows checked, one value named `Claudio-O-Sinaleiro` under
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.

Clicking a card opens a `vscode://` link on your own machine. The links in the About tab open in your
browser only when you click them.
