# 02 — Repository hygiene

**Goal.** A visitor finds what changed, how to report a problem and what is coming, and the later
packages have the tools they need: pictures drawn by the build and a way to capture real events.

## Scope

- **`CHANGELOG.md`**, in the Keep a Changelog format, filled from the existing releases. `release.ps1`
  takes the release notes from it.
- **Issue forms**, in English: a bug form asking for the Sinaleiro's version, the Windows version, the
  Claude Code version and where the session runs; a feature form. A pull request template pointing to
  `CONTRIBUTING.md`.
- **Screenshot start**: a start mode beside `--smoke` that draws the cards, the history and each
  settings screen into image files, in a chosen language and theme, without the running program and
  without the port. `docs/screenshot.png` and every picture in the READMEs come from it. It draws
  what exists today; each later package adds its screens.
- **Listener script**: a script that takes the Sinaleiro's port while the program is closed, answers
  each event as the program does and saves each body to a folder outside the repository. It serves
  the "Measure first" items of the later packages (roadmap README, "Measuring with real sessions").
- **The roadmap** linked from the READMEs' "More".

## Constraints

- Nothing from the maintainer's machines in a generated picture: the samples are the placeholders the
  program already draws.
- The release still comes from `release.ps1` on a clean clone (ADR 0003).

## Ask the maintainer

Each of these changes what the public sees on GitHub; show the proposal and apply after a yes.

- The list of labels (with `good first issue`), turning Discussions on, the topics and the homepage
  address.
- A workflow that runs `build.ps1 -Test` on every push and pull request. It belongs to the trust and
  distribution front in `later.md`, and a contributor's pull request has no check without it.
  Recommended: bring it into this package.
- The social preview image: the repository settings take it only by hand.

## Measure first

- If the workflow comes in: whether the hosted Windows runner has the compiler and the WPF folder
  `build.ps1` uses, and whether the smoke start can open windows there. The runner's image lists
  .NET Framework 4.8 but not those paths:
  <https://github.com/actions/runner-images/blob/main/images/windows/Windows2025-Readme.md>.

## Done when

- The forms render on GitHub, and the labels, topics and Discussions the maintainer approved are
  there.
- One command, named in `AGENTS.md`, regenerates the pictures in the READMEs.
- The listener script, named in `AGENTS.md`, saved the events of one `claude -p` run.
- `release.ps1` refuses a version with no entry in `CHANGELOG.md`.
- The READMEs link the roadmap.
