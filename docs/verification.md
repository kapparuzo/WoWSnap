# Prüfung des nächsten WoWSnap-Builds

## Lokal und ohne zweiten Spieler

1. Windows-App mit `./companion/Build.ps1` bauen. Lua-Dateien mit einem Lua-5.1-Parser prüfen. Den Test mit `node server/test-local-transfer.mjs <720p-JPEG>` auf dem Entwicklungsrechner ausführen.
2. Übersicht, Einstellungen und Installationsfenster bei 100 % und 150 % Windows-Skalierung öffnen. Die App per Tab und Umschalt+Tab bedienen. Bei einer fehlerhaften Einladung prüfen, dass die Eingabe fokussierbar bleibt und kein Installer startet.
3. Relay mit gültiger und ungültiger Einladung prüfen. Bei unerreichbarem Relay auf Zeitüberschreitung und eine verständliche Meldung achten. Der laufende Relay und vorhandene Zugänge bleiben für diese Prüfungen erhalten.
4. Für die Overlay-Messung einen separaten Test-Snap und eine Videoaufnahme mit mindestens 120 Bildern pro Sekunde verwenden. Vorher Auflösung, UI-Skalierung, Windows-DPI, Spielmodus und FPS notieren. Im Video dieselbe geometrische Kante am Addon-Rahmen und am Bild verfolgen. Die Anzahl der Frames zwischen ihrer Positionsänderung durch die Bildrate teilen.
5. Je zehn Ziehbewegungen bei zwei WoW-UI-Skalierungen messen. Positionen über dem startenden Bildrand, Richtungswechsel und Ende der Bewegung prüfen. Die 95. Perzentile in Millisekunden mit dem Ziel von 50 ms vergleichen. Timer-Messung und sichtbare Frame-Messung separat festhalten.
6. Während der Einmalansicht Alt-Tab, Schließen, Minimieren und Monitorwechsel einzeln prüfen. Dokumentieren, ob die Bildfläche sofort verschwindet, ob sie beim Wiederöffnen versetzt erscheint und ob die Auflösung der Aufnahme mindestens 1280 × 720 beträgt.

## Anklickbaren Eingang prüfen

| Szenario | Erwartung |
| --- | --- |
| Eingang mit zwei Snaps desselben Absenders öffnen | Die Liste zeigt zwei unterscheidbare Einträge. `GET /inbox` kann wiederholt werden. Beide IDs bleiben verfügbar, bis ein Eintrag geöffnet wird. |
| Den zweiten Eintrag auswählen | Der Abruf betrifft genau die gewählte ID. Die erste Zeile bleibt verfügbar. Ein schneller Doppelklick löst höchstens einen erfolgreichen Bildabruf aus. |
| Ansicht schließen und Eingang erneut öffnen | **Schließen** führt in die WoWSnap-Übersicht. Nach erneutem Öffnen des Eingangs fehlt der verbrauchte Eintrag. Das übrige Bild lässt sich weiterhin öffnen. Ein zweiter Abruf derselben ID oder der Abruf mit dem Zugang des Absenders ergibt HTTP 404. |
| Während der Abfrage schließen | Liste und Bild verschwinden mit dem Rahmen. Eine verspätete Antwort darf die Ansicht nicht wieder öffnen. |
| Zwischen WoW und Desktop wechseln | Die Windows-Fläche verschwindet, sobald WoW den Fokus verliert. Ein Mausklick auf einen Listeneintrag lässt WoW im Vordergrund. Zurück in WoW kann die Liste wieder erscheinen. Das verbrauchte Bild bleibt geschlossen. Die Bildfläche lässt Klicks an WoW durch. |
| Rahmen bei zwei WoW-UI-Skalierungen ziehen | Die Zeilen bleiben innerhalb der Bildfläche. Titelleiste und WoW-Schaltflächen bleiben anklickbar. Bei 100 % und 150 % Windows-Skalierung prüfen, dass die Zielflächen zu den sichtbaren Zeilen passen. |
| Leerer, wartender oder fehlgeschlagener Eingang | Die App zeigt einen zum Zustand passenden Text. Bei einem Abbruch nach Verbrauch wird der Snap bei der nächsten Abfrage nicht erneut als verfügbar angezeigt. |
| Bisherigen Einzelabruf verwenden | Marker-Modus 3 öffnet weiterhin den nächsten verfügbaren Snap. Marker-Modus 5 lädt die Liste ohne Bildabruf. |

Den UI-Durchlauf vor Freigabe auf einem Testclient ausführen. Das Relay-Verhalten lässt sich unabhängig davon lokal prüfen.
## Gemeinsame Freigabe nach Wiederaufnahme des Spieltests

- Zwei Haushalte nutzen dasselbe Release und die feste HTTPS-Adresse. Erstversand, Versand an den letzten Empfänger und Empfang in beide Richtungen durchspielen.
- Zwei Snaps vom selben Absender unterscheiden und gezielt öffnen. Den zweiten Öffnungsversuch und einen Verbindungsabbruch beim Abruf prüfen. Der Test setzt die neue Eingangsliste voraus. Bis dahin ist der vorhandene Einzelabruf der Rückfallpfad.
- Eine neue Installation und ein Update aus GitHub überprüfen. Die Einladung eines bestehenden Spielers muss nach einem geplanten Neustart des Hosts weiterhin funktionieren.
- Den alten Importpfad erst nach bestandener Abnahme aus dem Standardpaket entfernen.

Zum Ergebnis gehören Build-Version, Vorher-/Nachher-Aufnahmen, Klickzahlen, gemessener Nachlauf und reproduzierbare Fehlerzustände. Keine privaten Einladungscodes in den Testbericht übernehmen.
