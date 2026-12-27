# Sinaleiro

A Windows program that shows, as cards in the corner of the screen, when a Claude Code session needs
the user or finished what it was doing.

## Notices

**Notice** (pt: aviso):
A moment when a Claude Code session calls the user. It has one of four kinds: permission, question,
done or subagent.
_Avoid_: notification, alert, event

**Permission** (pt: permissão):
A notice that the session wants to use a tool and waits for the user to approve or deny it.
_Avoid_: authorization request

**Question** (pt: pergunta):
A notice that the session asked the user something and waits for the answer.

**Done** (pt: concluído):
A notice that the session finished its turn and handed control back to the user.
_Avoid_: finished, complete, ready

**Subagent notice** (pt: aviso de subagente):
A notice that a subagent finished and handed its report to the session. It is off until the user
turns it on.

**Pending notice**:
A permission or a question: the session is stopped until the user acts.

**Passing notice**:
A done or a subagent notice: the session waits for nothing, the notice only informs.

## Sessions

**Session**:
One Claude Code conversation, with its own id. It may run in a VS Code tab or in a terminal.

**Session title**:
The name the session shows on its VS Code tab and in the session list. While it has no title, the
project folder's name stands in.
_Avoid_: tab name, subject

**Agent**:
Who asks inside a session: the main conversation or one of the subagents it started. Each agent has
at most one pending notice.

**Subagent** (pt: subagente):
A helper the session starts for one task, which runs apart from the main conversation and reports back
to it. It is known by its task or, without one, by its type.
_Avoid_: task, worker, child

**Headless run**:
A session nobody watches, such as `claude -p` or an Agent SDK script. It raises no notice.

## Screen

**Card** (pt: cartão):
The small box that shows one notice in the corner of the screen.
_Avoid_: toast, popup, balloon

**Stack** (pt: pilha):
The cards on screen at the same time, one above the other.
_Avoid_: queue, list

**Look** (pt: aparência):
How every card is drawn: theme, highlight, glow, icon size, font, text size, lines, width and minimum height.
_Avoid_: skin, style

**Highlight** (pt: destaque):
How the card's body shows the kind's color: thin border, full color, blinking frame or tinted
background.

**Glow** (pt: brilho):
The colored halo around the card. It goes with any highlight and can be turned off.
_Avoid_: blur, shadow

**Remind me again** (pt: lembrar de novo):
Taking a card off the screen to bring it back some minutes later, unless the session moves on first.
In code, `Snooze`.
_Avoid_: postpone, mute

**History** (pt: histórico):
The last notices that arrived since the program started, whether or not they still hold.
_Avoid_: log, archive, notification center

**Windows quiet mode**:
The state in which Windows tells programs the user is busy (full screen, presentation). The Sinaleiro holds its cards and sounds while it lasts.
_Avoid_: do not disturb, which in the Sinaleiro would be a pause of its own, out of scope

**Expiry** (pt: expiração):
The time until the card leaves the screen by itself. "Never" means it leaves only with a click or
when the session moves on.
_Avoid_: deadline, timeout, duration

**Connector** (pt: conector):
The line on the left of a subagent card that ties it to its session's card above.
_Avoid_: branch, tree line

**Expiry bar** (pt: barra de expiração):
The thin bar under a card's text that shrinks as its expiry runs.
_Avoid_: progress bar, which would tell how far the session's work got

## Sessions

**Active sessions** (pt: sessões ativas):
The panel that lists every watched session the Sinaleiro heard from, with the state of each.
_Avoid_: dashboard, monitor, Now

**Window mode** (pt: modo janela):
The panel of active sessions and history kept open as a regular Windows window, instead of closing
at a click elsewhere. While the window is in sight, it stands in for the cards. In code, `Pinned`.
_Avoid_: pinned panel, permanent window, dock, dashboard

**Waiting for you** (pt: esperando você):
The state of a session with a permission or a question that Claude Code has not said was answered.
It follows the events, not the card.

**Working** (pt: trabalhando):
The state of a session after a prompt or a tool, or whose turn ended with a background task running.

**Stopped** (pt: parada):
The state of a session whose turn ended in an error.
_Avoid_: failed, crashed

**Idle** (pt: ociosa):
The state of a session whose turn ended, with nothing running in the background.
_Avoid_: done, which is a kind of notice

## Setup

**Hook entries** (pt: hooks):
The entries in Claude Code's user settings that send each session event to the Sinaleiro. One per
event of the spec's table, 12 in all.
_Avoid_: integration, webhook

**Connection** (pt: conexão):
Whether Claude Code's events reach the Sinaleiro: the hook entries are in place, nothing turns them
off or blocks them, and the port is listening.
_Avoid_: installation, integration

**Welcome** (pt: boas-vindas):
The window of the first start on a Windows account, with three steps: connect, see the test cards,
keep the icon in sight.
_Avoid_: onboarding, wizard, setup

**Standalone copy** (pt: cópia avulsa):
A `Sinaleiro.exe` downloaded from a release and run from wherever it was saved. It offers Start with
Windows and installs new releases on a click.
_Avoid_: portable version

**Installed copy** (pt: cópia instalada):
The program built and kept up to date by `install.ps1` from a clone of the repository.

**Release**:
A tagged version on GitHub (`vX.Y.Z`) with `Sinaleiro.exe` attached.
