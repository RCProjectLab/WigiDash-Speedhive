# MSV Speedhive 1.4

RC-Training mit MYLAPS Speedhive auf dem WigiDash und unter Windows. Vergleiche Runden, Bestzeiten und den Rückstand auf den schnellsten Rundenschnitt.

**[Windows-Paket mit Widget herunterladen](https://github.com/RCProjectLab/WigiDash-Speedhive/raw/refs/heads/main/MSV-Speedhive-WigiDash-1.4.zip)** · [Installation](#installation) · [Anleitung](Anleitung.txt)

![MSV Speedhive auf dem G.SKILL WigiDash](msv.jpg)

## Installation

Du benötigst Windows 10 oder 11 mit .NET Framework 4.8 und für das Widget den G.SKILL WigiDash Manager (Referenzversion 1.2.9519.34181).

1. Entpacke `MSV-Speedhive-WigiDash-1.4.zip` vollständig in einen neuen Ordner.
2. Beende den WigiDash Manager auch im Infobereich der Taskleiste.
3. Starte `WigiDash-installieren.cmd` im entpackten Ordner.
4. Öffne den Manager wieder und ziehe das Widget auf eine freie **5 × 4**-Seite.

**Ohne WigiDash** kannst du `MSV-Speedhive.exe` direkt starten. `Demo.cmd` zeigt Beispieldaten. Für das Widget kann die separate Windows-Anzeige geschlossen bleiben.

## Eigene Strecke auswählen

Trage in den Widget-Einstellungen die numerische Strecken-ID oder den [Practice-Link](https://speedhive.mylaps.com/practice/52032148) ein und klicke auf **Übernehmen**. In der Windows-App findest du das Feld oben. Voreingestellt ist der MSV Neubrandenburg mit der ID `52032148`. Jede Widget-Instanz speichert ihre eigene Auswahl. So kannst du auf einer zweiten Seite eine weitere Strecke beobachten.

## Training auswerten

- Tippe auf einen Spaltenkopf, um die Reihenfolge zu ändern. Eine Fahrerzeile öffnet die Details. Wische zum Blättern zwischen Seiten mit je sieben Fahrern.
- **BEST** zeigt die schnellste Runde. **AVG** gewichtet die einzelnen Fahrten nach Rundenzahl. **Δ P1 (AVG)** zeigt, wie viele Sekunden pro Runde zum besten Schnitt fehlen.
- Die Anzeige fragt alle 30 Sekunden die öffentlichen Practice-Daten ab. Sie berücksichtigt den jüngsten Trainingstag nach deutscher Zeit innerhalb der letzten 30 Aktivitäten. Bei fehlenden Ergebnissen prüfe zuerst die Strecken-ID auf Speedhive.

Ein ESP32 ist für diese Version nicht erforderlich.

## Quellcode und Prüfsumme

Die C#-Dateien kannst du direkt im Repository lesen. Das ZIP enthält zusätzlich die vollständige Ordnerstruktur und die Build-Skripte. Zum Kompilieren im entpackten Ordner `Source` mit installiertem WigiDash Manager `.\Build.ps1` in Windows PowerShell ausführen. Die Programme sind nicht digital signiert.

SHA-256 des Windows-Pakets

`9E6259A4A44D946A1920992F84BEB0A197D5F02C91E2F9DA56A5194785F3E998`
