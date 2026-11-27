# WoWSnap — Produktkonzept (MVP)

> Historisches Konzept mit frühen technischen Versuchen. Der [bestätigte MVP-Stand](mvp-status.md) und die [Roadmap](roadmap.md) beschreiben den heutigen Stand und die nächsten Arbeiten.

## Produkt in einem Satz

WoWSnap soll einen echten Screenshot der aktuellen Spielansicht in WoW Forever mit einem WoW-Freund teilen, der ihn einmal ansehen kann.

## Bestätigte Produktentscheidungen

- Zielclient: **World of Warcraft: Forever**.
- **Windows-Hintergrund-App auf beiden PCs.** Das Addon enthält die Bedienelemente. Ein durchklickbares Overlay zeichnet Vorschau und Empfangsbild im WoWSnap-Rahmen.
- **Keine Registrierung und kein soziales Netzwerk.** Die Freundesliste im Spiel ist die Kontaktquelle.
- Monorepo ist erwünscht.
- Der Windows-Prototyp verwendet einen selbst gehosteten Relay und eine flüchtige Fensteraufnahme mit mindestens 1280 × 720 Pixeln.
- Ein Snap zeigt die tatsächliche Spielansicht zum Aufnahmezeitpunkt. Für das MVP reicht der vollständige WoW-Screenshot. Ein Zuschnitt ist optional. Modellmontagen, Motive und Emojis sind als Ersatz ausgeschlossen.
- Inhalte sind einmal ansehbar und danach gelöscht/unzugänglich. Eine zusätzliche 24-Stunden-Regel ist nicht gewünscht.
- Der Relay verwaltet persönliche Zugangsschlüssel und hält die Bilder bis zum Abruf im Arbeitsspeicher.

## Gewünschter Ablauf

1. Der Spieler klickt auf **Snap aufnehmen**. WoWSnap blendet für die Aufnahme nur sein eigenes Fenster aus. Die normale WoW-Oberfläche inklusive Chat bleibt sichtbar.
2. WoWSnap zeigt eine einfache Vorschau des vollständigen Screenshots. Der Spieler kann die Aufnahme verwerfen. Eine Prüfung oder automatische Ausblendung des Chats ist für das MVP nicht vorgesehen.
3. Vor dem Senden ist sichtbar, welche WoW-Freunde das Addon nutzen und gerade erreichbar sind. Der Spieler wählt einen davon aus und klickt auf **Senden**.
4. Der Freund sieht einen Hinweis mit Absendernamen und klickt bewusst auf **Einmal ansehen**.
5. Nach dem Schließen lässt sich der Snap in WoWSnap kein zweites Mal öffnen.

Eine separate Zustellbestätigung und die Statusanzeige **Zugestellt** gehören nicht zum MVP.

## Machbarkeit: wichtige Einschränkung

Der Ablauf oben ist als Produktziel verständlich, aber der Kern „Screenshot als Bild an einen Freund übertragen“ ist mit einem normalen WoW-AddOn allein nicht umsetzbar:

- Die WoW-Screenshot-Funktion speichert eine Datei im Screenshot-Ordner. Dem AddOn steht kein Dateizugriff zur Verfügung, um diese Datei zu lesen und in ein Nachrichtenformat umzuwandeln.
- AddOn-Nachrichten übermitteln kurze Text-Payloads an andere AddOns im Spiel. Sie geben keinen Zugriff auf die Screenshot-Pixel und sind kein allgemeiner Internet-/HTTP-Transport.
- Ein selbst gehosteter Webserver kann die Einschränkung nicht beheben, solange kein externer Prozess oder manueller Upload die Bilddatei an den Server übergibt.

### Stand im Forever-Client

