# Bestätigter MVP-Stand

Der Nutzer hat den erfolgreichen Versand an seinen Freund über zwei Haushalte bestätigt. Grundlage ist der Entwicklungsstand um v0.1.3. Die Windows-App war auf beiden PCs eingerichtet. Der Host betrieb den Relay lokal und nutzte für den Test einen HTTPS-Tunnel. Im Spiel hat der Absender einen Snap aufgenommen, seinen Freund ausgewählt und gesendet. Beim Empfänger erschien das Bild im WoWSnap-Fenster. Für diesen Empfang war kein UI-Neuladen nötig.

## So funktioniert die aktuelle Version

| Teil | Technischer Stand |
| --- | --- |
| Aufnahme | Das Addon blendet sein Fenster aus. Die Windows-App erfasst das WoW-Fenster und hält das JPEG im Arbeitsspeicher. Die native WoW-Fotovorschau wird separat erstellt. Bei Bewegung können Vorschau und versendetes Bild leicht voneinander abweichen. |
| Freunde und Versand | Das Addon fragt WoW-Freunde ab und erhält von erreichbaren WoWSnap-Installationen eine Relay-Spielernummer. Nach der Auswahl überträgt die App das JPEG per HTTP-Anfrage an den Relay. |
| Eingang | Die App fragt den Relay regelmäßig ab. Beim Klick auf **Eingang öffnen** ruft sie den ersten Snap ab. Ein durchklickbares Windows-Overlay zeichnet das Bild über der Bildfläche des Addons. |
| Einmalansicht | Der Relay entfernt den Snap beim Abruf. Ein lokaler Test hat bestätigt, dass zwei parallele Abrufe desselben Snaps nur eine erfolgreiche Antwort erzeugen. Die Anzeige endet beim Schließen des WoWSnap-Fensters. |
| Einrichtung und Updates | Die eigenständige Windows-Datei installiert Addon und App nach Eingabe einer persönlichen Einladung. Der Updater lädt App und Addon aus den GitHub-Releases. |

## Befunde aus dem Spieltest

- **Overlay zieht beim Verschieben nach.** Die App liest die Positionsmarkierung auf ihrem Windows-UI-Thread alle 100 ms und verschiebt anschließend das Overlay. Das erklärt eine mögliche Verzögerung. Die tatsächliche Latenz wurde noch nicht gemessen.
- **Zu viele Aktionen.** Aufnehmen, Freunde prüfen, Empfänger durchschalten, senden und Eingang öffnen sind getrennte Bedienaktionen. Die Liste zeigt keine direkt anklickbaren ungelesenen Snaps.
- **Server-Einrichtung war fehleranfällig.** Der lokale Relay musste separat laufen. Der temporäre HTTPS-Tunnel fügt einen zweiten Prozess hinzu und kann bei Neustart eine neue Adresse bekommen. Die App meldet Verbindungs- und Zugangsfehler derzeit gemeinsam.
- **Flüchtiger Eingang.** Ein Relay-Neustart leert die Warteschlange im Arbeitsspeicher. Ein Abbruch beim Abruf kann den Snap verbrauchen, bevor er sichtbar wird.
- **Ältere Versuche.** Eine neu abgelegte TGA-Textur wurde auf dem Testclient erst nach `/reload` angezeigt. Der 48×27-Zwischenablageimport und die Texturdiagnose sind als frühere Prototypen im Code vorhanden. Der erfolgreiche Versand lief über den Windows- und Relay-Pfad.

Weiter mit der [Roadmap](roadmap.md). Das [ursprüngliche Produktkonzept](product-concept.md) dokumentiert die frühen Entscheidungen und Versuche.
