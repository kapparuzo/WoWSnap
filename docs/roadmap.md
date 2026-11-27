# WoWSnap nach dem MVP

Ein echter Spielmoment in mindestens 720p, ein WoW-Freund und eine Einmalansicht. Die Windows-App übernimmt die Bilddaten, WoWSnap bleibt im Spiel bedienbar. Aufnahmen sollen im Arbeitsspeicher bleiben. Im normalen Spielablauf gibt es keinen UI-Neuladevorgang pro Snap.

## Ausgangslage

- Der Versand über zwei Haushalte und das Öffnen im WoW-Rahmen sind im [MVP-Bericht](mvp-status.md) bestätigt. Der damalige Test nutzte einen temporären Tunnel.
- Der Relay läuft jetzt als Docker-Dienst auf Rocky Linux. Sein öffentlicher HTTPS-Endpunkt wurde mit beiden bestehenden Spielerzugängen geprüft. Der Zwei-Spieler-Test auf dieser Adresse ist verschoben. Der Neustart des gesamten Hosts steht als Abnahme aus.
- Im lokalen Entwicklungsstand sucht das Addon Freunde automatisch, zeigt eine Empfängerliste und merkt sich den letzten Empfänger. Die Windows-App hat Übersicht, Einstellungen und einen geprüften Adresswechsel. Die Änderungen sind noch unveröffentlicht.
- Der Overlay-Timer ist auf 15 ms eingestellt. Im isolierten Timertest lag das 95. Perzentil bei 16,1 ms. Das ist eine Messung des Timers. Die Ende-zu-Ende-Verzögerung beim Ziehen des Ingame-Fensters ist noch offen.

## AP 1 · UX-Flows und visuelles System

**Ergebnis.** Ein klickbarer oder als Zustandsfolge dargestellter Entwurf für Addon und Desktop, mit gemeinsamem Vokabular und eigenständiger visueller Gestaltung. Die gestalterische Richtung ist bildzentriert, mit dunklen Flächen, einer klaren Akzentfarbe und einer dominanten Aktion pro Ansicht. Das Spielbild bekommt den meisten Raum.

- Ingame drei Kernzustände entwerfen: **Aufnehmen**, **Vorschau und Senden**, **Posteingang und Ansicht**. Empfänger im Vorschauzustand platzieren. Beim ersten Versand eine direkte Auswahl zeigen und beim nächsten Versand den zuletzt erreichbaren Empfänger vorauswählen.
- Für Aufnahme, Versand und Eingang jeweils Lade-, Leer-, Fehler- und Erfolgszustände skizzieren. Übernommener Sendeauftrag heißt **„Wird gesendet“**. Erst ein bestätigter Upload heißt **„Gesendet“**. Bezeichnungen wie **„Gesehen“** erst bei belastbarem Signal verwenden.
- Desktop mit **Eingang** und **Einstellungen** entwerfen. Einladung als klaren Einstieg anbieten. Serveradresse, Updatequelle und Diagnose in den Einstellungen platzieren. Für Installation und Relay-Wechsel den fehlerfreien Weg und die Wiederherstellung aus Fehlerzuständen skizzieren.
- Sichtbaren Tastaturfokus, klare Textlabels und Statusanzeigen zusätzlich zur Farbe vorsehen. Screenreader-Namen und Tab-Reihenfolge für Desktop festlegen. Größere Windows-Skalierung und mehrere WoW-UI-Skalierungen bereits im Entwurf berücksichtigen.

**Abnahme.** Aufnahme und Versand zum letzten Kontakt benötigen zwei bewusste Aktionen. Beim erstmaligen Versand kommt eine Empfängerauswahl hinzu. Ein neuer Snap lässt sich aus einem geöffneten Eingang durch einen Klick auf seinen Eintrag öffnen. Alle Entwürfe zeigen, wie der Nutzer bei einem Fehler weiterkommt.

## AP 2 · Aufnahme und Overlay messen und stabilisieren

**Ergebnis.** Reproduzierbare Messung auf dem Test-PC und ein stabiler Bildbetrachter.

