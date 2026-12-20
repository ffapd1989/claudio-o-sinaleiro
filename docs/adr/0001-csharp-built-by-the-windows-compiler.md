# C# and WPF, built on each machine by the compiler that ships with Windows

The Sinaleiro is a single C# executable, with its screen in WPF, on .NET Framework 4.8. Every
Windows 10 and 11 already has that .NET and its compiler, `csc.exe`
(`C:\Windows\Microsoft.NET\Framework64\v4.0.30319`). So the installer builds the program on each
machine from the source, installs nothing else and keeps no executable in the repository. An
executable built on the machine itself carries no "downloaded from the internet" mark, and Windows
does not ask for confirmation to run it.

## Considered options

- **Inside the Stream Deck plugin.** The plugin already receives the events and has the queue.
  Rejected: the card must show without the Stream Deck app running, including on machines without
  one.
- **A Node service with the plugin's rules, plus a C# window just for drawing.** It would reuse the
  tested rules, but it means two processes, two languages and Node as a runtime dependency.
- **Electron.** About 100 MB on each machine to draw a card.
- **A VS Code extension.** The card would only show inside VS Code, with its look.
- **HTA or a Chrome app window.** HTA is old technology that antivirus software watches. A Chrome
  window is a browser, which was ruled out.
- **Current C# on .NET 10, with the .NET SDK on each machine.** About 1 GB and an installer that
  needs administrator rights, which a corporate machine may refuse, plus one more piece to keep up
  to date.
- **A newer C# compiler downloaded from NuGet at install time, targeting .NET Framework.** It
  depends on nuget.org being reachable from each machine, which a corporate proxy may block.
- **Build once and distribute the executable.** A downloaded executable carries the "downloaded from
  the internet" mark, and SmartScreen and corporate antivirus tend to block unsigned executables
  from outside. A release executable stays possible later: the same build script runs on a Windows
  CI runner.

## Consequences

- The Windows `csc.exe` only accepts C# 5: no string interpolation, no `?.`, no tuples and no modern
  JSON reader. JSON comes from `JavaScriptSerializer` (`System.Web.Extensions.dll`) in the Framework
  itself. The cost is longer code, with no difference for the user.
- What runs is the repository's `main`: the installer builds from it, runs the tests and only then
  switches versions.
- The rules for when a notice enters and leaves (the event table in the spec) are rewritten in C#
  from `src/claude-alerts.ts` of the Stream Deck plugin, with the same test cases.
- The tests are built by the same `csc.exe`, as a test executable of their own, with no third-party
  test framework.
- The program runs only on Windows.
- The Sinaleiro has its own port (47822) and hooks. The Stream Deck plugin keeps its own (47821), and
  neither depends on the other.
