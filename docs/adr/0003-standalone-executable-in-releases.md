# A standalone executable in GitHub releases, beside the build on each machine

ADR 0001 builds the program on each machine, so the executable carries no "downloaded from the
internet" mark. That needs Git and a terminal, which keeps out anyone who is not a developer. Now each
release on GitHub carries `Sinaleiro.exe`, built and tested by `release.ps1` on the maintainer's
machine, and it is not signed.

## Considered options

- **Only the build on each machine.** No SmartScreen warning, but only people with Git and a
  terminal can use the program.
- **Sign the executable.** No warning, but a code signing certificate costs money every year.
- **Build the release in GitHub Actions.** The same `build.ps1` would run on a Windows runner, but
  the maintainer chose to release from a local clone, with the same tests.

## Consequences

- The first run of a downloaded copy shows the SmartScreen warning ("More info", "Run anyway"), and
  some corporate antivirus may block it. README and LIMITS say so.
- A standalone copy does not update itself. The installed copy keeps updating from `main`.
- The version comes into the program at build time: the release tag, or the commit for the installed
  copy.
