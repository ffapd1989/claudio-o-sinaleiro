*Idioma: [English](SECURITY.md) · **Português***

# Segurança

Não abra issue pública para uma vulnerabilidade. Comunique-a em particular pelo
[relato privado de vulnerabilidade do GitHub](https://github.com/ffapd1989/claudio-o-sinaleiro/security/advisories/new),
com o que encontrou, como reproduzir e a versão que aparece na aba Sobre.

Só a versão mais recente recebe correção. A resposta vem assim que o mantenedor puder olhar: é um
projeto de uma pessoa só.

Vale saber: o programa só escuta em `127.0.0.1`, responde a todo pedido com um `{}` vazio, nunca
aprova nem nega nada pelo Claude Code e só grava nas configurações do Claude Code quando o usuário
clica em Conectar ao Claude Code, Reparar, Remover hooks ou Desinstalar. A release só baixa versão nova quando o usuário clica em
Atualizar agora, e confere que o arquivo baixado traz a versão oferecida.
