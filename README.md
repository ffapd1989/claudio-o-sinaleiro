*Language: **English** · [Português](README.pt-BR.md) · [Español](README.es.md)*

# Sinaleiro

**Claude Code notices as cards on your Windows screen.**

[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)
[![Latest release](https://img.shields.io/github/v/release/ffapd1989/claudio-o-sinaleiro)](https://github.com/ffapd1989/claudio-o-sinaleiro/releases/latest)
[![Tests](https://github.com/ffapd1989/claudio-o-sinaleiro/actions/workflows/test.yml/badge.svg)](https://github.com/ffapd1989/claudio-o-sinaleiro/actions/workflows/test.yml)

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
   **Run anyway**. Releases after v1.3.0 are built by GitHub from this source: to check a download,
   run `gh attestation verify Sinaleiro.exe -R ffapd1989/claudio-o-sinaleiro`
   or compare it with the release's `SHA256SUMS.txt`.
3. The welcome opens. Click **Connect to Claude Code**: the Sinaleiro adds its entries to Claude
   Code's user settings (`%USERPROFILE%\.claude\settings.json`), keeps the previous file as
   `settings.json.bak` and touches nothing else. **See what will be written** shows the entries
   first. Reopen the Claude Code sessions that were already open.
4. Click **Show test cards** to see one card of each kind, and follow the last step to keep the
   traffic light in sight next to the clock: Windows hides new icons behind the arrow.
5. **Start with Windows** comes checked. From then on, the traffic light opens the active sessions
   and the history of recent notices; right-click it for the settings and **Test cards**. If the icon is out of sight, run
   `Sinaleiro.exe` again: the settings open.

When a new release is out, a notification says so; click it, then **Update now** in the About section.
**Check for updates**, in the same section, asks at once.

## Make it yours

- **Appearance** section of the settings: dark or light theme, four highlights, glow on or off, icon size,
  font, text size, lines of text, width and minimum height. Sample cards on screen follow each change.
- **Remind me again**: hover a card, click the clock in its bottom corner and choose 3, 5, 10 or 15 minutes.
- **Active sessions**: every Claude Code session and what it is doing (waiting for you, working,
  stopped or idle), with the subagents it runs, grouped by project or by state. A click leads to the
  session.
- **Window mode**: the same panel as a regular window that stays open, which you place and snap
  like any other, in place of the cards. Closed or minimized, the cards come back.
- **History**: the last 50 notices, still clickable, with search and filters, kept only in memory.

## Install from source, with automatic updates

Windows 10 or 11, with Git and VS Code.

1. Clone this repository.
2. In the clone, run `powershell -ExecutionPolicy Bypass -File install.ps1`. It builds the program
   with the compiler that ships with Windows, runs the tests, starts it and makes it start at
   sign-in. Every 10 minutes it fetches `main` and switches to the new version once no card is
   waiting.
3. The welcome opens the first time: click **Connect to Claude Code**.

## Uninstall

In the settings window, click **Uninstall…** and confirm. It takes the Sinaleiro out of Start with
Windows, removes its hooks from Claude Code's `settings.json` (keeping a `.bak`), deletes its settings
and the program itself, and closes. A copy installed from source also loses its scheduled tasks; the
clone stays.

## More

- What the program does, in detail: [docs/spec/notices.md](docs/spec/notices.md)
- What does not work, and why: [LIMITS.md](LIMITS.md)
- What changed in each version: [CHANGELOG.md](CHANGELOG.md) · What is planned: [docs/roadmap](docs/roadmap/README.md)
- What it reads and writes on your machine: [PRIVACY.md](PRIVACY.md)
- Contributing: [CONTRIBUTING.md](CONTRIBUTING.md) · Security: [SECURITY.md](SECURITY.md) ·
  Conduct: [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)

## Acknowledgements

The rules for when a notice comes and goes, and its five sounds, are inspired by the Claude Code
alerts that the author of this program contributed to the
[Claude Usage Stream Deck plugin](https://github.com/saeedkolivand/claude-usage-streamdeck-plugin) by Saeed Kolivand
([pull request #22](https://github.com/saeedkolivand/claude-usage-streamdeck-plugin/pull/22), MIT License).

## License

[MIT](LICENSE) © 2026 Felipe Drummond · [devensor.dev](https://devensor.dev)
