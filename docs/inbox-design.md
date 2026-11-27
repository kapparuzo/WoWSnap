# Anklickbarer Ingame-Posteingang

Die Eingangsliste erscheint im WoWSnap-Rahmen. Die Windows-App zeichnet die Liste und verarbeitet Klicks auf ihre Einträge. Das Addon steuert Position, Sichtbarkeit und Schließen über den vorhandenen Markierungsweg. Die Liste ist per Maus bedienbar. Die Titelleiste bleibt frei zum Ziehen. Sobald ein Bild angezeigt wird, lässt seine Windows-Fläche wieder alle Klicks an WoW durch.

## Datenfluss

| Aktion | Addon und Windows-App | Relay |
| --- | --- | --- |
| Eingang öffnen | Das Addon zeigt Marker-Modus 5 mit Sequenz und Rechteck. Die App zeigt innerhalb des Rechtecks einen Lade-, Leer-, Fehler- oder Listenzustand. | `GET /inbox` liefert die verfügbaren Snap-IDs und Absenderkennungen. Die Abfrage verbraucht keinen Snap. |
| Eintrag auswählen | Die App übernimmt genau die ID der ausgewählten Zeile und sperrt weitere Öffnungsversuche, solange der Abruf läuft. Die Liste zeigt die Relay-Spielernummer als **Spieler N**. | `POST /open/{id}` liefert das Bild nur dem vorgesehenen Empfänger und verbraucht den Eintrag beim Abruf. Eine bereits verbrauchte oder fremde ID liefert HTTP 404. |
| Fenster schließen | **Schließen** kehrt zur WoWSnap-Übersicht zurück. Ein erneuter Klick auf **Posteingang** zeigt die verbleibenden Einträge. Liste und Bild verschwinden. Verspätete Antworten dürfen die Ansicht nicht wieder öffnen. | Beim Schließen erfolgen keine weiteren Abrufe für diese Ansicht. |
| Einzelabruf | Mit älterer Windows-App steht `/wowsnap naechster` zur Verfügung. Der Befehl sendet Marker-Modus 3 für den Einzelabruf. | Der bisherige Abruf verwendet denselben Einzelbild-Endpunkt. |

Snap-IDs dienen der internen Auswahl. Die Zuordnung zu WoW-Charakternamen ist noch offen. Zugangsschlüssel bleiben bei Windows-App und Relay.

## Upload-Rückmeldung

Beim Senden meldet das Addon Auftrag und Position an die Windows-App. Die App zeigt den laufenden Upload im WoWSnap-Fenster und bestätigt den Versand erst nach erfolgreicher Antwort des Relays. Der Empfänger öffnet später den Snap aus der Liste. Der Sendestatus sagt aus, ob der Relay die Aufnahme angenommen hat. Er bleibt bis zu 14 Sekunden sichtbar. Bei einem Verbindungsfehler bleibt der Versand unbestätigt. Danach kehrt WoWSnap zur Übersicht zurück.

## Verhalten bei Fokuswechsel und Abruffehler

Bei Alt-Tab oder Minimieren blendet die App die Windows-Fläche aus. Beim Zurückwechseln darf die App die Eingangsliste erneut laden. Ein bereits verbrauchter Snap erscheint dabei nicht erneut. Die App stellt das bereits angezeigte Bild nach dem Fokuswechsel nicht wieder her. Beim Ziehen bleibt die Liste innerhalb des Addon-Rechtecks. Klicks außerhalb dieses Rechtecks gehen weiterhin an WoW.

Der Relay verbraucht einen Snap heute beim Abruf. Ein unterbrochener Download kann das Bild deshalb bereits verbraucht haben. In diesem Fall aktualisiert die App den Eingang und zeigt den Fehler an. Ein zusätzlicher automatischer Bildabruf würde die Einmalansicht unklar machen. Eine Wiederherstellung nach unterbrochenem Abruf bleibt eine eigene Produktentscheidung.

Die [Prüfung des nächsten Builds](verification.md) beschreibt die Abnahme der Positions- und Fokuswechsel im Spiel. Die gemeinsame Freigabe ist verschoben.
