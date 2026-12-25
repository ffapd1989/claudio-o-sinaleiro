*Idioma: [English](CONTRIBUTING.md) · **Português***

# Contribuir

Issues e pull requests são bem-vindos. Para qualquer coisa maior que uma correção, abra uma issue
antes, para combinarmos o comportamento antes do código.

## Montar e testar

Windows 10 ou 11, sem instalar mais nada:

```powershell
powershell -File build.ps1 -Test
```

Ele monta o `out\Sinaleiro.exe` e o `out\Tests.exe` com o compilador de C# que vem no Windows, roda
os testes, abre o programa uma vez para conferir que as janelas se montam e roda os testes do
instalador. Para ver cartões sem o Claude Code, rode o `out\Sinaleiro.exe` e depois
`powershell -File walkthrough.ps1`.

## Como o projeto funciona

- A [docs/spec/notices.md](docs/spec/notices.md) é a fonte de verdade do comportamento. Mudança de
  comportamento muda a spec no mesmo pull request.
- Só C# 5 compila (sem interpolação de string, sem `?.`), e não há pacote de terceiros: veja o
  [ADR 0001](docs/adr/0001-csharp-built-by-the-windows-compiler.md).
- Todo texto da interface existe em português, inglês e espanhol, no `src/Texts.cs` e na tabela
  "Texts" da spec. Nenhum vai solto na lógica.
- Mudança com lógica vem com teste; bug corrigido começa por um teste que o reproduz.
- Mudança que o usuário percebe acrescenta uma linha em Unreleased no [CHANGELOG.md](CHANGELOG.md).
- O código não tem comentários: nomes, testes, mensagens de commit e os documentos o explicam.
- Código, mensagens de commit e documentação ficam em inglês.
