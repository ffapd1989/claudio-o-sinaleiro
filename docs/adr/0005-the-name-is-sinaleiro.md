# The name is "Sinaleiro", and the identifiers keep `claudio-o-sinaleiro`

The program is called "Sinaleiro" wherever a person reads its name: windows, the notification area,
notifications, the READMEs and the listings outside the repository. The identifiers that machines read
keep the name the project started with.

## Considered options

- **Keep "Claudio, o Sinaleiro".** Another project for Claude Code is already called Claudio and sits
  in the lists where this one is submitted, and a product name built on a first name close to a third
  party's product invites a request to rename it once the project is known, when renaming costs more.
- **A new name in English.** Easier to search and to pronounce outside Brazil, at the price of the
  executable's name, which every release, link and installed copy already carries as `Sinaleiro.exe`.
- **Rename the identifiers too.** The repository address, the folders under `%APPDATA%` and
  `%LOCALAPPDATA%`, the `Run` value, the single-instance name and the scheduled tasks are how an
  installed copy finds its settings, its autostart and its updates. Renaming them would orphan every
  copy already installed.

## Consequences

- `Texts.Name` is "Sinaleiro" in the three languages.
- Claudio stays as the traffic light's name, in one line of the About tab.
- The identifiers still read `claudio-o-sinaleiro` or `Claudio-O-Sinaleiro`. A user sees the old name
  in the repository address, in the folder names and in the `Run` value that `PRIVACY.md` lists.
- The one-line description that goes with the name is "Claude Code notices as cards on your Windows
  screen".
