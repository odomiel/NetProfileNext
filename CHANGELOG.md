# Changelog

## 0.6.1

**Download:** `NetProfileNext-0.6.1.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Geändert**

- Das Sprachmenü im Menü „...“ zeigt jetzt „Deutsch“ und „English“ zur Auswahl (mit Häkchen bei der aktiven Sprache) statt eines Ein/Aus-Schalters.

## 0.6.0

**Download:** `NetProfileNext-0.6.0.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Neu**

- Umschalter zwischen deutscher und englischer Sprache im Menü „...“. Die Texte werden jetzt über einen eigenen Ressourcen-Kontext mit gesetztem Sprach-Qualifier geladen (x:Uid folgt in ungepackten Apps nur der Windows-Sprache); der Umschalter startet das Programm neu. Der übernommene Legacy-Wert (z. B. `de-de.xml`) wird normalisiert.

## 0.5.6

**Download:** `NetProfileNext-0.5.6.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Behoben**
- Beim Umschalten auf DHCP blieb die bisherige feste IP-Adresse aktiv, obwohl DHCP eingeschaltet war. Ohne DHCP-Server behielt der Adapter deshalb die alte Adresse statt einer automatischen (169.254.x.x). NetProfileNext entfernt die feste Adresse jetzt, wie es auch die Windows-Einstellungen tun.
- Ein Profil mit DHCP brauchte ohne erreichbaren DHCP-Server etwa eine Minute, bis es als aktiviert galt. NetProfileNext wartet jetzt höchstens 10 Sekunden auf den DHCP-Server und meldet dann, dass keiner geantwortet hat. DHCP bleibt eingeschaltet: Windows fragt im Hintergrund weiter und verwendet bis dahin eine automatische Adresse (169.254.x.x).

## 0.5.4

**Download:** `NetProfileNext-0.5.4.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Geändert**
- Mitgelieferte .NET-Laufzeit auf 10.0.16 aktualisiert (Sicherheitsupdate von Microsoft vom 8. Dezember 2026), ebenso System.Management.
- Windows App SDK (WinUI 3) auf 2.7.2 aktualisiert (Fehlerkorrekturen von Microsoft).

## 0.5.3

**Download:** `NetProfileNext-0.5.3.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Geändert**
- Mitgelieferte Bibliothek System.Management (Zugriff auf die Netzwerkeinstellungen) auf 10.0.15 aktualisiert.

## 0.5.2

**Download:** `NetProfileNext-0.5.2.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Geändert**
- Lizenzangaben vervollständigt: Der Info-Dialog nennt das Copyright und die Autoren von Net Profiles mod, auf dem NetProfileNext beruht, und verweist auf die Projektseite auf GitHub. „Lizenzen“ öffnet die Lizenztexte von NetProfileNext (GPL-3.0-or-later mit Zusatzerlaubnis für die mitgelieferten Microsoft-Bibliotheken) und aller mitgelieferten Komponenten.

## 0.5.1

**Download:** `NetProfileNext-0.5.1.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Geändert**
- Neues Programmsymbol: das bekannte Motiv (Globus mit zwei Profilen) neu gezeichnet und in allen Größen bis 256 × 256 Pixel enthalten. Es ist damit in Taskleiste, Titelleiste, Infobereich und Explorer auch bei hoher Bildschirmskalierung scharf statt pixelig.

## 0.5.0

**Download:** `NetProfileNext-0.5.0.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Neu**
- Die Gruppen der Profilliste (Favoriten und Netzwerkadapter) lassen sich per Klick auf die Überschrift ein- und ausklappen; die Überschrift zeigt die Anzahl der Profile. Der Zustand bleibt nach einem Neustart erhalten.
- Neben jedem Netzwerkadapter stehen seine aktuellen Einstellungen, direkt vom Adapter gelesen: IP-Adresse mit Präfix, Gateway, DNS-Server und ob DHCP oder statisch – bzw. „nicht verbunden“. Die Anzeige aktualisiert sich, sobald sich eine Adresse ändert.

## 0.4.0

**Download:** `NetProfileNext-0.4.0.exe` – eine einzelne Datei ohne Installation (Windows 10/11, 64 Bit).

