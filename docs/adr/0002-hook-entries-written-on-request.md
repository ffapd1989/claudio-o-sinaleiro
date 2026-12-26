# The program writes its own hook entries, only when asked

Until now the Sinaleiro never touched Claude Code's settings: the hook entries went in by hand. That
works for whoever wrote the program, but a person who downloads the executable would have to find the
spec, copy twelve JSON entries into `settings.json` and get every one right. So the settings window
shows whether the entries are there and has a button that writes them (Connect to Claude Code, or
Repair when some are missing).

The button writes only the Sinaleiro's own entries, only when one is missing or wrong, and keeps the
previous file as `settings.json.bak`. It never runs by itself: the program only reads the file to show
the status and to open the window at start when entries are missing.

## Considered options

- **Keep the file untouched and offer a Copy JSON button.** Safe, but the person still edits JSON by
  hand, which most will not do.
- **Write the entries at start, without asking.** The least work for the person, but a program that
  edits another program's settings unasked is exactly what people distrust, and it would fight
  whatever else manages that file.
- **Remove every entry of the Sinaleiro and write them again.** Simpler code, but it reorders the
  file on every click, and tools that compare the file with a copy of their own would see a change
  where there is none.

## Consequences

- The file is read and written with the Framework's `JavaScriptSerializer` and written back with two
  spaces of indentation: comments and the original formatting are not kept, which Claude Code's own
  settings do not have anyway.
- A file that is not a JSON object is never rewritten.
- Where something else manages `settings.json` (a dotfiles repository, a provisioning script), the
  button stays harmless when the entries are right, and a change it makes shows up there as a local
  change.
