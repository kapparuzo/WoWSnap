# WoWSnap

WoWSnap teilt echte Spielaufnahmen zwischen Freunden in WoW Forever. Der Empfänger öffnet den Snap einmal im Spiel. Auf beiden PCs läuft die Windows-App, und ein selbst gehosteter Relay überträgt die Bilder.

## Einstieg

- [Windows-App herunterladen](https://github.com/kapparuzo/WoWSnap/releases/latest). Mit einer persönlichen Einladung übernimmt **Installieren** die Einrichtung von App und Addon.
- [Installation und Bedienung](companion/Anleitung.md)
- [Dauerhafter Betrieb des Relay](docs/relay-hosting.md)
- [Bestätigter MVP-Stand und bekannte Einschränkungen](docs/mvp-status.md)
- [Arbeitspakete für die nächste Entwicklungsphase](docs/roadmap.md)

## Entwicklung

| Ordner | Inhalt |
| --- | --- |
| `addon/WoWSnap` | Lua-Addon für Forever. Aufnahme, Freundessuche, Versandsteuerung und Eingang. |
| `companion` | Windows-App für Aufnahme, Anzeige, Einrichtung und Updates. Build mit `./companion/Build.ps1`. |
| `server` | Node.js-Relay und lokaler Übertragungstest. Test mit `node server/test-local-transfer.mjs <JPEG-Datei>`. |
| `tools` | Hilfswerkzeug für den früheren Texturversuch. |
| `docs` | MVP-Befund, Roadmap und ursprüngliches Produktkonzept. |

Der GitHub-Workflow baut die Pakete bei einem Versions-Tag im Format `vX.Y.Z`. Persönliche Einladungen und Relay-Konfigurationen liegen außerhalb der Release-Pakete.