- **Aufnahme und lokale Vorschau bestätigt.** Beim Spieltest vom 26. November 2026 erschien nach **Snap aufnehmen** ein echtes Standbild im WoWSnap-Fenster. WoWSnap selbst ist im Bild nicht zu sehen. Das Seitenverhältnis wirkt plausibel. Da im Nachweis kein Chat sichtbar ist, bleibt die Aufnahme mit eingeblendeter normaler WoW-Oberfläche separat zu prüfen.
- **Oberfläche umgesetzt.** Klassischer dunkler WoW-Rahmen, verschiebbare Titelleiste, `/wowsnap`, belegbare Taste, Minimap-Knopf und **Verwerfen**. Der Spieltest zeigt den klassischen Rahmen mit großer Vorschau.
- **Freundessuche zwischen zwei Spielern bestätigt.** Im Spieltest erschien der Freund nach dem Wechsel von **Offline anzeigen** zu **Online**. Damit ist ein erfolgreicher Suchlauf belegt. Die getestete Kontaktart ist offen. Die Empfängerauswahl für Bilder hängt vom Bildtransport ab.
- **Anzeige einer neu abgelegten 720p-Aufnahme bestätigt.** Im Kontrollversuch blieb die neue grüne Testtextur während der Sitzung unsichtbar. Nach einem einzigen `/reload` erschien dieselbe Datei im WoWSnap-Fenster. Getestet wurde die lokale Übergabe vom Dateisystem ins Addon. Der automatische Versand zwischen zwei Haushalten und die Einmalansicht eines solchen Bildes stehen aus.
- **Referenztest auf dem zweiten Rechner.** Beim Absender meldete die frische Vorschau `REPORT_SCREENSHOT_READY`, den Namen `DrawInternalScreenshotCapture_0` und keine Datei-ID. Beim Freund erschien nach `/wowsnap referenz` der Vergleichsstatus, während die Bildfläche leer blieb und ein erreichbarer Kontakt angezeigt wurde. Der Name allein machte die Aufnahme auf diesem Client nicht sichtbar. Dieser Versuch hat keine Bilddaten übertragen.

### Erster Versuch mit zwei Spielern

1. Zwei befreundete Spieler nutzen denselben Addon-Stand in WoW Forever. Zuerst Charakterfreunde prüfen, danach Battle.net-Freunde separat.
2. Spieler A klickt auf **Freunde prüfen** und sieht Spieler B als erreichbar, sobald dessen WoWSnap antwortet. Beide Rollen tauschen und die Prüfung wiederholen.
3. Spieler B deaktiviert WoWSnap, lädt die Oberfläche neu und bleibt online. Beim nächsten Prüfen soll B nicht als erreichbar erscheinen.

Damit lässt sich die vorhandene Freundessuche beurteilen. Der eigene Nachweis für Bildversand bleibt das gleiche Foto auf dem zweiten Client, gefolgt von einer einzigen Ansicht.

### Technischer Weg und Entscheidungskriterium

| Schritt | Vorgeschlagene Umsetzung | Nachweis und offene Frage |
| --- | --- | --- |
| Aufnehmen | WoWSnap ausblenden, einen Bildaufbau abwarten, dann die Aufnahme auslösen. Fenster bei Erfolg, Fehler oder ausbleibendem Ereignis wiederherstellen. | `Screenshot()` speichert den normalen Screenshot. Für die Vorschau den separaten Fotomodus untersuchen. Beide Aufrufe hintereinander könnten unterschiedliche Momente erfassen. |
| Lokal ansehen | WoWSnap versucht `C_PhotoSharing`. Bei deaktivierter Fotofunktion kann es lokal `C_ReportSystem.TakeReportScreenshot()` nutzen und nach `REPORT_SCREENSHOT_READY` die Vorschaumausgabe anfordern. | Ein frisches Vorschaubild ist auf einem Forever-Client bestätigt. Die Statuszeile nennt die verwendete Schnittstelle nicht. |
| Kontakte auswählen | Auf **Freunde prüfen** Online-Kontakte abfragen und eine gezielte Textanfrage über einen registrierten Addon-Präfix senden. Die Anzeige enthält nur Freunde, die geantwortet haben. | Charakterfreunde über `C_ChatInfo.SendAddonMessage` und Battle.net-Freunde über `C_BattleNet.SendGameData` separat zwischen zwei Forever-Clients prüfen. |
| Bild übertragen und beim Freund anzeigen | Hier fehlt die Verbindung zwischen der lokalen Fototextur und dem Empfänger. | `UploadPhotoToService` akzeptiert Titel und Beschreibung. Die Signatur bietet weder Empfänger noch Serveradresse. Das Ready-Ereignis enthält keine Bilddaten. Der untersuchte API-Index liefert keinen belegten Pixel-Export und keinen Import eines fremden Fotos per URL. Das Übertragen eines Dateinamens oder einer lokalen Texturreferenz verschafft dem zweiten Client keinen Zugriff auf das Bild. |
| Einmal ansehen | Sobald ein zulässiger Bildtransport existiert, den Eingangseintrag beim bewussten Öffnen verbrauchen und die Ansicht bis zum Schließen halten. Wiederholt eintreffende Nachrichten mit gleicher Snap-ID verwerfen. | Das ist eine Bedienregel im Addon. Die Originalaufnahme beim Absender bleibt davon unberührt. |

