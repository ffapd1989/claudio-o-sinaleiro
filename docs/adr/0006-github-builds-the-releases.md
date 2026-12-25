# GitHub builds the releases

A release is built, tested and published by a workflow on a GitHub-hosted Windows machine, started by
the version tag. The maintainer's `release.ps1` only checks the clone and pushes that tag. Each
release carries `Sinaleiro.exe`, a `SHA256SUMS.txt` and a build attestation that names the commit and
the workflow that produced the file.

## Considered options

- **Build on the maintainer's machine**, as the first releases were. Nobody else can tell that the
  executable came from the published source, and signing services for open source accept only builds
  made on a hosted runner.
- **Build on GitHub and sign through such a service now.** It would remove the SmartScreen warning.
  Left for later: the request depends on a third party's approval, and the facts gathered about it are
  in `docs/roadmap/later.md`.

## Consequences

- Anyone can check a download with `gh attestation verify Sinaleiro.exe -R ffapd1989/claudio-o-sinaleiro`
  or against `SHA256SUMS.txt`.
- The executable is still not signed, and SmartScreen still asks on the first run.
- A release needs the tests of its commit to have passed on GitHub, and GitHub Actions to be
  available.
- The workflow run by hand is a trial: it builds and tests, keeps the executable as a workflow
  artifact and publishes nothing.
- The asset keeps the name `Sinaleiro.exe`, which the updater and outside links depend on.
