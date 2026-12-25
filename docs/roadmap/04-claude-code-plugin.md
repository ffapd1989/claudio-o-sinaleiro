# 04 — Claude Code plugin: measure, then decide

**Goal.** Learn whether the Sinaleiro's hook entries can ship as a Claude Code plugin, so a user adds
them with `/plugin install` and Claude Code removes them when the plugin is uninstalled.

## Why

- No edit to the user's `settings.json`, and a removal that leaves nothing behind.
- A plugin can be listed in Anthropic's directory (package 11).
- Claude Code's documentation shows the plugin layout but does not say that `http` hooks with
  `headers` and `allowedEnvVars` are valid inside a plugin's `hooks/hooks.json`.
- Package 05 builds the connection flow and needs to know whether the plugin is part of it.

## Scope

A throwaway plugin in a scratch folder outside the repository, never committed:

- `.claude-plugin/plugin.json`, `.claude-plugin/marketplace.json` and `hooks/hooks.json` with the
  spec's entry under each event of the event table.
- `claude plugin validate`, then an installation at user scope.
- Events arriving at the port with the entrypoint header, from a VS Code session and from a terminal
  session. The settings window's "last event" line and the log show them.
- Uninstalling the plugin stops them.
- How the program can tell the plugin is enabled (`enabledPlugins` in Claude Code's user settings).
- What happens with the plugin and the `settings.json` entries both present: each event arrives twice.

## Ask the maintainer

- Before measuring: the installation changes the maintainer's own Claude Code for a few minutes and
  doubles every event meanwhile. Ask, measure, uninstall, confirm it is gone.
- After measuring: offer the plugin as the default way to connect, as an alternative beside the
  button, or not at all.

## Done when

- An ADR says what was measured and the option taken.
- If the plugin is offered, a new package in this folder says where the plugin lives, how the
  Connection status counts it and how the program deals with duplicated events, and package 05's
  brief points to it.
- The maintainer's Claude Code is as it was.

## Sources

- <https://code.claude.com/docs/en/plugins-reference.md>
- <https://code.claude.com/docs/en/plugins/install.md>
- <https://code.claude.com/docs/en/plugins/publish.md>
