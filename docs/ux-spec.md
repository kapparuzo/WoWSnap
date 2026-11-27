# WoWSnap UX-Spezifikation

## Gestaltung

Der Snap ist das einzige großformatige Bild. Das Addon behält den vertrauten WoW-Rahmen. Darin sitzt ein ruhiger, kompakter Eingang mit einer gezielten Akzentfarbe. Desktop und Addon teilen Bezeichnungen, Zustände und Prioritäten. Die Windows-App nutzt Segoe UI. Das Addon nutzt seine vorhandenen WoW-Schriftobjekte für Titel, Text und Bedienelemente. Die folgende Palette beschreibt den Entwurf für den Ingame-Eingang.

| Rolle | Farbe |
| --- | --- |
| Fenstermaterial | `#17141D` |
| Bedienelement und Liste | `#2B2432` |
| Bildfläche | `#0F0D13` |
| Haupttext | `#FFF5F8` |
| Zusatztext | `#D2BECD` |
| Primäraktion, neuer Snap, Fokus | `#FFA9CF` |

Text auf der Primäraktion verwendet die dunkle Fensterfarbe. Einen Fehler beschreiben Text und Handlung. Ein Zähler besitzt einen zugänglichen Namen mit Einheit. Animationen auf Zustandswechsel begrenzen. Während des Ziehens folgt das Bild gemäß AP 2 und bleibt wie die Benutzeroberfläche im Spielfenster verankert.

## Addon

Die folgende Darstellung zeigt Reihenfolge und Hierarchie. Der Bildbereich behält das Seitenverhältnis der Aufnahme mit ruhigen Randflächen. Überlange Namen bekommen bei Bedarf einen vollständigen Tooltip.

```text
Bereit / Posteingang       Vorschau                     Einmalansicht
┌ WoWSnap ────────── × ┐   ┌ WoWSnap ─────────── × ┐   ┌ WoWSnap ────────── × ┐
│ Aufnehmen            │   │                       │   │ Snap von Aelwyn     │
│                      │   │      SPIELBILD        │   │                     │
│ Posteingang · 2 neu  │   │                       │   │     SPIELBILD       │
│ Aelwyn           Neu │   │ An Aelwyn         ▾   │   │                     │
│ Brannik          Neu │   │ Verwerfen    Senden   │   │           Schließen │
└──────────────────────┘   └───────────────────────┘   └─────────────────────┘
```

### Aufnehmen und Senden

1. **Aufnehmen** startet genau eine Erfassung. Nach Abschluss erscheint die Vorschau. Wenn der zuletzt bestätigte Empfänger erreichbar ist, ist er vorausgewählt. **Senden** ist damit die zweite Aktion.
2. Ohne erreichbare Vorauswahl erscheint die Empfängerliste direkt in der Vorschau. Ein Klick wählt einen Namen. Sobald der Empfänger feststeht, klappt die Liste zu. Ein weiterer Klick auf die Zeile erlaubt eine Korrektur. Bei fehlenden Empfängern bleibt der Entwurf sichtbar.
3. **Senden** löst genau einen Auftrag für den sichtbaren Empfänger aus. Während der Übertragung ist die Aktion gesperrt. Nach Erfolg steht am selben Ort kurz **„Gesendet an Aelwyn“**. Bei einem Fehler bleiben Bild und Empfänger erhalten. **Erneut senden** nimmt denselben Entwurf mit demselben Empfänger.
4. **Verwerfen** löscht den Entwurf und kehrt zur Übersicht zurück. Aufnehmen und Öffnen geschehen getrennt, damit ein versehentlicher Klick keine Einmalansicht verbraucht.

Die Vorschau zeigt nach Möglichkeit dieselben Bilddaten, die versendet werden. Bis die technische Übereinstimmung bestätigt ist, verwendet die Oberfläche die Bezeichnung **Vorschau**. Der Vergleich zwischen Vorschau und Versand gehört zur Abnahme von AP 2.

### Eingang und Einmalansicht

- Ein Eintrag zeigt Absender und **Neu**. Alle Zeilen sind klickbar. Neuere Meldungen werden in der Liste vorangeordnet, ohne die fokussierte Zeile zu verschieben. Bei Mehrfachsendungen bleiben die Einträge unterscheidbar. Die Reihenfolge stützt sich auf echte Eingangsmetadaten.
- Klick auf die Zeile öffnet die dazugehörige Snap-ID. Bis der Abruf antwortet, zeigt die Zeile **„Wird geöffnet …“**. Wiederholte Aktivierung derselben Zeile bleibt wirkungslos.
- Die Bildansicht zeigt Absender, Inhalt und **Schließen**. Schließen kehrt zur Liste zurück, wo der verbrauchte Eintrag wegfällt. Fließt die Ansicht beim Fokuswechsel technisch ab, verschwindet auch das Overlay.
- Ein Listeneintrag kann bis zum Abruf inaktiv angezeigt werden. Verfügbarkeit und Zähler kommen aus einer bestätigten Abfrage. Bis AP 3 einen verlässlichen Datenweg hat, bleibt der Einstieg beim bestehenden expliziten **Posteingang öffnen** ohne gemeldete Anzahl. Eine funktionsfähige empfangsseitige Liste braucht Snap-ID, Absender und einen authentifizierten Aktualisierungsstand.

### Texte für Zustände

