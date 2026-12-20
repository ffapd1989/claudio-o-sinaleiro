*Language: **English** · [Português](README.pt-BR.md) · [Español](README.es.md)*

# Claudio, o Sinaleiro

[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)
[![Latest release](https://img.shields.io/github/v/release/ffapd1989/claudio-o-sinaleiro)](https://github.com/ffapd1989/claudio-o-sinaleiro/releases/latest)

A Windows program that shows, as cards in the corner of the screen, when a Claude Code session asks
for permission, asks a question or finishes its turn. Each card says which session called and what it
wants; clicking it takes you to that session's tab in VS Code. In Portuguese, English and Spanish.

Works with Claude Code. Not made by Anthropic, nor affiliated with it.

![Cards on screen](docs/screenshot.png)

## Download and run

Windows 10 or 11. No administrator rights needed.

1. Download `Sinaleiro.exe` from the [latest release](https://github.com/ffapd1989/claudio-o-sinaleiro/releases/latest)
   and save it where it will stay, such as a folder in Documents.
2. Run it. The file is not signed, so Windows SmartScreen asks first: click **More info**, then
   **Run anyway**.
3. The settings window opens. Click **Reinstall hooks**: the Sinaleiro adds its entries to Claude
   Code's user settings (`%USERPROFILE%\.claude\settings.json`), keeps the previous file as
   `settings.json.bak` and touches nothing else. Reopen the Claude Code sessions that were already
   open.
4. **Start with Windows** comes checked. From then on, the traffic light next to the clock opens the
   settings and **Test cards**.

A downloaded copy does not update itself: download the new release when there is one.

## Install from source, with automatic updates

Windows 10 or 11, with Git and VS Code.

1. Clone this repository.
2. In the clone, run `powershell -ExecutionPolicy Bypass -File install.ps1`. It builds the program
   with the compiler that ships with Windows, runs the tests, starts it and makes it start at
   sign-in. Every 10 minutes it fetches `main` and switches to the new version once no card is
   waiting.
3. If the settings window opens saying hooks are missing, click **Reinstall hooks**.

## Uninstall

- **Downloaded copy:** uncheck **Start with Windows**, quit from the icon, then delete
  `Sinaleiro.exe` and `%APPDATA%\claudio-o-sinaleiro`.
- **Installed from source:** quit from the icon, remove the scheduled tasks `Claudio-O-Sinaleiro`
  and `Claudio-O-Sinaleiro (update)`, then delete `%LOCALAPPDATA%\claudio-o-sinaleiro` and
  `%APPDATA%\claudio-o-sinaleiro`.

In both cases, remove from Claude Code's `settings.json` the hook entries that point to
`http://127.0.0.1:47822/notices`.

## More

- What the program does, in detail: [docs/spec/notices.md](docs/spec/notices.md)
- What does not work, and why: [LIMITS.md](LIMITS.md)
- What it reads and writes on your machine: [PRIVACY.md](PRIVACY.md)
- Contributing: [CONTRIBUTING.md](CONTRIBUTING.md) · Security: [SECURITY.md](SECURITY.md) ·
  Conduct: [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)

## Acknowledgements

The rules for when a notice comes and goes, and its five sounds, come from the Claude Code alerts of
the [Claude Usage Stream Deck plugin](https://github.com/ffapd1989/claude-usage-streamdeck-plugin),
a fork of [saeedkolivand/claude-usage-streamdeck-plugin](https://github.com/saeedkolivand/claude-usage-streamdeck-plugin)
(MIT License).

## License

[MIT](LICENSE) © 2026 Felipe Drummond · [devensor.dev](https://devensor.dev)