- Einen Positionswechsel im Addon und den sichtbaren Positionswechsel des Overlays mit derselben Zeitbasis erfassen. 20 Ziehbewegungen über mindestens zwei WoW-UI-Skalierungen vergleichen. Währenddessen Bewegung, FPS-Einbruch und CPU-Aufwand der Abtastung beobachten.
- Minimieren, Alt-Tab, Fenster schließen, Monitorwechsel und Windows-DPI-Wechsel prüfen. Ein Bild muss beim Verlassen der Ansicht sofort ausgeblendet werden. Monitor- und Koordinatenfehler dürfen es beim nächsten Öffnen nicht an der alten Stelle anzeigen.
- Vorschau und versendete Bilddaten bei schneller Kamerabewegung vergleichen. Prüfen, ob dieselbe Windows-Aufnahme auch als Vorschau gezeigt werden kann. Sonst sichtbare Abweichung und verlässliche Aufnahmequalität getrennt abnehmen.
- Falls die Lage beim Ziehen sichtbar nachläuft, als Vergleich die Anzeige während des Ziehens ausblenden und beim Loslassen wieder einsetzen. Beide Varianten anhand derselben Messung und der Verständlichkeit bewerten.

**Abnahme.** Als Ziel gelten maximal 50 ms beim 95. Perzentil der gemessenen Positionsänderungen. Eine Referenzaufnahme zeigt weder Nachzieheffekt noch zurückbleibende Pixel beim Schließen. Der Test dokumentiert Auflösung, Spielmodus und Skalierung.

## AP 3 · Versandstatus und Ingame-Eingang

**Ergebnis.** Zuverlässige Anzeige neuer Snaps und Öffnen eines konkreten Eintrags.

**Stand.** Die Windows-App zeichnet im Addon-Rahmen eine anklickbare Liste. Lokale Tests bestätigen die Auswahl nach Snap-ID und den Einmalabruf. Beim Senden zeichnet die Windows-App den Uploadstatus in die vorgegebene Statusfläche und zeigt Erfolg nach Relay-Bestätigung. Die sichtbare Rückmeldung, Mausbedienung und der Fokuswechsel bleiben Teil der Live-Abnahme in Forever. Die Liste ist per Maus bedienbar. Absender erscheinen zunächst unter ihrer Relay-Spielernummer.

- Den integrierten Posteingang in Forever abnehmen. Die Windows-App zeichnet Liste und Uploadstatus im Addon-Rahmen. Das Addon steuert beide Ansichten über seine bestehenden Markierungen.
- Mehrere Einträge mit demselben Absender im Spiel unterscheiden und gezielt öffnen. Die Zuordnung von Relay-Spielern zu WoW-Charakternamen gesondert erproben. Zugangsschlüssel verbleiben bei der App und beim Relay.
- Den Versand an ein konkretes Aufnahme- und Empfänger-Paar binden. Bestätigung erst nach erfolgreichem Upload anzeigen. Bei einem Verbindungsabbruch einen unbestätigten Versandstatus anzeigen. Wiederholen nach einem unklaren Ergebnis setzt eine Entscheidung zur Vermeidung doppelter Uploads voraus. Doppelklicks und verspätete Antworten dürfen keinen zusätzlichen Snap erzeugen.
- Beim Öffnen eine konkrete ID abrufen. Zugriff fremder Spieler, zwei parallele Öffnungsversuche und Verbindungsabbruch während des Abrufs testen. Die aktuelle Semantik verbraucht beim Abruf. Vor einer Änderung bewusst festlegen, ob und wie ein fehlgeschlagener Download wiederholt werden darf.

**Abnahme.** Neu, leer, lädt, offline, geöffnet und nicht mehr verfügbar lassen sich nachvollziehen. Eine konkrete ID zeigt das erwartete Bild. Nach der Einmalansicht bleibt es geschlossen. Falls der Rückkanal-Prototyp scheitert, Entscheidung und Auswirkungen auf die sichtbare Ingame-Bedienung festhalten, bevor die Liste fertig gestaltet wird.

## AP 4 · Windows-App und Wechsel auf den Dauerbetrieb

**Ergebnis.** Eine App für Erstinstallation, Status, Einladungen, Updates und Serverwechsel.

