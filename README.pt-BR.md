*Idioma: [English](README.md) · **Português** · [Español](README.es.md)*

# Sinaleiro

**Avisos do Claude Code em cartões na tela do Windows.**

[![Licença: MIT](https://img.shields.io/badge/licença-MIT-blue.svg)](LICENSE)
![Windows 10 e 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)
[![Versão mais recente](https://img.shields.io/github/v/release/ffapd1989/claudio-o-sinaleiro)](https://github.com/ffapd1989/claudio-o-sinaleiro/releases/latest)
[![Testes](https://github.com/ffapd1989/claudio-o-sinaleiro/actions/workflows/test.yml/badge.svg)](https://github.com/ffapd1989/claudio-o-sinaleiro/actions/workflows/test.yml)

Programa do Windows que avisa, em cartões no canto da tela, quando uma sessão do Claude Code pede
permissão, faz uma pergunta ou termina o turno. Cada cartão diz qual sessão chamou e o que ela quer,
e clicar nele leva à aba da sessão no VS Code. Em português, inglês e espanhol.

Funciona com o Claude Code. Não é feito pela Anthropic nem tem ligação com ela.

![Cartões na tela](docs/screenshot.png)

## Baixar e rodar

Windows 10 ou 11. Não precisa de administrador.

1. Baixe o `Sinaleiro.exe` da [versão mais recente](https://github.com/ffapd1989/claudio-o-sinaleiro/releases/latest)
   e guarde-o onde ele vai ficar, como uma pasta em Documentos.
2. Abra-o. O arquivo não é assinado, então o SmartScreen do Windows pergunta antes: clique em
   **Mais informações** e depois em **Executar assim mesmo**. As versões depois da v1.3.0 são
   construídas pelo GitHub a partir deste código: para conferir um download, rode
   `gh attestation verify Sinaleiro.exe -R ffapd1989/claudio-o-sinaleiro`
   ou compare-o com o `SHA256SUMS.txt` da versão.
3. As boas-vindas abrem. Clique em **Conectar ao Claude Code**: o Sinaleiro põe as entradas dele
   nas configurações de usuário do Claude Code (`%USERPROFILE%\.claude\settings.json`), guarda o
   arquivo anterior como `settings.json.bak` e não mexe em mais nada. **Ver o que será gravado**
   mostra as entradas antes. Reabra as sessões do Claude Code que já estavam abertas.
4. Clique em **Mostrar cartões de teste** para ver um cartão de cada tipo, e siga o último passo para
   deixar o semáforo à vista, perto do relógio: o Windows guarda ícones novos atrás da seta.
5. **Iniciar com o Windows** já vem marcado. Daí em diante, o semáforo abre as sessões ativas e o
   histórico dos últimos avisos. O botão direito leva aos ajustes e ao **Testar cartões**. Se o ícone sumir de vista, abra
   o `Sinaleiro.exe` de novo: os ajustes abrem.

Quando sai uma versão nova, uma notificação avisa; clique nela e depois em **Atualizar agora**, na seção
Sobre. **Verificar atualizações**, na mesma seção, consulta na hora.

## Do seu jeito

- Seção **Aparência** dos ajustes: tema escuro ou claro, quatro destaques, brilho ligado ou desligado,
  tamanho do ícone, fonte, tamanho da letra, linhas de texto, largura e altura mínima. Cartões de exemplo na tela
  acompanham cada mudança.
- **Lembrar de novo**: passe o mouse no cartão, clique no relógio do canto de baixo e escolha 3, 5, 10 ou 15 minutos.
- **Sessões ativas**: todas as sessões do Claude Code e o que cada uma faz (esperando você,
  trabalhando, parada ou ociosa), com os subagentes que ela roda, agrupadas por projeto ou por estado.
  O clique leva à sessão.
- **Modo janela**: o mesmo painel numa janela comum que fica aberta, que você posiciona e encaixa
  como qualquer outra, no lugar dos cartões. Fechada ou minimizada, os cartões voltam.
- **Histórico**: os últimos 50 avisos, ainda clicáveis, com busca e filtros, guardados só na memória.

## Instalar pelo código, com atualização automática

Windows 10 ou 11, com Git e VS Code.

1. Clone este repositório.
2. Na pasta do clone, rode `powershell -ExecutionPolicy Bypass -File install.ps1`. Ele monta o
   programa com o compilador que vem no Windows, roda os testes, abre o programa e o faz abrir no
   login. A cada 10 minutos, busca o `main` e troca para a versão nova quando nenhum cartão espera.
3. Na primeira vez, as boas-vindas abrem: clique em **Conectar ao Claude Code**.

## Desinstalar

Na janela de configurações, clique em **Desinstalar…** e confirme. Ele tira o Sinaleiro do Iniciar
com o Windows, tira os hooks dele do `settings.json` do Claude Code (guardando um `.bak`), apaga as
configurações e o próprio programa e fecha. A cópia instalada pelo código perde também as tarefas
agendadas; o clone fica.

## Mais

- O que o programa faz, em detalhe (em inglês): [docs/spec/notices.md](docs/spec/notices.md)
- O que não funciona, e por quê (em inglês): [LIMITS.md](LIMITS.md)
- O que mudou em cada versão (em inglês): [CHANGELOG.md](CHANGELOG.md) · O que está planejado (em inglês): [docs/roadmap](docs/roadmap/README.md)
- O que ele lê e grava na sua máquina: [PRIVACY.pt-BR.md](PRIVACY.pt-BR.md)
- Contribuir: [CONTRIBUTING.pt-BR.md](CONTRIBUTING.pt-BR.md) · Segurança:
  [SECURITY.pt-BR.md](SECURITY.pt-BR.md) · Conduta: [CODE_OF_CONDUCT.pt-BR.md](CODE_OF_CONDUCT.pt-BR.md)

## Agradecimentos

As regras de quando um aviso entra e sai, e os cinco sons, se inspiram nos alertas do Claude Code
com que o autor deste programa contribuiu para o
[plugin Claude Usage para Stream Deck](https://github.com/saeedkolivand/claude-usage-streamdeck-plugin), de Saeed Kolivand
([pull request #22](https://github.com/saeedkolivand/claude-usage-streamdeck-plugin/pull/22), licença MIT).

## Licença

[MIT](LICENSE) © 2026 Felipe Drummond · [devensor.dev](https://devensor.dev)
