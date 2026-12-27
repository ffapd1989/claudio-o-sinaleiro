# 08 — Plan card, stopped card, risk mark

**Goal.** A plan waiting for approval reads as a plan, a session that stopped on an error says so, and
a destructive command stands out.

## Why

- A plan waiting for approval arrives as a permission for a tool called `ExitPlanMode`, and the card
  shows only that tool name (the case for other tools in `src/Detail.cs`).
- When a session stops on an API error or on the usage limit (`StopFailure`), the Sinaleiro only
  removes that session's cards. The user learns nothing.
- Every permission looks the same, whether it lists files or deletes a folder.

## Scope

- **Plan card**: the start of the plan as the detail, under a word of its own.
- **Stopped**, a fifth kind in red: shown on `StopFailure`, saying why in the user's words (usage
  limit reached, sign-in failed, billing, server error, answer too long, or a general sentence for a
  reason the program does not know). It has its own row in the settings (show, sound, expiry) and
  its sample in Test cards. An interruption by the user (`Interrupt`) stays silent.
- **Risk mark**: a red marker on a permission whose command matches a short list of destructive
  patterns. It never blocks or delays anything.

## Constraints

- A new kind reaches every place that tells kinds apart: search for `NoticeKind`. `Notice.Pending`
  says which kinds wait for the user (pulse, stack order, the one-per-agent rule); the others rank by
  their order in the enum, and the stopped kind comes before done.
- `StopFailure` is already among the hook entries. If telling the reasons apart needs one entry per
  matcher, that is a hook entry change (roadmap README, "Decisions").
- A stop by usage limit or billing cannot be provoked on demand. Without a captured event, the
  fixture is built from the documentation and marked as such in its name, and the card falls back to
  the general sentence for anything it does not recognize.

## Ask the maintainer

- The new kind's word in the three languages, its icon, default sound and default expiry.
- Its behavior, with a recommendation: it ranks after permission and question and before done, does
  not pulse, replaces the session's done notice, and leaves on the session's next prompt or end.
- Which stop reasons show a card.
- Whether the plan card takes the permission's color or the question's.
- The list of risky patterns and the marker's look, from variants.
- To approve a plan in a VS Code session while the listener script captures it.

## Measure first

- `StopFailure`: which fields it carries. The documentation lists only the matcher values
  (`rate_limit`, `authentication_failed`, `billing_error`, `server_error`, `max_output_tokens` and
  others): <https://code.claude.com/docs/en/hooks.md>.
- What follows a stop by usage limit: whether the session resumes by itself and which events say so.
- `PermissionRequest` for `ExitPlanMode` in a VS Code session: the fields of its input.

## Not in this package

A notice that the usage limit was renewed. The reset time exists only in the status line's data, which
hooks do not carry (`later.md`).

## Done when

- A fixture and a test for each new rule in the spec's event table, for the plan's detail and for
  each risky pattern, with commands that must not match.
- Screenshots of the five kinds in each highlight and both themes, and of a marked permission.
- The spec's event table, kinds table, detail table, stack and quiet mode rules and Texts table, and
  `GLOSSARY.md`, carry the new kind.
- `walkthrough.ps1` and `docs/screenshot.png` show it.
