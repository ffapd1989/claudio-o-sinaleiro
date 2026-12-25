# Notices on screen

## What it is

The Sinaleiro is a Windows program that shows Claude Code notices as
cards in the bottom-right corner of the screen. Each card says the kind of notice, which session called and what it wants.
Clicking the card takes the user to that session's tab in VS Code.

The program starts with Windows and stays in the background, with an icon in the notification area,
next to the clock. It needs no Stream Deck and no VS Code extension besides Claude Code itself.

## Why

Existing notifiers for Claude Code show the standard Windows notification: system look, little
detail, and the notification ends up buried in the notification center. The Sinaleiro shows a card
of its own design, with the colors and sounds of the Claude Usage Stream Deck plugin
(<https://github.com/saeedkolivand/claude-usage-streamdeck-plugin>), more about what the session
asks, and a click that leads to the session.

## Goals

- Show permission, question and done notices from every Claude Code session on the machine.
- Say, on the card, which session called and what it asks, without opening VS Code.
- Lead to the session's tab with one click.
- Let the user choose, per kind, the expiry (including "never"), the sound and whether the kind
  shows at all, and, for every card, its look and size.
- Bring a notice back later, by a reminder set on the card or from the history.
- Run from a single downloaded executable, with the hook entries installed from its own settings
  window, or install with one command from a clone and keep itself up to date.
- Speak the user's language: Portuguese, Spanish or English, chosen in the settings or taken from
  Windows.

## Out of scope

- Approving or denying a permission from the card. Claude Code would accept the answer, but it would
  be a shortcut to let commands through without looking at the session.
- macOS and Linux.
- Sessions on other machines or in the cloud.
- Leading to a session that runs in a terminal: clicking those cards only removes them.
- A pause of the Sinaleiro's own. Windows' own quiet mode applies, as "Windows quiet mode" says.
- Hiding the card when the session's tab is already in front. The VS Code window title does not say
  which session tab is open (measured: with the Claude Code tab in front, the title says
  "Welcome"), so there is no way to know from outside.
- Editing anything in Claude Code's settings besides the Sinaleiro's own hook entries, or editing
  them without the user asking (see "Hook entries").
- A standalone copy updating without the user's click.

## Must not happen

- Slowing Claude Code down or showing an error in its VS Code panel, with the Sinaleiro running or
  not.
- Taking focus away from what the user is typing when a card appears.
- A card staying on screen after Claude Code said the session moved on (answered in VS Code,
  interrupted with Esc, ended).
- Writing to disk or to a log the command, question, answer or title the card shows.
- Opening a session in the wrong VS Code window, where it would run twice.

## How a notice arrives

Claude Code sends each session event through an `http` hook to `http://127.0.0.1:47822/notices`.
Port 47821 belongs to the Stream Deck plugin, which keeps receiving the same events through its own
hooks. Each entry:

```json
{
  "type": "http",
  "url": "http://127.0.0.1:47822/notices",
  "timeout": 2,
  "headers": { "X-Claude-Entrypoint": "$CLAUDE_CODE_ENTRYPOINT" },
  "allowedEnvVars": ["CLAUDE_CODE_ENTRYPOINT"]
}
```

The entry goes under each event of the table below, with the matcher `AskUserQuestion` on
`PreToolUse` and no matcher on the others. The settings window can write them (see "Hook entries").

With the Sinaleiro closed, Claude Code records a non-blocking hook error in the session history for
each event and prints it in headless runs. Tool results stay unchanged, and the VS Code panel does
not show it (measured on Claude Code 2.1.353); a terminal session may.

The Sinaleiro:

- listens only on `127.0.0.1`, accepts only `POST` on that path with
  `content-type: application/json`, and answers `200` with `{}` before any work. The empty answer
  approves and denies nothing;
- drops events from headless runs (the header starts with `sdk-`). An event without the header
  counts as a watched session. A `claude -p` started from inside a VS Code session inherits
  `CLAUDE_CODE_ENTRYPOINT=claude-vscode` from it, so it is not recognized as headless and its
  notices show;
- reads the session title from the session's history file (`transcript_path`): the last
  `custom-title` line, else the last `ai-title`, else the project folder. It reads only the
  session's own file (`<session_id>.jsonl`) inside the `projects` folder of a Claude Code profile. A
  session that gets a title later is read again at its next event;
- takes as the project folder the one the session started in, also from the history file: the first
  `cwd` in it that matches the name of the folder the file is in, where Claude Code writes the path
  with `-` in place of every character that is not a letter or a digit. The event's own `cwd` follows
  the session's `cd` commands, often out of the project, and counts only while the history does not
  say;
- with the port taken by another program, stays deaf, says so on the icon and tries again every 60
  seconds.

### Events

The rules are the Stream Deck plugin's, measured on Claude Code 2.1.348.

| Event | Filter | Effect |
| --- | --- | --- |
| `PermissionRequest` | any | pending permission for the agent; for `AskUserQuestion`, which also asks for permission right after its `PreToolUse`, the pending question stays a question |
| `PreToolUse` | `AskUserQuestion` | pending question for the agent |
| `Elicitation` | any | pending question (an MCP server asks for data) |
| `PostToolUse`, `PostToolUseFailure` | any | removes the agent's pending permission with the same tool and the same input, and the pending `AskUserQuestion` question |
| `ElicitationResult` | any | removes the agent's pending question |
| `UserPromptSubmit` | any | removes the main conversation's pending notice and the session's done notice |
| `Stop` | any | removes the main conversation's pending notice and shows a done notice |
| `SubagentStop` | any | removes that subagent's pending notice |
| `Interrupt`, `StopFailure` | any | removes everything from the session (Esc; API error) |
| `SessionEnd` | any | removes everything from the session |

`Notification` is left out: it repeats the permission about 6 seconds later and the done notice a
minute later.

Each agent (the main conversation or a subagent, by `agent_id`) has at most one pending notice. A new
notice from the same agent replaces its card in place, with the kind's sound. Each session has at
most one done notice: a new one replaces the previous.

## The card

By default, a dark card with the border and the left stripe in the kind's color, as in the approved
prototype (`prototype/CardPrototype.cs`) and in `docs/screenshot.png`. The look can be changed (see
"Appearance").

| Kind | Color | Icon |
| --- | --- | --- |
| Permission | `#facc15` | triangle with `!` |
| Question | `#f97316` | circle with `?` |
| Done | `#22c55e` | circle with a check mark |

Content, top to bottom:

1. The kind's word, in its color; the project folder, in gray; and, on the right, how long ago the
   notice arrived ("now", "3 min ago"), refreshed every minute.
2. The session title, emphasized, on one line, cut with an ellipsis.
3. The detail, in up to three lines, or as many as the settings say:

| Notice | Detail |
| --- | --- |
| Permission for `Bash` or `PowerShell` | the explanation Claude gave the command (`description`), if any, and the command in code font, in all the lines but one |
| Permission for `Edit`, `Write` or `NotebookEdit` | "Edit" and the file name, with the folder in gray |
| Permission for `WebFetch` | the address |
| Permission for `WebSearch` | what it will search |
| Permission for an MCP server tool (`mcp__server__tool`) | "server · tool" |
| Permission for another tool | the tool name |
| Question (`AskUserQuestion`) | the first question's text and, on the line below, the options separated by " · ". With more than one question, " · +N questions" at the end |
| MCP server question (`Elicitation`) | the server's message |
| Done | the start of the last answer (`last_assistant_message`), without formatting symbols |

With a single line of detail, the command or the text stays, and the gray part (folder, options) goes
away. With four or more, the gray part may take two.

Every detail field is cut at 1,500 characters before layout. The card has little empty space above
and below and grows only as much as the text needs, from the minimum height up.

Permission and question cards pulse the glow while on screen. Done cards do not pulse.

### Appearance

The **Appearance** section of the settings changes every card at once. While it is open, one sample
card of each kind stays in the stack, without sound or expiry, and follows each change. Real notices
of the same urgency go before the samples.

| Setting | Values | Default |
| --- | --- | --- |
| Theme | Automatic (Windows' app theme), Dark, Light | Dark |
| Highlight | Thin border; Full color (the whole card in the kind's color, dark text); Blinking frame (a thick border that pulses on permission and question); Tinted background | Thin border |
| Glow around the card | on or off, with any highlight | on |
| Icon | Large, Medium, Small; a smaller icon gives its width to the text | Large |
| Font | Segoe UI, Arial, Bahnschrift, Calibri, Cambria, Consolas, Georgia, Tahoma, Trebuchet MS, Verdana: ten that ship with Windows. Commands stay in code font | Segoe UI |
| Text size | 100% to 200%; header, title, detail, command, clock and "×" grow together, in the same proportion, and the icon keeps its own setting | 100% |
| Lines of text | 1 to 10 lines of detail, at most | 3 |
| Width | 384 to 800 px | 384 px |
| Minimum height | the text's, or 90 to 300 px; a card grows past it when the text needs | the text's |

The card is opaque, and its text uses ClearType when Windows has it on. Sizes are in Windows' scaled
pixels.

## The stack

- Cards sit in the bottom-right corner of the primary monitor's work area, above the taskbar. When
  the screen changes (a monitor plugged or unplugged, a remote desktop session starting or ending),
  the cards move to the new corner.
- The newest enters at the bottom, sliding in from the right, and pushes the others up.
- Up to four cards show, or fewer when tall cards would not fit the screen's height; one always
  shows. With more notices, pending ones go first: the newest pending ones, then the
  newest done ones, up to that number. The chosen ones stay in arrival order, and a "+N" label above them
  counts the hidden ones. When a card leaves, the next in line enters.
- When a card leaves, the ones above move down to fill its place.
- A new pending notice from the same agent changes its card's content without moving it, if the
  card is on screen. If it is hidden, the new notice counts as just arrived.
- A new done notice from the same session removes the previous one and enters at the bottom, as just
  arrived.
- Cards live only in the program's memory. If it closes or crashes, the cards on screen are lost,
  and later notices appear when it comes back (see "Crash").
- A card appears without taking focus from the window in use and does not show on the taskbar or in
  Alt+Tab.

## The click

- Clicking the card of a VS Code session (header `claude-vscode`):
  1. brings to the front the VS Code window that has the project folder open: the folder the session
     started in (see "How a notice arrives") or the closest one above it. The window is recognized by
     the root folder name in its title, which VS Code puts there by default (`${rootName}` in
     `window.title`); folders, not `.code-workspace` files. Two windows with folders of the same name
     count as none;
  2. opens the link `vscode://anthropic.claude-code/open?session=<session_id>`, which the Claude
     Code extension handles by bringing the session's tab to the front;
  3. removes the card.

  Measured: Windows lets the program bring the window to the front right after a click on a card
  that never takes focus, and the link, opened right after, goes to that window, whether the
  session's tab is already open there or not.
- With no VS Code window for that folder, the click only removes the card, so the session never
  opens in the wrong window.
- On a terminal session's card, the click only removes the card.
- An "×" appears in the card's corner on hover and removes the card without opening anything.
- A clock appears in the bottom-right corner, away from the "×" (see "Remind me again").
- Removing the card answers nothing to the session: the notice stays in VS Code.

## Remind me again

Hovering a card shows a clock in its bottom-right corner. Clicking it opens four choices to its left,
over the text: 3, 5, 10 or 15 minutes; clicking it again closes them. Choosing one takes the card off the screen; when the time is up, the card
comes back at the bottom of the stack, with its kind's sound and a new expiry. Its age still counts
from the notice's arrival.

- If the session moves on in the meantime (answered in VS Code, interrupted, ended, a new prompt),
  the reminder is cancelled, by the same rules that remove a card.
- A new request from the same agent shows at once.
- A card waiting to come back does not count in "+N", but the program does not switch to a new version
  until it does.
- If Windows quiet mode is on when the time is up, the card comes back when the quiet ends.

## History

A left click on the notification area icon, or **History** in its menu, opens a panel in the corner of
the screen with the last 50 notices, newest first, as the same cards, without glow or pulse. With
cards on screen, the panel opens beside them.

- A notice enters the history when it arrives, even if Windows quiet mode holds it. Kinds turned off
  in the settings do not enter.
- Clicking the card of a VS Code session leads to the session, as "The click" says, closes the panel
  and removes that notice's card if it is still on screen. A terminal session's card does nothing.
- Esc, the "×" or a click anywhere else closes the panel.
- The history lives only in memory: it starts empty each time the program starts, updates included.

## Expiry

Each kind has its own: never, 5 s, 10 s, 15 s, 30 s, 1 min, 2 min or 5 min. It starts counting
when the card enters the screen. With the mouse over the card, the count stops and resumes when the
mouse leaves.

"Never" holds even for a session that died without saying so (terminal killed, VS Code frozen):
its card stays until clicked. The Stream Deck plugin drops a pending notice after two hours; the
Sinaleiro does not.

| Kind | Default |
| --- | --- |
| Permission | never |
| Question | never |
| Done | 15 s |

## Sound

One sound per kind, played when the card enters: Knock (permission), Chime (question) and Ping
(done), the same tones as the Stream Deck plugin, or Alarm, Bubble or none. The sounds are built
into the program. A kind turned off in the settings shows no card and plays no sound.

One volume holds for the three kinds, from 0% (silent) to 100% (the loudest the program can play), in
steps of 5; it starts at 75%, about as loud as the plugin. The scale follows the ear, close to
Windows' own: half the slider is 12 dB below the loudest, and 10% is 40 dB below. It applies on top of
the volume Windows gives the program, which the Sinaleiro never changes.

## Windows quiet mode

While Windows tells programs that the user is busy (an app in full screen, a full-screen game or
presentation mode), the Sinaleiro shows no card and plays no sound. Do not disturb turned on by hand
is left out: Windows offers no documented way to read it. Cards on screen leave it. Notices keep arriving and leaving by the usual
rules.

When the quiet ends, the pending notices and the last done notice of each session that still hold
enter by the stack rules, with one sound only: the most urgent card's (permission, then question,
then done). Each card's expiry counts from then, and the age shown on it is the notice's arrival.

## Crash

If the Sinaleiro crashes, it reopens itself within a few seconds, without the cards that were on
screen. On the third crash within 10 minutes, it gives up until the next sign-in and says so in a
Windows notification. "Quit" in the menu and ending it in Task Manager do not count as crashes.

## Settings

The notification area icon has a menu:

- **History** opens the history panel. A left click on the icon opens it too (see "History").
- **Settings…** opens the settings window.
- **Test cards** shows a sample card of each kind, with its sound.
- **Quit** closes the program until the next sign-in.

The icon's tooltip says whether the Sinaleiro is listening or the port is taken.

The settings window follows Windows: light or dark with Windows' app theme, the Windows accent color
on its controls and a dark title bar in the dark theme. Its background is opaque, so its text uses
ClearType when Windows has it on, as the cards' does. It changes with Windows while open, and in a
high contrast theme it uses that theme's colors. It carries the program's icon, can be resized down to a minimum size and
scrolls when its content is taller than the window, which never opens taller than the screen's work
area.

A list on the left leads to five sections; each change applies at once.

**Notifications**:

- one row per kind: show (yes or no), sound (list and a play button) and expiry (list);
- **Volume** of the sounds (see "Sound"). When the slider rests, the first kind's sound plays at the
  new volume: the permission's or, if it is None, the question's, then the done's.

**Appearance**: theme, highlight, glow, icon, font, text size, lines, width and minimum height of the
cards (see "Appearance" under "The card").

**Connection**, under the heading Claude Code hooks: how many of the 12 events of the table above
have the Sinaleiro's entry in Claude Code's user settings, the path of that file, how long ago the
last event arrived (or that none arrived since the program started), and the **Reinstall hooks**
button (see "Hook entries"). The status refreshes every 2 seconds while the window is open.

**General**:

- **Language**: Automatic (Windows), Português, English or Español (see "Language");
- **Start with Windows**, only on a standalone copy (see "Installation and updates"). Checked, the
  program starts at sign-in from where it is. Unchecking it takes the program out of the sign-in;
- at the end and apart from the rest, **Uninstall…** (see "Uninstall").

**About**: the icon, the name, the line that names the traffic light (Claudio), the version and build
date, the offer of a new release when there is one (see "Updates of a standalone copy"), one sentence
on what the program does, the repository link, "Made by Felipe Drummond · devensor.dev" and, below,
the Porto Alegre skyline (the Guaíba bridge, the Gasômetro, the Santa Cruz building, the Cathedral
and the Dores church) drawn in lines, with no shading, `#006699` in the light theme and `#4AA3C7` in
the dark one, and "made in Porto Alegre" under it.

When the program starts and the hook entries are missing, or the file cannot be read, the settings
window opens by itself.

Settings live in `%APPDATA%\claudio-o-sinaleiro\settings.json`, one per Windows user. A second
Sinaleiro started in the same Windows session closes itself.

### Hook entries

The file is Claude Code's user settings: `settings.json` in `%CLAUDE_CONFIG_DIR%`, or in
`%USERPROFILE%\.claude` without that variable. An event counts as installed when one of its groups
fires for it (no matcher or `*`; on `PreToolUse`, also a matcher that lists `AskUserQuestion`) and
holds an `http` entry to the Sinaleiro's address with the entrypoint header and its allowed variable.

**Reinstall hooks** reads the file and, for each event:

- an entry to the Sinaleiro's address that is wrong is replaced in place by the right one;
- an event with no entry gets a group of its own at the end of its list;
- everything else stays as it was: other hooks, other keys, the order of the groups.

It writes only when something changed. Before writing, it keeps the previous file as
`settings.json.bak`; the new file is indented with two spaces, in UTF-8 without a byte order mark. A
file that is not a JSON object, or whose `hooks` is not an object, is never rewritten: the window
says so. Sessions already open may need to be reopened to send the events.

## Language

The interface speaks Portuguese, English or Spanish. On Automatic, the default, it follows the
Windows display language: Portuguese for `pt-*`, Spanish for `es-*` and English for everything else.
The Language list in the settings fixes one of the three. The menu, the tooltip and the window change
at once; cards already on screen keep the language they arrived in. All interface text comes from one
table per language (see "Texts"); the program's name is the same in all three.

## Installation and updates

There are two ways to have the Sinaleiro, both for the current Windows user and without
administrator rights.

**Standalone copy.** `Sinaleiro.exe` from the repository's Releases page, run from wherever it was
saved. It is not signed, so Windows SmartScreen asks for confirmation the first time ("More info",
then "Run anyway"). It offers new releases (see below). The first time it
runs on a Windows account (no settings file yet), it turns Start with Windows on; while the hook
entries are missing, its settings window opens by itself at start.

**Installed copy.** One command, run from a clone of the repository:

- builds the program from the repository's `main` on GitHub and runs its tests. A build or a test
  that fails leaves the previous version running;
- makes the Sinaleiro start at sign-in;
- every 10 minutes, fetches `main` again and, when it changed, builds and tests the new version.
  Work that has not been pushed never goes live. The new version takes over when the Sinaleiro holds
  no notice, neither on screen, nor held by Windows quiet mode, nor waiting to come back, so a waiting request is never lost.

A copy counts as installed when the installation's version pointer
(`%LOCALAPPDATA%\claudio-o-sinaleiro\current.txt`) exists. Its settings window does not offer Start
with Windows: the installation already starts it at sign-in.

### Updates of a standalone copy

A standalone copy whose version is a release (`vX.Y.Z`) asks GitHub for the latest release at start
and every 6 hours. When the latest is newer, a Windows notification says "Version X of the Sinaleiro
is available"; clicking it opens the About section, which shows "New version: X" and **Update now**.
Nothing is downloaded before that click. Then the program:

1. downloads the release's `Sinaleiro.exe` beside its own file and checks that its version is the
   one offered;
2. renames its own file to `Sinaleiro.exe.old` and puts the download in its place, or puts its own
   file back if that fails;
3. starts the new version and closes as soon as no card is waiting, as the installed copy does; the
   new version deletes the `.old` file.

A failure (no network, a folder without write permission) shows "Could not update" with the reason,
and the old version keeps running. Builds that are not releases (installed copies, development
builds) never ask GitHub.

### Uninstall

**Uninstall…** asks for confirmation and then:

- takes the program out of Start with Windows;
- removes the Sinaleiro's hook entries from Claude Code's user settings, keeping the previous file as
  `settings.json.bak`, along with any group or event they leave empty;
- deletes `%APPDATA%\claudio-o-sinaleiro`;
- on an installed copy, deletes the two scheduled tasks and `%LOCALAPPDATA%\claudio-o-sinaleiro`; on a
  standalone copy, deletes its own file and, when no installed copy shares the machine,
  `%LOCALAPPDATA%\claudio-o-sinaleiro`;
- closes. Files in use are deleted a few seconds after it closes.

The clone an installed copy was built from stays.

**Releases.** `release.ps1 vX.Y.Z`, run from a clean clone whose `main` matches GitHub's and whose
tests passed there, pushes the tag `vX.Y.Z`. GitHub then builds the program with that version on a
hosted Windows machine, runs the tests and, only if they pass, creates the release with
`Sinaleiro.exe`, a `SHA256SUMS.txt` with its checksum, a build attestation saying which commit and
workflow produced the file, and that version's section of `CHANGELOG.md` as its notes. A version
without a section is not released. The version shown in About is the release tag, or the commit for
an installed copy.

## Texts

| Text | pt | en | es |
| --- | --- | --- | --- |
| Program name | Sinaleiro | Sinaleiro | Sinaleiro |
| Permission word | PERMISSÃO | PERMISSION | PERMISO |
| Question word | PERGUNTA | QUESTION | PREGUNTA |
| Done word | CONCLUÍDO | DONE | LISTO |
| Age under a minute | agora | now | ahora |
| Age in minutes | há {n} min | {n} min ago | hace {n} min |
| Age in hours | há {n} h | {n} h ago | hace {n} h |
| File edit | Editar {arquivo} | Edit {file} | Editar {archivo} |
| More questions | +1 pergunta / +{n} perguntas | +1 question / +{n} questions | +1 pregunta / +{n} preguntas |
| Menu | Histórico · Ajustes… · Testar cartões · Sair | History · Settings… · Test cards · Quit | Historial · Ajustes… · Probar tarjetas · Salir |
| Clock's tooltip | Lembrar de novo em… | Remind me again in… | Recordar de nuevo en… |
| Empty history | Nenhum aviso desde que o Sinaleiro abriu. | No notice since the Sinaleiro started. | Ningún aviso desde que se abrió el Sinaleiro. |
| Tooltip, listening | Sinaleiro: ligado | Sinaleiro: on | Sinaleiro: encendido |
| Tooltip, port taken | Sinaleiro: porta 47822 ocupada por outro programa | Sinaleiro: port 47822 is in use by another program | Sinaleiro: puerto 47822 en uso por otro programa |
| Settings rows | Permissão · Pergunta · Concluído | Permission · Question · Done | Permiso · Pregunta · Listo |
| Settings columns | Mostrar · Som · Expira em | Show · Sound · Expires after | Mostrar · Sonido · Caduca tras |
| Play button | Ouvir | Play | Escuchar |
| Sounds | Batida · Sino · Ping · Alarme · Bolha · Nenhum | Knock · Chime · Ping · Alarm · Bubble · None | Golpe · Campana · Ping · Alarma · Burbuja · Ninguno |
| Volume label | Volume | Volume | Volumen |
| Expiry "never" | Nunca | Never | Nunca |
| Crash notice | O Sinaleiro caiu três vezes em 10 minutos e fica fechado até o próximo login. | The Sinaleiro crashed three times in 10 minutes and stays closed until the next sign-in. | El Sinaleiro falló tres veces en 10 minutos y queda cerrado hasta el próximo inicio de sesión. |
| Update failed notice | A versão nova do Sinaleiro não passou nos testes; a anterior continua. | The new version of the Sinaleiro failed its tests; the previous one keeps running. | La nueva versión del Sinaleiro no pasó las pruebas; sigue la anterior. |
| Test card question | Qual opção fica? | Which option stays? | ¿Qué opción queda? |
| Test card answer | Tudo pronto: os cartões funcionam. | All set: the cards work. | Todo listo: las tarjetas funcionan. |
| Sections | Notificações · Aparência · Conexão · Geral · Sobre | Notifications · Appearance · Connection · General · About | Notificaciones · Apariencia · Conexión · General · Acerca de |
| Appearance rows | Tema · Destaque · Brilho em volta do cartão · Ícone · Fonte · Tamanho da letra · Linhas de texto · Largura · Altura mínima | Theme · Highlight · Glow around the card · Icon · Font · Text size · Lines of text · Width · Minimum height | Tema · Resalte · Brillo alrededor de la tarjeta · Icono · Fuente · Tamaño de la letra · Líneas de texto · Ancho · Altura mínima |
| Themes | Automático (Windows) · Escuro · Claro | Automatic (Windows) · Dark · Light | Automático (Windows) · Oscuro · Claro |
| Highlights | Borda fina · Cor cheia · Moldura que pisca · Fundo tingido | Thin border · Full color · Blinking frame · Tinted background | Borde fino · Color pleno · Marco parpadeante · Fondo teñido |
| Icon sizes | Grande · Médio · Pequeno | Large · Medium · Small | Grande · Mediano · Pequeño |
| Minimum height unset | a do texto | fits the text | la del texto |
| Appearance note | Os cartões de exemplo no canto da tela mudam junto com os ajustes. | The sample cards in the corner of the screen follow these settings. | Las tarjetas de ejemplo en la esquina de la pantalla cambian con los ajustes. |
| Long sample text | `SampleLong` in `src/Texts.cs` | same | same |
| Language label | Idioma | Language | Idioma |
| Language list | Automático (Windows) · Português · English · Español | Automatic (Windows) · Português · English · Español | Automático (Windows) · Português · English · Español |
| Start with Windows | Iniciar com o Windows | Start with Windows | Iniciar con Windows |
| Hooks heading | Hooks do Claude Code | Claude Code hooks | Hooks de Claude Code |
| Hooks count | {n} de 12 eventos no settings.json | {n} of 12 events in settings.json | {n} de 12 eventos en settings.json |
| Settings file unreadable | O settings.json não é um JSON válido, e o Sinaleiro não mexe nele. | settings.json is not valid JSON, and the Sinaleiro leaves it alone. | settings.json no es un JSON válido, y el Sinaleiro no lo toca. |
| Last event | Último evento recebido: {idade} | Last event received: {age} | Último evento recibido: {edad} |
| No event yet | Nenhum evento recebido desde que o Sinaleiro abriu | No event received since the Sinaleiro started | Ningún evento recibido desde que se abrió el Sinaleiro |
| Reinstall button | Reinstalar hooks | Reinstall hooks | Reinstalar hooks |
| Hooks written | Hooks gravados. Sessões já abertas podem precisar ser reabertas. | Hooks written. Sessions already open may need to be reopened. | Hooks guardados. Puede que haya que reabrir las sesiones ya abiertas. |
| Hooks already right | Os hooks já estavam certos, e nada mudou. | The hooks were already right, and nothing changed. | Los hooks ya estaban bien, y no cambió nada. |
| Hooks not written | Não deu para gravar o settings.json: {erro} | Could not write settings.json: {error} | No se pudo guardar settings.json: {error} |
| Traffic light's name | O sinaleiro atende por Claudio. | The traffic light answers to Claudio. | El semáforo responde al nombre de Claudio. |
| About sentence | Mostra, em cartões no canto da tela, quando uma sessão do Claude Code pede permissão, faz uma pergunta ou termina o que fazia. | Shows, as cards in the corner of the screen, when a Claude Code session asks for permission, asks a question or finishes what it was doing. | Muestra, en tarjetas en la esquina de la pantalla, cuando una sesión de Claude Code pide permiso, hace una pregunta o termina lo que estaba haciendo. |
| Version | Versão {versão} | Version {version} | Versión {versión} |
| Made by | Feito por Felipe Drummond | Made by Felipe Drummond | Hecho por Felipe Drummond |
| Skyline caption | feito em Porto Alegre | made in Porto Alegre | hecho en Porto Alegre |
| New version | Versão nova: {versão} | New version: {version} | Nueva versión: {versión} |
| Update button | Atualizar agora | Update now | Actualizar ahora |
| Update notification | A versão {versão} do Sinaleiro está disponível. Clique para atualizar. | Version {version} of the Sinaleiro is available. Click to update. | La versión {versión} del Sinaleiro está disponible. Haga clic para actualizar. |
| Downloading | Baixando… | Downloading… | Descargando… |
| Update ready | Pronto. A versão nova abre assim que nenhum cartão estiver esperando. | Done. The new version opens as soon as no card is waiting. | Listo. La nueva versión se abre en cuanto ninguna tarjeta esté esperando. |
| Update failed | Não deu para atualizar: {erro} | Could not update: {error} | No se pudo actualizar: {error} |
| Uninstall button | Desinstalar… | Uninstall… | Desinstalar… |
| Uninstall confirmation | Desinstalar o Sinaleiro? Ele sai do Iniciar com o Windows, tira os hooks dele do settings.json do Claude Code (guardando um .bak), apaga as configurações e o próprio programa e fecha. | Uninstall the Sinaleiro? It leaves Start with Windows, removes its hooks from Claude Code's settings.json (keeping a .bak), deletes its settings and the program itself, and closes. | ¿Desinstalar el Sinaleiro? Sale del inicio de Windows, quita sus hooks del settings.json de Claude Code (guardando un .bak), borra su configuración y el propio programa, y se cierra. |

## To verify during construction

- That cards appear and the sound plays inside a remote desktop session.
