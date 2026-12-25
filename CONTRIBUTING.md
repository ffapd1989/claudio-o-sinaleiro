*Language: **English** · [Português](CONTRIBUTING.pt-BR.md)*

# Contributing

Issues and pull requests are welcome. For anything larger than a fix, open an issue first, so we can
agree on the behavior before the code.

## Build and test

Windows 10 or 11, nothing else to install:

```powershell
powershell -File build.ps1 -Test
```

It builds `out\Sinaleiro.exe` and `out\Tests.exe` with the C# compiler that ships with Windows,
runs the tests, starts the program once to check that its windows build, and runs the installer's
tests. To see cards without Claude Code, run `out\Sinaleiro.exe` and then
`powershell -File walkthrough.ps1`.

## How the project works

- [docs/spec/notices.md](docs/spec/notices.md) is the source of truth for behavior. A change in
  behavior changes the spec in the same pull request.
- Only C# 5 compiles (no string interpolation, no `?.`), and there is no third-party package: see
  [ADR 0001](docs/adr/0001-csharp-built-by-the-windows-compiler.md).
- Every interface text exists in Portuguese, English and Spanish, in `src/Texts.cs` and in the spec's
  "Texts" table. None goes inline in the logic.
- A change with logic comes with a test; a fixed bug starts with a test that reproduces it.
- A change the user notices adds a line under Unreleased in [CHANGELOG.md](CHANGELOG.md).
- The code carries no comments: names, tests, commit messages and the docs explain it.
- Code, commit messages and documentation are in English.