- Den Entwurf aus AP 1 in WinForms umsetzen. Installationsfenster, Hauptfenster und Einstellungen visuell aufeinander abstimmen. Den Verbindungsstatus in einer Ansicht bündeln und technische Details bei Bedarf ausklappbar machen.
- Eine abgelaufene oder falsche Einladung, einen anderen WoW-Ordner, fehlende Ordnerrechte und eine nicht erreichbare HTTPS-Adresse prüfen. Die App soll einen konkreten nächsten Schritt anbieten und vorhandene Zugangsdaten bei Fehlschlag bewahren.
- Den neuen Relay und vorhandene Einladungen nach einem geplanten Neustart der Host-Maschine prüfen. Für den Betrieb automatische Startreihenfolge, Verbindungsdiagnose, Logs und Rückweg aus der [Relay-Anleitung](relay-hosting.md) durchgehen.
- Über Aufbewahrung ungeöffneter Bilder ausdrücklich entscheiden. Der aktuelle Relay hält sie im RAM. Vor einer möglichen Persistenz den gewünschten Umgang mit Neustarts und den Wunsch nach flüchtigen Bildern gemeinsam abwägen.

**Abnahme.** Ein eingeladener Spieler installiert anhand der App-Texte. Ein bestehender Spieler wechselt den Relay aus den Einstellungen. Bei einem Ausfall sind Erreichbarkeit und abgelehnter Zugang unterscheidbar. Der Host ist nach einem Neustart über dieselbe HTTPS-Adresse erreichbar.

## AP 5 · UX-Review, Aufräumen und Beta

- Zwei Spieler führen später jeweils Installation oder Update, Erstversand, Wiederholungsversand und Öffnen durch. Auf Klickzahl, Zögern, Fehlklicks und missverständliche Statusmeldungen achten. Dabei mindestens einmal den Verbindungsabbruch und einen zweiten Öffnungsversuch prüfen.
- Desktop bei 100 % und 150 % Windows-Skalierung und komplett per Tastatur testen. Ingame mit zwei UI-Skalierungen prüfen. Mockups und aktuelle Screenshots mit identischen Zuständen vergleichen. Probleme nach Auswirkung auf den Kernablauf priorisieren.
- Frühere Textur- und Clipboard-Prototypen aus dem Standardpaket nehmen, nachdem ihr Ersatz im Spieltest bestätigt wurde. Installer, eingebettete Dateien und Update-Paket gemeinsam abgleichen.
- Release-Kandidat über GitHub bereitstellen, Installation aus dem veröffentlichten Paket prüfen und die Anleitung am tatsächlichen Ablauf abgleichen.

**Abnahme.** Versand und Empfang in beide Richtungen, mindestens 720p, je eine Einmalansicht und kein Reload pro Snap. Aufnahme, Versand und Öffnen sind ohne Anleitung zu finden.

## Reihenfolge

AP 1 und AP 2 können parallel starten. Bei AP 3 beginnt der Rückkanal mit einem separaten Machbarkeitstest. AP 4 kann mit Einstellungen und Installation parallel weiterlaufen. Der gemeinsame Spieltest und die Entfernung der Prototypen bleiben für AP 5 eingeplant. Für den nächsten UX-Durchlauf zuerst die drei Ingame-Ansichten samt Desktop-Übersicht und ihren wichtigsten Fehlerzuständen entwerfen.

## Skills für die Umsetzung

- Visuelle Richtung, Typografie und funktionale UI-Texte für AP 1 und AP 4. [Anthropic Frontend Design](https://github.com/anthropics/skills/tree/e4bb5d960d87126ff3b3a8af1a104b7db67560ba/skills/frontend-design)
- Native WinForms-Umsetzung und Diagnose in AP 2 und AP 4. [.NET WinForms Expert](https://github.com/dotnet/skills/tree/a273ceb823340c260b796ef49113b399430472a9/plugins/dotnet-winforms/skills/winforms-expert)
- Bedien- und Screenshot-Prüfung der laufenden Windows-App in AP 4 und AP 5. Das separate WinApp-CLI wird beim ersten Testlauf benötigt. [Microsoft WinApp UI Automation](https://github.com/microsoft/winappcli/tree/c9e6a9bdf010add8edaddb790689e3cbaae33cd5/plugins/winapp/skills/winapp-ui-automation)
- Für das Addon bleiben die vorhandenen WoW-Forever- und Addon-Entwicklungs-Skills relevant. Die visuellen Vorgaben werden in native WoW- und WinForms-Oberflächen übertragen.

## Umsetzung und Abnahme

- [UX-Spezifikation](ux-spec.md) für AP 1.
- [Entscheidung zum Ingame-Eingang](inbox-design.md) für AP 3.
- [Prüfplan für Overlay, Windows-App und Beta](verification.md) für AP 2, AP 4 und AP 5.
