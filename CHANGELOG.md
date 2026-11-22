# Changelog

## 0.3.0

Erste Version von NetProfileNext, dem Nachfolger von Net Profiles mod, mit neuer Windows-11-Oberfläche (WinUI 3).

**Download:** `NetProfileNext-0.3.0-x64.exe` (für die meisten PCs) oder `NetProfileNext-0.3.0-arm64.exe`
(ARM-Geräte). Eine einzelne Datei ohne Installation, .NET und das Windows App SDK sind enthalten.

**Funktionen**
- Profile mit TCP/IP (DHCP oder statisch, DNS, WINS, DNS-Suffix), Netzlaufwerken, Standarddrucker, Proxy für Windows
  und Firefox, Startprogrammen, Hintergrundbild und Bildschirmauflösung
- Automatische Aktivierung beim Verbinden mit einem bestimmten WLAN
- Oberfläche auf Deutsch und Englisch, optionaler Autostart (minimiert)

**Hinweise**
- Profile liegen in `C:\ProgramData\NetProfileNext`. Profile und Einstellungen von Net Profiles mod werden beim ersten
  Start übernommen.
- Für IP-Änderungen fragt Windows nach Administratorrechten (UAC).
- Windows 11 24H2: Für die automatische WLAN-Aktivierung müssen die Ortungsdienste und „Desktop-Apps den Zugriff auf
  Ihren Standort erlauben“ eingeschaltet sein.
- Voraussetzung: Windows 10 2004 oder neuer bzw. Windows 11, 64 Bit.
- Die Dateien sind nicht signiert, SmartScreen kann beim ersten Start warnen („Weitere Informationen“ → „Trotzdem
  ausführen“). Prüfsummen: `SHA256SUMS.txt`.