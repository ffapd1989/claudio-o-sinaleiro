*Idioma: [English](README.md) · [Português](README.pt-BR.md) · **Español***

# Sinaleiro

**Avisos de Claude Code en tarjetas en la pantalla de Windows.**

[![Licencia: MIT](https://img.shields.io/badge/licencia-MIT-blue.svg)](LICENSE)
![Windows 10 y 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)
[![Última versión](https://img.shields.io/github/v/release/ffapd1989/claudio-o-sinaleiro)](https://github.com/ffapd1989/claudio-o-sinaleiro/releases/latest)
[![Pruebas](https://github.com/ffapd1989/claudio-o-sinaleiro/actions/workflows/test.yml/badge.svg)](https://github.com/ffapd1989/claudio-o-sinaleiro/actions/workflows/test.yml)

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
   **Más información** y luego en **Ejecutar de todas formas**. Las versiones posteriores a la v1.3.0
   las construye GitHub a partir de este código: para comprobar una descarga, ejecute
   `gh attestation verify Sinaleiro.exe -R ffapd1989/claudio-o-sinaleiro`
   o compárela con el `SHA256SUMS.txt` de la versión.
3. Se abre la bienvenida. Haga clic en **Conectar a Claude Code**: el Sinaleiro agrega sus
   entradas a la configuración de usuario de Claude Code (`%USERPROFILE%\.claude\settings.json`),
   guarda el archivo anterior como `settings.json.bak` y no toca nada más. **Ver lo que se
   escribirá** muestra antes las entradas. Vuelva a abrir las sesiones de Claude Code que ya estaban
   abiertas.
4. Haga clic en **Mostrar tarjetas de prueba** para ver una tarjeta de cada tipo, y siga el último
   paso para dejar el semáforo a la vista, junto al reloj: Windows guarda los iconos nuevos detrás de
   la flecha.
5. **Iniciar con Windows** viene marcado. Desde entonces, el semáforo abre las sesiones activas y
   el historial de los últimos avisos; con el botón derecho se llega a los ajustes y a **Probar tarjetas**. Si pierde de
   vista el icono, abra `Sinaleiro.exe` otra vez: se abren los ajustes.

Cuando sale una versión nueva, una notificación lo avisa; haga clic en ella y luego en **Actualizar
ahora**, en la sección Acerca de. **Buscar actualizaciones**, en la misma sección, consulta al
momento.

## A su manera

- Sección **Apariencia** de los ajustes: tema oscuro o claro, cuatro resaltes, brillo encendido o
  apagado, tamaño del icono, fuente, tamaño de la letra, líneas de texto, ancho y altura mínima. Las tarjetas de ejemplo
  en pantalla siguen cada cambio.
- **Recordar de nuevo**: pase el ratón por la tarjeta, haga clic en el reloj de la esquina de abajo y elija 3, 5, 10 o 15
  minutos.
- **Sesiones activas**: todas las sesiones de Claude Code y lo que hace cada una (esperándole,
  trabajando, detenida o inactiva), con los subagentes que ejecuta, agrupadas por proyecto o por
  estado. El clic lleva a la sesión.
- **Modo ventana**: el mismo panel en una ventana común que queda abierta, que usted coloca y
  ajusta como cualquier otra, en lugar de las tarjetas. Cerrada o minimizada, las tarjetas vuelven.
- **Historial**: los últimos 50 avisos, todavía con clic, con búsqueda y filtros, guardados solo en
  memoria.

## Instalar desde el código, con actualización automática

Windows 10 u 11, con Git y VS Code.

1. Clone este repositorio.
2. En la carpeta del clon, ejecute `powershell -ExecutionPolicy Bypass -File install.ps1`. Compila el
   programa con el compilador que trae Windows, ejecuta las pruebas, lo abre y hace que se abra al
   iniciar sesión. Cada 10 minutos busca `main` y cambia a la nueva versión cuando ninguna tarjeta
   espera.
3. La primera vez se abre la bienvenida: haga clic en **Conectar a Claude Code**.

## Desinstalar

En la ventana de configuración, haga clic en **Desinstalar…** y confirme. Saca al Sinaleiro del inicio
de Windows, quita sus hooks del `settings.json` de Claude Code (guardando un `.bak`), borra su
configuración y el propio programa, y se cierra. La copia instalada desde el código pierde también sus
tareas programadas; el clon se queda.

## Más

- Qué hace el programa, en detalle (en inglés): [docs/spec/notices.md](docs/spec/notices.md)
- Qué no funciona, y por qué (en inglés): [LIMITS.md](LIMITS.md)
- Qué cambió en cada versión (en inglés): [CHANGELOG.md](CHANGELOG.md) · Qué está planeado (en inglés): [docs/roadmap](docs/roadmap/README.md)
- Qué lee y escribe en su equipo (en inglés): [PRIVACY.md](PRIVACY.md)
- Contribuir: [CONTRIBUTING.md](CONTRIBUTING.md) · Seguridad: [SECURITY.md](SECURITY.md) ·
  Conducta: [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)

## Agradecimientos

Las reglas de cuándo un aviso entra y sale, y los cinco sonidos, se inspiran en las alertas de
Claude Code con las que el autor de este programa contribuyó al
[plugin Claude Usage para Stream Deck](https://github.com/saeedkolivand/claude-usage-streamdeck-plugin), de Saeed Kolivand
([pull request #22](https://github.com/saeedkolivand/claude-usage-streamdeck-plugin/pull/22), licencia MIT).

## Licencia

[MIT](LICENSE) © 2026 Felipe Drummond · [devensor.dev](https://devensor.dev)