**Abnahmekriterium für den MVP.** Zwei befreundete Spieler in verschiedenen Haushalten verwenden WoWSnap und jeweils eine Windows-Hintergrundanwendung. Spieler A nimmt eine Spielszene mit mindestens 1280 × 720 Pixeln auf und sendet sie direkt aus der Addon-Oberfläche. Die Hintergrundanwendungen übernehmen die Übertragung und stellen die Textur beim Empfänger bereit. Spieler B öffnet den Snap einmal im Addon während der laufenden Sitzung. Der Empfang jedes neuen Snaps muss ohne UI-Neuladen funktionieren. Nach dem Schließen lässt er sich auch nach einem weiteren UI-Neuladen nicht erneut öffnen.

Quellen für die API-Analyse sind die [generierte Forever-Fotodokumentation](https://raw.githubusercontent.com/Gethe/wow-ui-source/forever/Interface/AddOns/Blizzard_APIDocumentationGenerated/PhotoSharingUIDocumentation.lua) und der [Funktionsindex aus dem Forever-Client](https://github.com/reckhou/WoWBlzCode/blob/main/index/Forever/functions.txt). Die lokale Vorschau und ein erfolgreicher Suchlauf mit einem zweiten Client wurden im Spiel bestätigt. Der Bildversand steht aus.

## Browser-Variante als offene Abweichung vom Ziel

Das AddOn löst die Aufnahme aus. Der Absender öffnet anschließend die Webseite, wählt die WoW-Screenshotdatei manuell aus und lädt sie hoch. Der Server erstellt einen Einmal-Link. Der Absender sendet den Link selbst per WoW-Whisper an einen Freund; der Empfänger öffnet ihn im Browser. Dafür sind keine Konten nötig.

Der Absender kann den vollständigen Screenshot teilen. Ein Zuschnitt im Browser wäre optional. Sie bewahrt echte Spielbilder und vermeidet eine installierte Begleit-App, benötigt aber Browser-Schritte außerhalb des Spiels. AddOn und Server können weder die Datei noch den Einmal-Link automatisch austauschen. Der Snap wird also nicht in einem WoWSnap-Inboxfenster im Spiel angezeigt.

## Oberfläche fürs MVP

WoWSnap orientiert sich am klassischen WoW-Stil. Die Fenster haben einen dunklen, leicht texturierten Hintergrund, einen schmalen bronzefarbenen Rahmen, eine goldene Überschrift und rote Schaltflächen. Der Screenshot nimmt den größten Teil der Vorschau ein.

- **Aufnahme.** `/wowsnap` und eine frei belegbare Taste öffnen das kleine WoWSnap-Fenster. Vor der Aufnahme steht dort **Snap aufnehmen**. Während der Aufnahme blendet sich das Fenster aus.
- **Vorschau.** Im selben Fenster erscheint der vollständige Screenshot. Darunter stehen ein Dropdown mit erreichbaren WoW-Freunden und die Schaltflächen **Verwerfen** und **Senden**. Zum Auswählen reicht der Name.
- **Empfang.** Am Bildschirmrand erscheint ein kleiner Hinweis wie **„Snap von Mira“** mit der Schaltfläche **Einmal ansehen**. Ein Klick öffnet den Screenshot in einem größeren Fenster im selben Stil.
- **Einmalansicht.** Die Ansicht bleibt bis zum Schließen offen. Danach verschwindet der Snap aus dem Eingang.
- Kein öffentliches Profil, Feed, Follower-System, Kontosuche oder Charakterdatenbank.
- Blockieren und lokale Stummschaltung sind verfügbar.

## Freundschaft und Nachrichtentransport

Die WoW-Freundesliste kann für die In-Game-Anzeige bekannter Kontakte verwendet werden. Für AddOn-Status und Nachrichten kommt nur die von WoW bereitgestellte AddOn-Kommunikation zwischen verbundenen Spielclients in Betracht. Das bedeutet: Ein Empfänger muss online sein und das AddOn geladen haben. Abwesenheit/Offline-Zustellung ohne Server ist nicht verfügbar. Bei der Browser-Variante bleibt der WoW-Freundeskontakt außerhalb des Webdienstes; dieser kann ohne Registrierung nicht wissen, wer der Empfänger ist.

Die Erreichbarkeit muss mit zwei Forever-Clients überprüft werden. Dabei soll ein WoW-Freund mit aktivem und erreichbarem Addon vor dem Senden sichtbar sein. Charakterfreunde und Battle.net-Freunde sind getrennt zu prüfen.

## Monorepo-Vorschlag

```text
wowsnap/
├─ addon/
│  └─ WoWSnap/
│     ├─ WoWSnap.toc
│     ├─ Core.lua
│     ├─ Friends.lua
│     ├─ Messages.lua
│     ├─ Capture.lua
│     ├─ UI.lua
│     └─ Locale/
├─ server/                  # nur bei Freigabe der Browser-Variante
│  ├─ api/
│  ├─ storage/
│  └─ web-upload/           # manuelle Browser-Auswahl/Ansicht, keine Desktop-App
├─ docs/
│  ├─ product-concept.md
│  └─ decisions/
└─ README.md
```

Die AddOn-Dateien sollten am Anfang klein und getrennt nach Aufgaben bleiben. Für Forever wird der TOC-Interface-Wert vor dem ersten AddOn-Build im laufenden Client geprüft; nicht aus Retail oder Classic Era übernehmen.

## Sicherheit und Datenschutz

- Keine Registrierung und keine Battle.net-Zugangsdaten.
- AddOn teilt nur mit expliziter Aktion und nur mit einem ausgewählten WoW-Freund.
- Einmaligkeit ist eine Zugriffsbeschränkung: Das AddOn kann nicht verhindern, dass jemand den Bildschirm anderweitig aufnimmt.
- Ohne Server ist die Nachricht nur zwischen gleichzeitig online befindlichen AddOn-Nutzern zustellbar.
- Mit Server: kurzlebige zufällige Tokens, private Objektspeicherung, atomarer Einmal-Abruf und sofortige Löschung nach Abruf; keine langlebigen öffentlichen Bild-URLs. Der Absender muss Link und Empfänger selbst zusammenbringen.
- Einmalige Serveransicht kann keine Kopie verhindern, die Empfänger vor dem Löschen gespeichert haben.

## Skills und Entwicklerreferenzen

Installiert wurden zwei Codex-Skills:

- `wow-addon-dev` von TheMizeGuy: allgemeine WoW-AddOn-Arbeitsabläufe, TOC/Lua-Referenzen, Beispiele und PowerShell-Helfer.
- `wow-forever-addon-dev`: Forever-spezifischer Skill mit Mainline-/Forever-Regeln und Hinweisen zur tatsächlichen Forever-TOC-Version.

Die Skill-Dateien wurden lokal geprüft. Der Skill-Installer konnte nicht ausgeführt werden, weil in der Umgebung kein Python-Interpreter verfügbar ist; die öffentlichen Skill-Repositories wurden stattdessen direkt in `~/.codex/skills` kopiert. Codex erkennt die installierten Skills voraussichtlich ab dem nächsten Turn.

## Recherchequellen

- [Blizzard UI source mirror: Gethe/wow-ui-source](https://github.com/Gethe/wow-ui-source) – Blizzard-UI-Code nach Spiel-Flavor; für Forever muss der passende Flavor/Branch verwendet werden.
- [WoWBlzCode: Forever UI/API-Export](https://github.com/reckhou/WoWBlzCode) – laufend aktualisierter Export des Forever-Clients mit API-Index und Blizzard-UI-Implementierungen.
- [Warcraft Wiki: Screenshot API](https://warcraft.wiki.gg/wiki/API%3AScreenshot) – Screenshot speichert eine Bilddatei im WoW-Screenshot-Ordner.
- [Warcraft Wiki: SendAddonMessage](https://warcraft.wiki.gg/wiki/SendAddonMessage) – Grenzen und Kanäle der AddOn-Kommunikation.
- [Blizzard: UI Add-On Development Policy](https://us.forums.blizzard.com/en/wow/t/ui-add-on-development-policy/24534) – AddOn-Policy, insbesondere Rücksicht auf Spiel-Performance und andere Spieler.
- [WoW Forever AddOn-Skill-Repository](https://github.com/Rhaedyr/wow-addon-agent-skills) – Universal-/Mainline- und Forever-spezifische Codex-Skill-Hinweise.
