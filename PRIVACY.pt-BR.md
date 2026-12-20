*Idioma: [English](PRIVACY.md) · **Português***

# Privacidade

O Sinaleiro não manda nada para lugar nenhum. Não tem telemetria, conta nem acesso à rede além de
escutar em `127.0.0.1:47822`, que só programas da mesma máquina alcançam.

## O que ele lê

- Os eventos que o Claude Code manda a essa porta: o id da sessão, a pasta, a ferramenta, a entrada
  dela e o começo da última resposta, para montar o cartão.
- O arquivo de histórico da sessão (`<session_id>.jsonl` na pasta `projects` do Claude Code), só nas
  linhas com o título da sessão.
- As configurações de usuário do Claude Code (`settings.json`), para mostrar se as entradas de hook
  dele estão lá.

## O que ele grava

- `%APPDATA%\claudio-o-sinaleiro\settings.json`: as suas escolhas de som, expiração, tipos mostrados e
  idioma.
- `%LOCALAPPDATA%\claudio-o-sinaleiro\sinaleiro.log`: início, fim, nomes de evento e ids de sessão.
  Nunca o comando, a pergunta, a resposta ou o título que o cartão mostra.
- O `settings.json` do Claude Code, só quando você clica em Reinstalar hooks, e só as entradas dele. O
  arquivo anterior fica como `settings.json.bak`.
- Com Iniciar com o Windows marcado, um valor chamado `Claudio-O-Sinaleiro` em
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.

Clicar num cartão abre um link `vscode://` na sua própria máquina. Os links da aba Sobre só abrem no
navegador quando você clica neles.
