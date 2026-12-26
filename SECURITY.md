*Language: **English** · [Português](SECURITY.pt-BR.md)*

# Security

Please do not open a public issue for a vulnerability. Report it privately through
[GitHub's private vulnerability reporting](https://github.com/ffapd1989/claudio-o-sinaleiro/security/advisories/new),
with what you found, how to reproduce it and the version shown in the About tab.

Only the latest release is supported. You will get an answer as soon as the maintainer can look at it;
this is a one-person project.

Worth knowing: the program listens only on `127.0.0.1`, answers every request with an empty `{}`,
never approves or denies anything for Claude Code, and writes Claude Code's settings only when the
user clicks Connect to Claude Code, Repair, Remove hooks or Uninstall. A release build downloads a new version only when the user
clicks Update now, and checks that the download carries the version offered.
