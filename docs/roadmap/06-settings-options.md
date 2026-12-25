# 06 — Settings options

**Goal.** The user decides where the cards show, how many, and can undo, carry and inspect their
settings.

## Why

- Cards show only in the bottom-right corner of the primary monitor, where Windows' own notifications
  show.
- The stack limit (4) and the reminder times (3, 5, 10, 15 minutes) are fixed.
- No setting can be put back to its default, and settings do not travel between machines.
- A standalone copy checks for releases on its own schedule and shows nothing about what a release
  brings.

## Scope

- **Position**: corner (four), monitor (primary, the one with the mouse, or a chosen one) and distance
  from the edge. The entrance, the "+N" label and the history panel follow the corner. A chosen
  monitor that is unplugged counts as the primary until it comes back.
- **Most cards in the stack**, 1 to 6.
- **Reminder times**: the four values offered on the card.
- **Restore defaults**, per section.
- **Preview inside the window**, drawn with the card's own component, so the effect of a change is
  seen without looking for the sample cards on screen.
- **Export and import** the settings as one file.
- **Updates**, on a standalone copy: Check now, and the notes of the release offered, taken from the
  release the updater already asks GitHub about.
- **About**: Report a problem (opens the bug form (`.github/ISSUE_TEMPLATE/bug.yml`, fields `version` and `windows`) with the version and the Windows
  version filled in through the address, sending nothing by itself), What's new (the changelog),
  license and privacy.

## Constraints

- New fields get defaults that keep today's behavior, and an old `settings.json` loads unchanged.
- An imported file is validated field by field, as `UserSettings.Load` does.

## Ask the maintainer

- With the cards in a top corner, does the newest enter at the top?
- "The monitor with the mouse": decided when a card arrives, or when the stack becomes empty?
- Whether the sample cards on screen stay once the preview lives in the window.
- The range of a reminder time. Recommended: whole minutes from 1 to 240.
- The check on a second monitor needs one scaled differently from the primary: ask the maintainer
  to look at it, with the steps.

## Measure first

- Card positions on two monitors with different scaling. The program is aware of each monitor's
  scaling (`src/app.manifest`), but `CardStack` and `HistoryWindow` place windows from
  `SystemParameters.WorkArea`, which describes the primary monitor only.

## Done when

- Tests for defaults, for loading an old file, for exporting and importing back, for importing a
  broken file, for restoring a section and for the stack limit.
- Screenshots of the stack in each corner at 150%, of the preview, of the Updates block with a
  release offered, and the maintainer's confirmation on a second monitor.
- Check now with no network shows the reason and changes nothing.
- The spec's "Appearance", "The stack", "Remind me again", "History", "Settings" and "Updates of a
  standalone copy" sections, `PRIVACY.md` and `LIMITS.md` say the new behavior.
