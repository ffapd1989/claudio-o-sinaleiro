# 11 — Launch kit

**Goal.** A developer who lands on the repository understands in ten seconds what the Sinaleiro does
that Claude Code's own notification does not, installs it in one step and finds it where such tools
are listed.

## Why

- Claude Code's VS Code extension can show a Windows notification when a session finishes or needs an
  answer (`systemNotifications`, off by default). The Sinaleiro must say what it adds: the request's
  detail, the stack, the reminder, the history, the sessions panel.
- Among notifiers for coding agents, the launches that drew attention led with a demonstration and a
  personality; plain "notifications for Claude Code" posts drew almost none.
- The polished tools in this niche are for macOS. On Windows the alternatives are scripts.

## Scope

- **READMEs**, in the three languages: a short animation at the top; installation in one step; a
  table comparing the Sinaleiro with the Windows notification and the terminal bell; a table of where
  a click leads (VS Code; a terminal session's card only goes away until package 09).
- **The animation**: cards arriving, a reminder and the sessions panel are assembled from frames the
  screenshot start draws, with no desktop in them. The click that leads to the session can only be
  shown on a real desktop.
- **awesome-claude-code** (<https://github.com/hesreallyhim/awesome-claude-code>), category "Remote
  Control, Notifications & Voice I/O". Its rules: submitted by a person through the web issue form,
  never by pull request or command line; the repository at least 14 days old or with 100 stars; one
  resource at a time; a description that is not a sales pitch. The package writes the entry; the
  maintainer submits it.
- **Anthropic's plugin directory**, only if package 04 ended with a plugin.
- **Launch posts**, as drafts handed to the maintainer and not versioned: Show HN, the Claude Code
  communities, Portuguese-speaking developer communities.
- **A page on the maintainer's site**: a brief handed to the maintainer for that site's repository,
  since the page does not live here.

## Ask the maintainer

- Installation in one step. Without a package manager (`later.md`), the choice is between "download
  from Releases", which shows the SmartScreen warning, and a PowerShell line that downloads the
  release and starts it. A file PowerShell downloads carries no "downloaded from the internet" mark,
  so no warning shows, at the price of asking the user to paste a command that runs a script from the
  web.
- The click in the animation: the maintainer records it on a clean desktop with a demo project, or
  the animation shows it as two frames.
- The voice and the channels of the posts.

## Done when

- The three READMEs carry the animation and the tables, and their pictures come from the screenshot
  start.
- The entry for awesome-claude-code, the post drafts and the site's brief are in the maintainer's
  hands, with the directory submission if package 04 called for it.
