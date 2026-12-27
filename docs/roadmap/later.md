# Later

Fronts that were considered and are not planned now, with the facts already gathered, so that taking
one up does not start from zero. A fact marked "unconfirmed" came from a secondary source or was not
measured.

## Notification area and Windows integration

- The icon as a live traffic light: the lit color says the most urgent state, the tooltip counts.
  Windows' guidance allows one status overlay and no flashing:
  <https://learn.microsoft.com/en-us/windows/win32/uxguide/winenv-notification>.
- A native menu with Pause, Clear cards, Sessions, History, Settings, Check for updates, Report a
  problem and Quit. The current one is a WinForms menu, with no dark mode.
- Windows notifications with a button for the update and crash notices, in place of balloon tips.
- A Start menu shortcut and an entry in Installed apps.
- Start with Windows that tells the truth when the user turns it off in Task Manager (`Autostart`
  reads only the `Run` value).
- A global shortcut: go to the most urgent session, dismiss all, open the history.
- Do not disturb turned on by hand. `ToastNotificationManagerForUser.NotificationMode` reports it from
  Windows 11 build 23504 on, so the spec's "no documented way" no longer holds:
  <https://learn.microsoft.com/en-us/uwp/api/windows.ui.notifications.toastnotificationmanagerforuser.notificationmode>.
  Calling a Windows Runtime API from the Windows `csc.exe` without the Windows SDK is unconfirmed.
- Hold cards while the screen is locked and show a summary on return.
- Hide cards from screen sharing and recordings.
- No sound while the microphone is in use.
- Still to measure: remote desktop (open in the spec), ARM64, Windows 10, two users signed in at once
  (the port is one per machine).

## Accessibility and keyboard

- Narrator announcing each new card. Only a VS Code session's card in the history has an accessible
  name today. WPF offers
  `AutomationPeer.RaiseNotificationEvent`:
  <https://learn.microsoft.com/en-us/dotnet/api/system.windows.automation.peers.automationpeer.raisenotificationevent>.
- Cards reachable by keyboard.
- No slide and no endless pulse when Windows' animation effects are off
  (`SystemParameters.ClientAreaAnimation`).
- High contrast themes with the system's colors.
- Windows' text size as the starting point of the card's text size.
- Measured contrast of the gray text in both themes and the four highlights.
- Larger "×" and clock, reachable without hovering.

## Subagents

What a session's subagents let the Sinaleiro show: how many run, which ones, on what and for how
long, in the session's row; and a notice when one finishes, off by default, because a session starts
them by the dozen.

- Measured on Claude Code 2.1.355, in a headless session with one foreground and one background
  subagent. What already arrives through today's hook entries:

  | Event | What it says about the subagent |
  | --- | --- |
  | `PostToolUse` of the `Agent` tool | in `tool_input`, its `description` and `subagent_type`; in `tool_response`, its `agentId` and its `status`: `async_launched` as a background one starts, `completed` once a foreground one ends |
  | `PostToolUse` of any tool a subagent uses | its `agent_id` and `agent_type`, with the tool and its input |
  | `SubagentStop` | its `agent_id`, `agent_type` and, in `last_assistant_message`, its report; `background_tasks` still lists it as running |
  | `Stop` | in `background_tasks`, the `id`, `description` and `agent_type` of each one still running |

- What needs a new hook entry, and so a repair in every installation: `SubagentStart`, with
  `agent_id` and `agent_type` but no description, which also arrives through an `http` hook. Without
  it, a foreground subagent shows only after its first tool.
- Not measured: what arrives when a subagent is interrupted. One that never says it ended would
  count as running, so the count needs a limit of its own.
- <https://github.com/Marescaa/wavemascot> takes the notice from `SubagentStop` and the count from the
  files `<session>/subagents/agent-*.meta.json`, where a subagent runs until `finished`, for at most
  10 minutes without writing. Claude Code does not document those files.
- `SubagentStart` and `SubagentStop`: <https://code.claude.com/docs/en/hooks>.

## Noise control

- A pause of the Sinaleiro's own (30 minutes, 1 hour, until tomorrow). The spec has it out of scope.
- A done notice only when the turn took longer than a chosen time.
- Quieter when the project's window is already in front. Most notifiers do it.
- Rules per project and per session: silence, a sound of its own.
- Quiet hours.
- Ring again when a permission waits longer than a chosen time.
- A sound file of the user's, a volume per kind, the output device.
- A short delay before showing a permission Claude Code settles by itself within a second.

