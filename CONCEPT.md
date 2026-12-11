# Erinnerfant – Gesamtkonzept

## Vision
Eine seniorenfreundliche App, die Menschen mit beginnender Vergesslichkeit oder leichter Demenz hilft, den Alltag besser zu erinnern. Statt reiner Spiele steht das Protokollieren und Rekapitulieren echter Tagesereignisse im Vordergrund.

## Zielgruppe
- Pensionisten und Senioren mit leichter Vergesslichkeit
- Angehörige, die unterstützen möchten
- Menschen, die analoge Gewohnheiten haben und eine niedrige Einstiegshürde brauchen

## Kernprinzipien
- **Niedrige Hürde**: Große Schrift, große Buttons, Spracheingabe, einfache Navigation
- **Echte Erinnerungen**: Die eigenen Erlebnisse der letzten Tage sind die Basis für Übungen
- **Lokal & privat**: Daten bleiben auf dem Gerät (SQLite)
- **Familie einbindbar**: Partner und Angehörige können später Ereignisse teilen
- **Erweiterbar**: Spiele und Quizzes kommen modular dazu

## MVP (Version 1.0)

### Funktionen
1. **Setup**
   - Name eingeben
   - Optional Familienmitglieder anlegen

2. **Tagesprotokoll**
   - „Was war heute wichtig?“
   - Eingabe per Text oder Sprache
   - Speichern mit Datum und Quelle

3. **Erinnerungsabfrage**
   - Am nächsten Tag: „Was ist gestern passiert?“
   - Hinweise und später Bewertung (Correct / Partial / Incorrect)

4. **Termine**
   - Anstehende Termine anzeigen
   - „Welche Termine stehen an?“
   - Später echte Kalender-Integration

5. **Übersicht**
   - Große Startseite mit Datum, Terminen und Aktionsbuttons
   - Kopfbereich in der App-Farbe mit großer Uhr, Datum und Wetter, der beim Scrollen zu einer schmalen Leiste wird; darunter fest der Hilfe-Streifen (Auffällig, Dezent oder Aus)
   - Hinweise gestapelt mit eigener Eingangszeit, Lieblingskontakte als runde Bilder, Orte als Kacheln mit dezenten Bildern
   - Menüs öffnen direkt unter dem angetippten Element; „Einfache Darstellung“ ohne Verzierungen, bei hohem Kontrast immer

6. **Optionaler Kioskmodus** (Android, standardmäßig aus, nur im Betreuer-Bereich)
   - „Im Kioskmodus starten“: Bildschirmfixierung („App anheften“) beim App-Start, damit die App nicht versehentlich verlassen wird; höchstens eine Nachfrage pro Sitzung, „Kioskmodus jetzt starten/beenden“ in den Einstellungen
   - Anrufe, Hilfe-Anrufe und Wegbeschreibungen lösen die Fixierung kurz und bieten sie bei der Rückkehr wieder an
   - „Als Startbildschirm (Launcher) erlauben“: Erinnerfant als Home-App eines fest eingerichteten Senioren-Handys; erst nach dem Einschalten bietet Android die App als Startbildschirm an („Standard-Startbildschirm wählen“)

### Nicht im MVP
- Spiele und Quizzes
- Einkaufslisten
- Partner-Sharing (Datenmodell vorbereitet)
- Arbeitsblätter / Scannen
- Statistiken für den Nutzer
- Bewegungsanreize

## Technologie

| Bereich | Entscheidung |
|---------|--------------|
| Plattform | .NET MAUI (Android + iOS) |
| Architektur | MVVM + CommunityToolkit.Mvvm |
| Speicherung | SQLite (lokal) |
| Code | Englisch mit XML-Dokumentation |
| UI | Deutsch (.resx) |
| Erweiterbarkeit | IGameModule / IQuizGenerator (später) |

## Datenmodell (Auszug)

- `Person` (Name, Beziehung, IsPrimaryUser)
- `Event` (Datum, Titel, Quelle, CreatedByPersonId)
- `Appointment` (Datum, Titel, Ort)
- `RecallTask` (EventId, ScheduledFor, Result)

## Spätere Features (nach MVP)

- Partner und Familie teilen Ereignisse
- Einkaufslisten als Quiz-Basis
- Gedächtnisspiele (modular nachlieferbar)
- Bewegungsanreize (Spaziergang vorschlagen)
- Weltgeschehen und aktuelle Nachrichten einbinden
- KI-Unterstützung für personalisierte Fragen
- Druckbare Arbeitsblätter + Scannen

## Name
**Erinnerfant** – Erinnerung + Elefant (bekannt für gutes Gedächtnis)

## Repository
https://github.com/frogsters/Erinnerfant