**Neu**
- Favoriten: Profile lassen sich mit „Favorit“ markieren und stehen dann oben in der Liste (mit dem Namen ihres Netzwerkadapters).
- Infobereich (optional, Menü „…“ → „Beim Schließen in den Infobereich“): Schließen versteckt das Fenster, ein Klick auf das Symbol im Infobereich zeigt die Favoriten zum Aktivieren sowie „Öffnen“ und „Beenden“. Aktivierungen bei verstecktem Fenster werden als Windows-Benachrichtigung gemeldet; mit Autostart startet das Programm direkt im Infobereich.
- Profile exportieren und importieren (Menü „…“): alle Profile als ZIP-Datei sichern bzw. auf einen anderen PC übertragen. Beim Import werden die Profile je Netzwerkadapter einem Adapter dieses PCs zugeordnet, vorhandene Profile werden übersprungen. Benutzernamen und Passwörter von Programmen sind in der Datei nur verschleiert, nicht verschlüsselt.
- Umschalter „Dunkles Design“ im Menü „…“: wechselt zwischen hellem und dunklem Design, die Titelleiste passt sich an. Ohne Auswahl folgt das Programm der Windows-Einstellung.
- Import der Netzwerkprofile von TCP/IP Manager (Menü „…“ → „Aus TCP/IP Manager importieren“, Datei netprfs.cfg): IP-Adresse, Subnetzmaske, Gateway, DNS-Server und Proxy werden übernommen, die Profile jeder Verbindung einem wählbaren Netzwerkadapter zugeordnet. Bereits vorhandene Profile werden übersprungen; Computername, Arbeitsgruppe, MAC-Adresse und Tastenkürzel werden nicht übernommen.
- Import der Profile von Net Profiles und Net Profiles mod (Menü „…“ → „Aus Net Profiles / Net Profiles mod importieren“): Ordner wählen (Datenordner, Ordner „profiles“ oder eine Sicherung), die Profile werden je Netzwerkadapter einem Adapter dieses PCs zugeordnet. Netzlaufwerke, Standarddrucker, Hintergrundbild und Bildschirmauflösung werden nicht übernommen.

**Behoben**
- Wechsel von einem statischen Profil zu DHCP meldete „SetGateways failed with error 71“, und das alte Gateway blieb aktiv. Jetzt wird das statische Gateway beim Umschalten auf DHCP entfernt, ebenso bei statischen Profilen ohne Gateway.
- „Proxyserver verwenden“ aus schaltet einen vorher aktivierten Windows-Proxy jetzt ab.
- Der Info-Dialog verweist auf das Forgejo-Repository statt auf das alte GitHub-Projekt.

**Geändert**
- Die Startseite gilt nur noch für Firefox (Internet Explorer gibt es unter Windows 11 nicht mehr, Edge ignoriert die Einstellung).
- Entfernt: Netzlaufwerke, Standarddrucker, Hintergrundbild und Bildschirmauflösung. Diese Einträge bestehender Profile werden ignoriert.

## 0.3.1

Deutlich kleinere Programmdatei: 37 MB statt 92 MB, bei unverändertem Funktionsumfang.

**Download:** `NetProfileNext-0.3.1-x64.exe` (für die meisten PCs) oder `NetProfileNext-0.3.1-arm64.exe` (ARM-Geräte). Eine einzelne Datei ohne Installation.

**Änderungen**
- Nicht benötigte Komponenten des Windows App SDK (KI/ML, Suche, Widgets) sind nicht mehr enthalten, ungenutzter Code wird beim Erstellen entfernt.
- Unbehandelte Fehler werden in `%TEMP%\NetProfileNext-crash.log` protokolliert – bitte bei Fehlermeldungen mitschicken.

Hinweise zu Voraussetzungen, Datenordner und SmartScreen: siehe Version 0.3.0.
## 0.3.0

Erste Version von NetProfileNext, dem Nachfolger von Net Profiles mod, mit neuer Windows-11-Oberfläche (WinUI 3).

**Download:** `NetProfileNext-0.3.0-x64.exe` (für die meisten PCs) oder `NetProfileNext-0.3.0-arm64.exe` (ARM-Geräte). Eine einzelne Datei ohne Installation, .NET und das Windows App SDK sind enthalten.

**Funktionen**
- Profile mit TCP/IP (DHCP oder statisch, DNS, WINS, DNS-Suffix), Netzlaufwerken, Standarddrucker, Proxy für Windows und Firefox, Startprogrammen, Hintergrundbild und Bildschirmauflösung
- Automatische Aktivierung beim Verbinden mit einem bestimmten WLAN
- Oberfläche auf Deutsch und Englisch, optionaler Autostart (minimiert)

**Hinweise**
- Profile liegen in `C:\ProgramData\NetProfileNext`. Profile und Einstellungen von Net Profiles mod werden beim ersten Start übernommen.
- Für IP-Änderungen fragt Windows nach Administratorrechten (UAC).
- Windows 11 24H2: Für die automatische WLAN-Aktivierung müssen die Ortungsdienste und „Desktop-Apps den Zugriff auf Ihren Standort erlauben“ eingeschaltet sein.
- Voraussetzung: Windows 10 2004 oder neuer bzw. Windows 11, 64 Bit.
- Die Dateien sind nicht signiert, SmartScreen kann beim ersten Start warnen („Weitere Informationen“ → „Trotzdem ausführen“). Prüfsummen: `SHA256SUMS.txt`.