## Trust and distribution

- GitHub already builds the releases, with a checksum file and a build attestation (ADR 0006).
- Signing, for an individual in Brazil:

  | Option | Cost | Notes |
  | --- | --- | --- |
  | SignPath Foundation | free | open source only, builds on GitHub's hosted runners only, every release approved by hand, publisher shown as "SignPath Foundation": <https://signpath.org/terms> |
  | Certum Open Source | about €49 a year | the certificate carries the person's name; signing from CI has no official path: <https://shop.certum.eu/open-source-code-signing-on-simplysign.html> |
  | Azure Artifact Signing | not available | individuals only in the USA and Canada: <https://learn.microsoft.com/en-us/azure/artifact-signing/quickstart> |
  | OV or EV from a certificate authority | $150 a year and up | EV no longer skips the SmartScreen warning: <https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation> |

- Immutable releases are a repository setting still to turn on.
- winget accepts a bare executable as a `portable` package, unsigned. Its upgrade copies over the file
  and fails while the program runs, and an executable that replaced itself counts as modified. The
  in-app updater must turn itself off in a copy winget or Scoop installed:
  <https://github.com/microsoft/winget-pkgs/blob/master/doc/Policies.md>.
- Scoop: an own bucket has no gate; the Extras bucket asks for 100 stars.
- The updater checks only the version of what it downloads.
- A written threat model in `SECURITY.md`.

## Microsoft Store

- The packaged (MSIX) route costs nothing: registration is free for individuals through
  <https://storedeveloper.microsoft.com>, and the Store signs the package. The installer route needs a
  paid certificate. Policies:
  <https://learn.microsoft.com/en-us/windows/apps/publish/store-policies>.
- What the package forces on the program:
  1. A packaging step in the build, with a manifest, logos and a version ending in `.0`.
  2. Knowing at run time that it is packaged.
  3. Start with Windows through the package's startup task. The `Run` value is invisible to Windows
     from inside a package.
  4. No updater and no request to GitHub.
  5. Uninstall becomes Remove hooks. A package runs no code when uninstalled, so hook entries stay
     behind unless the user removes them first. No supported fix exists; the description must say so.
  6. A way for the reviewer, who has no Claude Code, to see cards, and notes for certification.
  7. A privacy policy address (policy 10.5.1) and the dependency on Claude Code at the start of the
     description (10.2.4).
  8. A rule for the Store copy and a standalone copy on the same port.
- Policy 10.9 asks products to respect the system's notification settings: do not disturb turned on by
  hand would need to be respected.
- Unconfirmed: the listener on `127.0.0.1` inside a package, bringing another program's window to the
  front, opening `vscode://` links, and whether the full-trust capability is approved without
  questions.
- Listing: a description, at least one screenshot of 1366×768 or larger, a 300×300 icon, up to seven
  search terms, in each declared language.

## Other editors, terminals and agents

Not planned because the maintainer cannot test them.

- Cursor, VS Code Insiders, VSCodium, Windsurf: `SessionLink` looks only for the `Code` process and
  opens only `vscode://` links.
- WezTerm (`wezterm cli activate-pane`) and other terminals.
- Codex CLI, GitHub Copilot CLI and Gemini CLI send events close to Claude Code's, with a session id
  and a folder: <https://docs.github.com/en/copilot/reference/hooks-configuration>,
  <https://geminicli.com/docs/hooks/reference/>.
- WSL, remote SSH and dev containers.

## Further out

- Approving or denying from the card. Claude Code accepts the decision in the hook's answer; what its
  own dialog does while a hook holds the request is not documented. The spec has it out of scope.
- An open local interface and a command line, so any script can show a card.
- The hook entries as a Claude Code plugin, and with it a listing in Anthropic's plugin directory.
  Measured and left out: ADR 0007.
- A push to the phone when the user is away. The card's content would leave the machine.
- Sound packs and themes from the community.
- A notice that the usage limit was renewed. The reset time is only in the status line's data
  (`rate_limits`): <https://code.claude.com/docs/en/statusline.md>.
- A history kept on disk. Decided against: nothing a card shows goes to disk.
- A newer .NET or another interface toolkit. ADR 0001 holds.