| Situation | Darstellung und nächster Schritt |
| --- | --- |
| Aufnahme läuft | „Wird aufgenommen …“ |
| Aufnahme gescheitert | „Aufnahme fehlgeschlagen.“ **Erneut aufnehmen** |
| Freunde laden | „Kontakte werden gesucht …“ |
| Kein erreichbarer Empfänger | „Gerade ist kein Kontakt erreichbar.“ Entwurf bleibt verfügbar. |
| Upload läuft | „Wird gesendet …“ |
| Upload bestätigt | „Gesendet an Aelwyn.“ |
| Upload gescheitert | „Senden fehlgeschlagen.“ **Erneut senden** |
| Abfrage läuft | „Posteingang wird geladen …“ |
| Eingang bestätigt leer | „Noch keine neuen Snaps.“ |
| Verbindung unterbrochen | „Verbindung unterbrochen. WoWSnap verbindet sich erneut.“ |
| Zugang abgelehnt | „Zugang abgelehnt. Öffne die Windows-App.“ |
| Snap bereits geöffnet | „Dieser Snap wurde bereits geöffnet.“ Zurück zum Eingang. |
| Abruf unterbrochen, Ergebnis unbekannt | „Der Snap konnte nicht geladen werden.“ Eingang aktualisieren. Einen verbrauchten Snap als nicht verfügbar anzeigen. |

Alle Meldungen befinden sich dort, wo die betroffene Aktion erscheint. Begriffe wie **Gesendet**, **Neu** und **Bereits geöffnet** entsprechen bestätigten Zuständen.

## Windows-App

Die Desktop-App sieht aus wie ein eigenes kleines Pearphone. Ein pastellgrüner Rahmen (`#ADE4D4`) umgibt den schwarzen Bildschirm (`#101312`). Gelb (`#FFE36A`) hebt ausgewählte Ansichten, den Eingangszähler und die Hauptaktion hervor. Die Ober- und Unterkante des Geräts sind Griffbereiche zum Verschieben des Fensters. Der Installer übernimmt dieselben Farben.

```text
┌ WoWSnap ─────────────────── × ┐    ┌ WoWSnap installieren ────── × ┐
│ Eingang       Einstellungen   │    │ Persönliche Einladung       │
│ Verbunden                      │    │ [ Einladung einfügen      ] │
│                                │    │ WoW-Ordner                   │
│ 2 neue Snaps                   │    │ [ erkannter Ordner ] Ändern  │
│ In WoW öffnen                  │    │                             │
│                                │    │                 Installieren │
│ Freund einladen                │    └──────────────────────────────┘
└─────────────────────────────────┘
```

- **Eingang** zeigt den aktuellen Verbindungszustand und die vom Relay bestätigte Anzahl. Die Hilfszeile **„In WoW öffnen“** ist Text, solange sie keine Navigation auslöst. **Freund einladen** bleibt in der Übersicht und kopiert eine persönliche Einladung erst per Klick.
- **Einstellungen** gruppiert die Serveradresse mit **Relay wechseln** und die Updatequelle mit **WoWSnap aktualisieren**. Jede Aktion hat eine eigene Statuszeile. Versions- und Diagnoseinformationen sind bei Bedarf einsehbar. Persönliche Zugangsschlüssel werden in der Statusanzeige und in kopierten Diagnosen ausgeblendet.
- **Installieren** prüft Einladung und WoW-Ordner. Die Zwischenzustände zeigen gerade laufende Prüfung oder Installation. Bei abgelehnter Einladung kann die Person eine andere einfügen. Bei falschem Ordner oder fehlenden Rechten kann sie einen gültigen Ordner wählen oder mit passender Berechtigung erneut starten. Ein fehlgeschlagener Wechsel speichert die getestete Adresse nicht als aktive Adresse.
- Bei Verbindungsabbruch zeigt die App **„Verbindung unterbrochen“**. Einen verweigerten Zugang benennt sie als **„Zugang abgelehnt“** und verweist auf die Einladung. Sobald die Verbindung wieder steht, aktualisiert die App ihren Status und den Eingang.

## Prüfplan für die Gestaltung

| Durchlauf | Erwarteter Nachweis |
| --- | --- |
| Erster Versand | **Aufnehmen → Name → Senden**. Empfängerliste steht nach Abschluss der Aufnahme bereit. |
| Wiederholter Versand | **Aufnehmen → Senden**. Empfänger ist sichtbar und erreichbar. Bei Wechsel des Empfängers wird der angezeigte Name vor dem Klick aktualisiert. |
| Keine Kontakte | Entwurf bleibt verfügbar und die Oberfläche erklärt den nächsten Schritt. |
| Empfangen | Ein Klick im geöffneten Eingang zeigt das erwartete Bild. Ein zweiter Öffnungsversuch liefert kein Bild. |
| Offline, abgelehnt, unterbrochen | Jede testbare Situation führt zu einer unterscheidbaren Meldung. Ein veralteter Zähler wird als solcher kenntlich gemacht oder ausgeblendet. |
| Tastatur und Skalierung | Desktop bei 100 % und 150 % mit sichtbarem Tab-Fokus und Namen für Schaltflächen und Eingabefelder. Enter bestätigt die fokussierte Aktion. Escape schließt Auswahl und Bildansicht. Kein versehentliches Öffnen durch Startfokus. Ingame zwei UI-Skalierungen sowie lange Namen prüfen. |
| Visuelle QA | Screenshots der gleichen bereiten, leeren, fehlerhaften und gefüllten Zustände vergleichen. Texte, Fokus, Ausschnitt der Bildfläche und Ausrichtung vor Freigabe prüfen. |
| Gemeinsamer Spieltest | Je zwei Durchläufe pro Richtung. Klickzahl, Zögern, sichtbaren Positionsnachlauf und Zeitpunkt der Uploadbestätigung notieren. Dieser Test bleibt bis zur Wiederaufnahme der Spielfreigabe offen. |

Die Spezifikation ist die Grundlage für einen nativen Prototyp. Eine echte Ingame-Liste, bestätigter Versandstatus und Nachrichten zu Abruffehlern gehören zur technischen Prüfung in AP 3.
