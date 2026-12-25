*Idioma: [English](PRIVACY.md) · **Português***

# Privacidade

O Sinaleiro não manda nada sobre você ou as suas sessões para lugar nenhum. Não tem telemetria nem
conta. Ele escuta em `127.0.0.1:47822`, que só programas da mesma máquina alcançam.

A cópia baixada (uma release) também pergunta ao GitHub qual é a versão mais recente ao abrir e a
cada 6 horas. O GitHub vê o seu IP e um nome genérico de programa, como em qualquer visita. A versão
nova só é baixada quando você clica em Atualizar agora. A cópia instalada pelo código nunca faz essa
consulta.

## O que ele lê

- Os eventos que o Claude Code manda a essa porta: o id da sessão, a pasta, a ferramenta, a entrada
  dela e o começo da última resposta, para montar o cartão.
- O arquivo de histórico da sessão (`<session_id>.jsonl` na pasta `projects` do Claude Code), só nas
  linhas com o título da sessão.
- As configurações de usuário do Claude Code (`settings.json`), para mostrar se as entradas de hook
  dele estão lá.

O painel de histórico mostra os últimos 50 avisos a partir da memória. Eles nunca vão para o disco e
somem quando o programa fecha.

## O que ele grava

- `%APPDATA%\claudio-o-sinaleiro\settings.json`: as suas escolhas de som, expiração, tipos mostrados,
  aparência e idioma.
- `%LOCALAPPDATA%\claudio-o-sinaleiro\sinaleiro.log`: início, fim, nomes de evento e ids de sessão.
  Nunca o comando, a pergunta, a resposta ou o título que o cartão mostra.
- O `settings.json` do Claude Code, só quando você clica em Reinstalar hooks ou Desinstalar, e só as
  entradas dele. O
  arquivo anterior fica como `settings.json.bak`.
- Com Iniciar com o Windows marcado, um valor chamado `Claudio-O-Sinaleiro` em
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.
- Quando você clica em Atualizar agora, o `Sinaleiro.exe` novo no lugar do antigo, que fica como
  `Sinaleiro.exe.old` até a próxima abertura.

O Desinstalar apaga tudo isso, menos a cópia `.bak` das configurações do Claude Code.

Clicar num cartão abre um link `vscode://` na sua própria máquina. Os links da seção Sobre só abrem no
navegador quando você clica neles.
