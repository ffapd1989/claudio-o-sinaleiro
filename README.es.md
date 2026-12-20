*Idioma: [English](README.md) · [Português](README.pt-BR.md) · **Español***

# Claudio, o Sinaleiro

[![Licencia: MIT](https://img.shields.io/badge/licencia-MIT-blue.svg)](LICENSE)
![Windows 10 y 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)
[![Última versión](https://img.shields.io/github/v/release/ffapd1989/claudio-o-sinaleiro)](https://github.com/ffapd1989/claudio-o-sinaleiro/releases/latest)

Programa de Windows que avisa, con tarjetas en la esquina de la pantalla, cuando una sesión de Claude
Code pide permiso, hace una pregunta o termina su turno. Cada tarjeta dice qué sesión llamó y qué
quiere, y al hacer clic lleva a la pestaña de la sesión en VS Code. En portugués, inglés y español.

Funciona con Claude Code. No está hecho por Anthropic ni tiene relación con ella.

![Tarjetas en la pantalla](docs/screenshot.png)

## Descargar y ejecutar

Windows 10 u 11. No hace falta ser administrador.

1. Descargue `Sinaleiro.exe` de la [última versión](https://github.com/ffapd1989/claudio-o-sinaleiro/releases/latest)
   y guárdelo donde se va a quedar, como una carpeta en Documentos.
2. Ábralo. El archivo no está firmado, así que SmartScreen de Windows pregunta antes: haga clic en
   **Más información** y luego en **Ejecutar de todas formas**.
3. Se abre la ventana de configuración. Haga clic en **Reinstalar hooks**: el Sinaleiro agrega sus
   entradas a la configuración de usuario de Claude Code (`%USERPROFILE%\.claude\settings.json`),
   guarda el archivo anterior como `settings.json.bak` y no toca nada más. Vuelva a abrir las sesiones
   de Claude Code que ya estaban abiertas.
4. **Iniciar con Windows** viene marcado. Desde entonces, el semáforo junto al reloj abre la
   configuración y **Probar tarjetas**.

La copia descargada no se actualiza sola: descargue la nueva versión cuando la haya.

## Instalar desde el código, con actualización automática

Windows 10 u 11, con Git y VS Code.

1. Clone este repositorio.
2. En la carpeta del clon, ejecute `powershell -ExecutionPolicy Bypass -File install.ps1`. Compila el
   programa con el compilador que trae Windows, ejecuta las pruebas, lo abre y hace que se abra al
   iniciar sesión. Cada 10 minutos busca `main` y cambia a la nueva versión cuando ninguna tarjeta
   espera.
3. Si la ventana de configuración se abre diciendo que faltan hooks, haga clic en **Reinstalar hooks**.

## Desinstalar

- **Copia descargada:** desmarque **Iniciar con Windows**, ciérrelo desde el icono y borre
  `Sinaleiro.exe` y la carpeta `%APPDATA%\claudio-o-sinaleiro`.
- **Instalado desde el código:** ciérrelo desde el icono, borre las tareas programadas
  `Claudio-O-Sinaleiro` y `Claudio-O-Sinaleiro (update)` y borre las carpetas
  `%LOCALAPPDATA%\claudio-o-sinaleiro` y `%APPDATA%\claudio-o-sinaleiro`.

En ambos casos, quite del `settings.json` de Claude Code las entradas de hook que apuntan a
`http://127.0.0.1:47822/notices`.

## Más

- Qué hace el programa, en detalle (en inglés): [docs/spec/notices.md](docs/spec/notices.md)
- Qué no funciona, y por qué (en inglés): [LIMITS.md](LIMITS.md)
- Qué lee y escribe en su equipo (en inglés): [PRIVACY.md](PRIVACY.md)
- Contribuir: [CONTRIBUTING.md](CONTRIBUTING.md) · Seguridad: [SECURITY.md](SECURITY.md) ·
  Conducta: [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)

## Agradecimientos

Las reglas de cuándo un aviso entra y sale, y los cinco sonidos, vienen de las alertas de Claude Code
del [plugin Claude Usage para Stream Deck](https://github.com/ffapd1989/claude-usage-streamdeck-plugin),
un fork de [saeedkolivand/claude-usage-streamdeck-plugin](https://github.com/saeedkolivand/claude-usage-streamdeck-plugin)
(licencia MIT).

## Licencia

[MIT](LICENSE) © 2026 Felipe Drummond · [devensor.dev](https://devensor.dev)
