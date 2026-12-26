# The hook entries do not ship as a Claude Code plugin

The Sinaleiro's hook entries could be installed by Claude Code itself, as a plugin, and removed with
it. The program keeps writing them to Claude Code's user settings on the user's click (ADR 0002), and
ships no plugin.

## Measured

With Claude Code 2.1.355, a throwaway plugin whose `hooks/hooks.json` holds the spec's `http` entry
under each event, installed at user scope and then removed:

- `claude plugin validate` accepts `http` hooks with `headers` and `allowedEnvVars` in a plugin.
- Events arrive with the entrypoint header: `claude-vscode` from a `claude -p` run started inside a
  VS Code session, `sdk-cli` from one started without that variable.
- Installing takes two commands inside Claude Code (`/plugin marketplace add`, `/plugin install`) and
  shows a permission summary that says "A hook reads every prompt you send".
- A session that was open before the plugin was installed sends nothing through it.
- With the plugin and the settings entries both pointing to the same address, each event arrives
  twice, and the two bodies are identical byte for byte.
- An enabled plugin is `"<plugin>@<marketplace>": true` under `enabledPlugins` in Claude Code's user
  settings, `false` when disabled, and has an entry in `plugins/installed_plugins.json`.
- Disabling the plugin stops its events; uninstalling it leaves the user settings identical to what
  they were, and a folder behind in `plugins/cache`.
- For a listing in Anthropic's plugin directory, the validator asks a plugin with an HTTP hook for an
  icon and a privacy policy address.

Not measured: a VS Code session opened after the installation, and an interactive terminal session.

## Considered options

- **The plugin as the way to connect.** Nothing of the user's is edited, and Claude Code removes the
  hooks. But connecting would mean typing two commands in Claude Code instead of one click, and the
  program could no longer repair entries: when an entry changes, the user would have to update the
  plugin by hand.
- **The plugin beside the button.** Two ways to connect to keep in step, a status that has to count
  both, and doubled notices whenever both are present, with nothing in the events to tell them apart.
- **No plugin.** One way to connect, which the program can check and repair.

A plugin cannot bring the program itself. Installed without the Sinaleiro running, it leaves a hook
error on every event.

## Consequences

- The settings window stays the only way to connect.
- For a user who does not want a program editing their settings, the connection screen offers the
  entries to copy and paste by hand.
- The Sinaleiro is not listed in Anthropic's plugin directory.
- Worth reopening if users ask for it, or if the directory becomes the place where such tools are
  found.
