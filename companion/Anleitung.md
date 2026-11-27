# WoWSnap für Windows und WoW Forever

Beide PCs benötigen das Addon und WoWSnap.exe. Die App läuft im Infobereich. Die Aufnahmevorschau kommt von WoW. Die anklickbare Eingangsliste erscheint im Addon-Rahmen. Bei geöffnetem Bild gehen Mausklicks wieder durch die Bildfläche. Ein Snap bleibt im Arbeitsspeicher. Die Klicks auf Öffnen und Schließen steuern die Ansicht. Das Relay verbraucht den Eingang beim Abruf. Bei Verbindungsabbruch während des Abrufs kann der Snap verloren gehen.

## Als eingeladener Spieler installieren

1. **WoWSnap.exe** von der [Release-Seite](https://github.com/kapparuzo/WoWSnap/releases/latest) herunterladen und starten.
2. Die persönliche Einladung aus der Nachricht deines Freundes einfügen. WoWSnap erkennt den Standardordner von Forever. Bei einem anderen Installationsort auf **Auswählen** klicken.
3. **Installieren** anklicken. Die App prüft Einladung und Zugang. Danach richtet sie das Addon, die Updatequelle und die Desktop-Verknüpfung ein und startet WoWSnap. Bei bereits laufendem WoW einmal im Spiel `/reload` eingeben.

Der Host wählt in seiner installierten App **Freund einladen** und den für den Freund provisionierten Spielerzugang. Die Einladung enthält dessen persönlichen Zugangsschlüssel und gehört in eine private Nachricht. Voraussetzung für Spieler in verschiedenen Haushalten ist ein erreichbarer HTTPS-Relay. Der Abschnitt zum Hosting weiter unten beschreibt die einmalige Einrichtung.

## Snaps senden und öffnen

1. WoWSnap über die Desktop-Verknüpfung starten. WoW Forever im randlosen Fenstermodus auf dem Hauptmonitor mit mindestens 1280 × 720 physischen Clientpixeln verwenden. Das Addon nach der Installation einmal neu laden.
2. Auf **Snap aufnehmen** klicken und WoW im Vordergrund lassen. Die Vorschau sollte nach etwa zwei Sekunden erscheinen. WoW zeigt seine native Fotovorschau. Die Windows-App nimmt separat kurz davor das Bild für den Versand auf. Bei schwarzer oder fehlender Vorschau bitte den Snap verwerfen.
3. WoWSnap sucht erreichbare Freunde automatisch. In der Vorschau den Empfänger aus der Liste wählen und **Senden** klicken. Der letzte Empfänger ist vorausgewählt, sobald er erreichbar ist. Der Status im WoWSnap-Fenster zeigt den Upload an. Sobald der Relay den Empfang bestätigt, erscheint die Versandmeldung. Die Rückmeldung bleibt bis zu 14 Sekunden sichtbar. Bei einem Verbindungsfehler bleibt der Versand unbestätigt. Danach kehrt WoWSnap zur Übersicht zurück.
4. Beim Empfänger **Posteingang** drücken und den gewünschten Snap mit der Maus auswählen. Erst dieser Klick ruft den Snap ab. Absender erscheinen mit ihrer Relay-Spielernummer, etwa **Spieler 2**. **Schließen** beendet die Ansicht. Den Posteingang erneut öffnen, um weitere Snaps auszuwählen.

Für die anklickbare Liste müssen Addon und Windows-App gemeinsam aktualisiert sein. Mit einem neuen Addon und einer älteren Windows-App bleibt der Einzelabruf über `/wowsnap naechster` verfügbar.

## Hosting für zwei Haushalte

Der Host benötigt Node.js und die Dateien aus server. Beide Apps müssen denselben HTTPS-Endpunkt erreichen. Im Paket ist keine öffentliche Infrastruktur vorkonfiguriert.

- Mit bestehendem HTTPS-Reverse-Proxy den gesamten Pfad der gewählten Adresse an 127.0.0.1:8765 auf dem Relay-Rechner weiterleiten.
- Für direkten TLS-Betrieb auf dem Host WOWSNAP_CERT und WOWSNAP_KEY auf die PEM-Dateien für Zertifikatskette und Schlüssel setzen. Der Relay lauscht dann standardmäßig auf Port 8443. WOWSNAP_PORT überschreibt den Port. Adresse, Zertifikat und Netzwerkerreichbarkeit müssen zusammenpassen.
- Entweder bei der vorbereiteten Testgruppe in den beiden persönlichen peer.json den Wert url auf die erreichbare HTTPS-Adresse setzen, oder auf dem Host eine neue Gruppe erzeugen:
   ```powershell
   node server/host.mjs init C:\WoWSnapGruppe https://snap.example.org 2
   node server/host.mjs serve C:\WoWSnapGruppe
   ```
- Jeder Spieler erhält das allgemeine Windows-ZIP und nur seine persönliche peer.json aus player-1 bzw. player-2. relay.json bleibt beim Host. Eine Gruppe teilt sich einen Relay. Vergebene Nummern gelten nur innerhalb dieser Gruppe.
- Das Windows-ZIP bietet weiterhin die manuelle Installation. ZIP entpacken, persönliche peer.json neben Install.ps1 legen und aus diesem Ordner ausführen:
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1
   ```
  Install.ps1 akzeptiert bei abweichendem Installationsort -AddonRoot. Vor einem Update die App im Infobereich beenden. Für eine neue Relay-Adresse in **Einstellungen** die vollständige Adresse eintragen und **Relay wechseln** klicken. Die App prüft den bestehenden Zugang und startet nach erfolgreicher Umstellung neu. Bei einem Fehler bleibt die gespeicherte Adresse erhalten.

## App-Fenster und Updates

Beim Start erscheinen Verbindungsstatus und Snap-Eingang. Der Updater und die Relay-Adresse stehen unter **Einstellungen**. **Im Hintergrund** blendet es aus. Ein Doppelklick auf das WoWSnap-Symbol im Infobereich öffnet es wieder. **Beenden** schließt die Windows-App.

**WoWSnap aktualisieren** verwendet das neueste stabile GitHub-Release aus dem angezeigten öffentlichen Repository. Beim ersten Start aus einem Release ist die Quelle vorausgefüllt. Der Button prüft App und Addon einzeln. Ein App-Update startet die neue Version automatisch. Für aktualisierte Addon-Dateien einmal /reload im Spiel eingeben. Die persönlichen Zugangsdaten bleiben erhalten. Bei Version 0.1.1 ist das Windows-Paket einmal manuell zu installieren. Für neue Versionen erstellt der Projektbetreiber einen Git-Tag im Format vX.Y.Z und pusht ihn. Der Workflow veröffentlicht das Addon und das Windows-Paket als Release-Downloads. Neue Spieler installieren das Windows-Paket einmal mit ihrer persönlichen peer.json.
