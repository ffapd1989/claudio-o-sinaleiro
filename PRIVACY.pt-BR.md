*Idioma: [English](PRIVACY.md) · **Português***

# Privacidade

O Sinaleiro não manda nada sobre você ou as suas sessões para lugar nenhum. Não tem telemetria nem
conta. Ele escuta em `127.0.0.1:47822`, que só programas da mesma máquina alcançam.

A cópia baixada (uma release) também pergunta ao GitHub qual é a versão mais recente ao abrir, a
cada 6 horas e quando você clica em Verificar atualizações. O GitHub vê o seu IP e um nome genérico de programa, como em qualquer visita. A versão
nova só é baixada quando você clica em Atualizar agora. A cópia instalada pelo código nunca faz essa
consulta.

## O que ele lê

- Os eventos que o Claude Code manda a essa porta: o id da sessão, a pasta, a ferramenta, a entrada
  dela e o começo da última resposta, para montar o cartão, e os nomes e relatórios dos subagentes
  da sessão.
- O arquivo de histórico da sessão (`<session_id>.jsonl` na pasta `projects` do Claude Code), só nas
  linhas com o título da sessão.
- As configurações de usuário do Claude Code (`settings.json`), para mostrar se as entradas de hook
  dele estão lá e se os hooks estão desligados.
- As configurações gerenciadas do Claude Code, onde uma organização as definiu (os arquivos em
  `%ProgramFiles%\ClaudeCode`, o `remote-settings.json` da pasta do Claude Code e o valor `Settings`
  em `SOFTWARE\Policies\ClaudeCode`, no registro), só para saber se elas bloqueiam as entradas de
  hook dele.

O painel mostra as sessões ativas e os últimos 50 avisos a partir da memória. Eles nunca vão para o
disco e somem quando o programa fecha.

## O que ele grava

- `%APPDATA%\claudio-o-sinaleiro\settings.json`: as suas escolhas de som, expiração, tipos mostrados,
  aparência e idioma, e o lugar do painel e da janela dele na tela.
- `%LOCALAPPDATA%\claudio-o-sinaleiro\sinaleiro.log`: início, fim, nomes de evento e ids de sessão.
  Nunca o comando, a pergunta, a resposta ou o título que o cartão mostra.
- O `settings.json` do Claude Code, só quando você clica em Conectar ao Claude Code, Reparar,
  Remover hooks ou Desinstalar, e só as entradas dele. O arquivo anterior fica como
  `settings.json.bak`.
- A área de transferência, só quando você clica em Copiar, ao lado das entradas de hook, e só essas
  entradas.
- Com Iniciar com o Windows marcado, um valor chamado `Claudio-O-Sinaleiro` em
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.
- Quando você clica em Atualizar agora, o `Sinaleiro.exe` novo no lugar do antigo, que fica como
  `Sinaleiro.exe.old` até a próxima abertura.

O Desinstalar apaga tudo isso, menos a cópia `.bak` das configurações do Claude Code.

Clicar num cartão abre um link `vscode://` na sua própria máquina. Os links da seção Sobre e o Como
instalar o Claude Code só abrem no navegador quando você clica neles. O Mostrar cartões de teste
manda um evento do programa para a própria porta dele, na mesma máquina.
