# 07 — Card: reading and acting

**Goal.** The user reads everything a session asks and acts on the card without leaving what they are
doing.

## Why

- The detail is cut at the lines the settings allow (three by default), so a long command or a
  question with many options cannot be read before switching to the session.
- A card offers three actions: go to the session, dismiss, remind later. The "+N" label does nothing.
- A session without a title shows the project name twice, in the kind line and as the title.

## Scope

- **Expand** a card to its whole detail: the full command, every option of a question, every question
  when there are several, the last answer.
- **Copy** the command, the path or the text.
- **A menu on right click**: remind me (the times), copy, open the project folder, dismiss, settings.
- **"+N" opens the history.**
- **Dismiss all** and **dismiss the done ones**, from the menu and from the notification area icon.
- **No repeated name**: without a session title, the title line keeps the project name and the kind
  line shows only the kind.
- **How long the turn took**, on a done card, counted from the prompt to the stop.
- **Which subagent asks**, when the notice comes from one.
- **`.code-workspace` windows**: if "Measure first" finds the workspace's name in the window title,
  the click matches it as it matches a folder; otherwise the line in `LIMITS.md` stays.

## Constraints

- A card never takes focus (spec, "Must not happen"). The expanded card and the menu must work in a
  window that is never activated.
- Hovering still pauses the expiry, also while expanded.
- Copying happens only on the user's click, and nothing goes to disk.
- Silencing a session or a project belongs to noise control (`later.md`) and stays out of the menu.
- Two windows whose folders share a name still count as none.

## Ask the maintainer

- How a card expands: growing in place after a short hover, on a click on a chevron, or as a reading
  panel beside the stack. Build the variants.
- Whether the limit of 1,500 characters per field holds for the expanded card.

## Measure first

- A WPF context menu on a window with the no-activate style: whether it opens, closes on a click
  elsewhere and leaves the focus where it was. If not, the menu is drawn as the reminder choices are.
- Whether a `PermissionRequest` raised by a subagent carries `agent_type`, as its tool events do
  (`later.md`, "Subagents").
- What VS Code's title shows for a window opened from a `.code-workspace` file.

## Done when

- Tests for the detail shares, the turn duration, the title rule, the subagent's name and, if it
  came in, the workspace match.
- With the cursor blinking in another program's text field, expanding a card, opening its menu and
  copying leave the typing where it was.
- Screenshots of an expanded card of each kind, of the menu and of the notification area menu, at
  150%, in both themes.
- "+N", Dismiss all and Dismiss the done ones each have a test on the state they leave.
- The spec's "The card", "The click", "The stack" and "Settings" sections, the Texts table and
  `LIMITS.md` say the new behavior.
