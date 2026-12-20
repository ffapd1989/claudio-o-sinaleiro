# A standalone copy offers new releases and installs them on a click

ADR 0003 left the standalone copy without updates: a new version meant a new download. Now a copy
built as a release asks GitHub for the latest release at start and every 6 hours, says so in a
Windows notification and in the About tab, and downloads, swaps and restarts only when the user
clicks Update now.

## Considered options

- **Update silently.** The least work for the user, but whoever controls the GitHub account would
  put code on every machine without anyone clicking anything, and the program would change under the
  user's feet.
- **Only point to the release page.** Safe, but it brings back the download, SmartScreen warning and
  manual replacement that the click avoids.

## Consequences

- The program now talks to the internet: one request to GitHub's API at start and every 6 hours, from
  release builds only. PRIVACY says so.
- A file the program downloads carries no "downloaded from the internet" mark, so updates do not show
  the SmartScreen warning.
- Windows lets a running executable be renamed but not overwritten, so the running file becomes
  `Sinaleiro.exe.old`, the download takes its name, and the next start deletes the old one.
- Copies of v1.0.0, released before this, have no updater: they need one manual download.
