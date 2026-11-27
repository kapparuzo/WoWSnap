# Dauerbetrieb des WoWSnap-Relays

Diese Anleitung beschreibt die geplante dauerhafte Installation auf einer eigenen Maschine. Der bisherige Quick Tunnel eignet sich für einen kurzfristigen Test. Im Dauerbetrieb bleiben öffentlicher HTTPS-Name und die Zugangsschlüssel bei einem Neustart gleich.

## Host und Zugang vorbereiten

1. Relay und HTTPS-Proxy auf derselben dauerhaft laufenden Maschine betreiben. Benötigt werden Node.js, die Dateien aus `server/` und ein fester öffentlicher HTTPS-Hostname. In den Beispielen steht `snap.example.org` für diese Adresse.
2. Einen separaten Datenordner außerhalb des Repositorys verwenden. Bei einem Umzug den vorhandenen Gruppenordner einschließlich `relay.json` kopieren. Die bestehenden Spieler-IDs und Schlüssel bleiben dadurch verwendbar. Nur für eine neue Gruppe `node server/host.mjs init <Datenordner> https://snap.example.org 2` ausführen.
3. Auf dem Host im Projektordner mit `node server/host.mjs serve <Datenordner>` starten. Mit `node server/host.mjs check http://127.0.0.1:8765/ <Datenordner>/player-1/peer.json` den lokalen Dienst und Zugang prüfen. Unter Windows funktionieren auch absolute Pfade in Anführungszeichen.

## Feste HTTPS-Adresse

Der Relay lauscht standardmäßig auf `127.0.0.1:8765`. Ein bereits vorhandener HTTPS-Reverse-Proxy kann den Hostnamen direkt dorthin weiterleiten. Die Windows-App erwartet die Basisadresse ohne Unterpfad.

Mit einer bei Cloudflare eingebundenen Domain kann ein dauerhaft verwalteter Cloudflare Tunnel denselben Job übernehmen. Im Tunnel eine öffentliche Anwendungsroute mit dem gewünschten Hostnamen und dem Dienst `http://127.0.0.1:8765` anlegen. Bei der Installation den angebotenen Dienst für das Betriebssystem des Hosts verwenden. Der Tunnel transportiert die HTTP-Anfragen. Die WoWSnap-Schlüssel authentifizieren die Clients. Eine interaktive Login-Seite vor dem Relay würde die App-Anfragen unterbrechen. [Cloudflare-Anleitung für verwaltete Tunnel](https://developers.cloudflare.com/cloudflare-one/networks/connectors/cloudflare-tunnel/get-started/create-remote-tunnel/)

## Automatisch starten

**Linux mit systemd.** Die Vorlage [wowsnap-relay.service](../server/wowsnap-relay.service) nach `/etc/systemd/system/` kopieren. Bei Bedarf die absoluten Pfade anpassen. Einen Dienstbenutzer `wowsnap` mit Lesezugriff auf Programmdateien und die private `relay.json` einrichten. Dann `sudo systemctl daemon-reload` und `sudo systemctl enable --now wowsnap-relay` ausführen. `journalctl -u wowsnap-relay` zeigt Start und Fehler. [systemd-Dienstdokumentation](https://freedesktop.org/software/systemd/man/latest/systemd.service.html)

**Windows.** In der Aufgabenplanung eine Aufgabe erstellen, die beim Systemstart unter einem Benutzer mit Zugriff auf Programm und Konfiguration läuft, auch wenn er nicht angemeldet ist. Als Programm den absoluten Pfad zur `node.exe` wählen. Als Argumente beispielsweise `"C:\WoWSnap\server\host.mjs" serve "C:\WoWSnapData"` eingeben. Die automatische Wiederholung bei einem Fehler aktivieren und die zeitliche Laufzeitbegrenzung der Aufgabe deaktivieren. [Microsoft-Dokumentation der Aufgabeneinstellungen](https://learn.microsoft.com/en-us/powershell/module/scheduledtasks/new-scheduledtasksettingsset)

## Umzug und Abnahme

1. Von einem zweiten Netz zuerst `node server/host.mjs check https://snap.example.org` ausführen. Dann mit dem eigenen Pfad zu `peer.json` als letztem Argument den Zugang testen. Der Befehl gibt keine Zugangsschlüssel aus.
2. Bestehende Spieler wechseln in ihrer installierten `peer.json` einmalig nur den Wert `url` und starten die App neu. Vor dem Erstellen neuer Einladungen dieselbe URL in den jeweiligen privaten Konfigurationsdateien des Hosts hinterlegen.
3. In beide Richtungen einen Snap senden und jeweils genau einmal öffnen. Anschließend den Host neu starten, Dienst und Tunnel ohne Benutzeranmeldung prüfen und den Zwei-Spieler-Test über dieselbe Adresse wiederholen.
4. Den alten Zugang erst nach erfolgreichem Test außer Betrieb nehmen. Beim Rückwechsel die bisherige Adresse und denselben Schlüssel verwenden. Der Relay hält ungeöffnete Bilder im Arbeitsspeicher. Beim Umzug oder Prozessneustart gehen diese Bilder verloren.

## Fehler eingrenzen

| Ergebnis | Nächster Prüfschritt |
| --- | --- |
| Lokaler Check scheitert | Dienststatus, Port und Pfad zum Datenordner prüfen. |
| Lokal erreichbar, HTTPS-Check scheitert | Öffentlichen Hostnamen, Tunnelstatus und Proxy-Ziel prüfen. Ein Proxy muss die Antwort von `/healthz` weitergeben. |
| Relay erreichbar, Zugangsschlüssel abgelehnt | Prüfen, ob die private `peer.json` zur Gruppe aus der aktiven `relay.json` gehört. |

## Docker mit vorhandenem Cloudflare-Connector

`server/compose.yaml` nutzt ein vorhandenes Docker-Netz des Connectors und veröffentlicht keinen Host-Port. Lege `compose.yaml`, `host.mjs` und `local-relay.mjs` im selben Dienstverzeichnis ab. Lege die bestehende Gruppenkonfiguration als `config/relay.json` mit Dateimodus 0600 ab. Gib UID, GID und Name des Connector-Netzes in einer lokalen `.env` an.

```dotenv
WOWSNAP_UID=1000
WOWSNAP_GID=1000
WOWSNAP_INGRESS_NETWORK=connector_default
```

Die Werte müssen zum Besitzer der Konfiguration und zum tatsächlichen Docker-Netz passen. Mit `docker compose up -d --wait` startet der Relay. Die Neustartregel startet ihn zusammen mit Docker wieder. Für die gewünschte Subdomain eine eigene veröffentlichte Route zum HTTP-Dienst `http://wowsnap-relay:8765` hinzufügen. Nach der Einrichtung die HTTPS-Adresse und den bestehenden Spielerzugang mit `node server/host.mjs check HTTPS-ADRESSE PFAD-ZU-peer.json` prüfen. Erst danach die URL in den Windows-Apps und Einladungen umstellen.
