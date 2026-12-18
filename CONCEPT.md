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
   - Kopfbereich in der App-Farbe mit großer Uhr, Datum und Wetter, der beim Scrollen zu einer schmalen Leiste wird; darunter fest der Hilfe-Streifen (Prominent unter der Begrüßung, Kompakt als „SOS“ im Titel oder Ausgeblendet)
   - Hinweise gestapelt mit eigener Eingangszeit, Lieblingskontakte als runde Bilder, Orte als Kacheln mit dezenten Bildern
   - Menüs öffnen direkt unter dem angetippten Element; „Einfache Darstellung“ ohne Verzierungen, bei hohem Kontrast immer

6. **Optionaler Kioskmodus** (Android, standardmäßig aus, nur im Betreuer-Bereich)
   - „Im Kioskmodus starten“: Bildschirmfixierung („App anheften“) beim App-Start, damit die App nicht versehentlich verlassen wird; höchstens eine Nachfrage pro Sitzung, „Kioskmodus jetzt starten/beenden“ in den Einstellungen
   - Anrufe, Hilfe-Anrufe und Wegbeschreibungen lösen die Fixierung kurz und bieten sie bei der Rückkehr wieder an
   - „Als Startbildschirm (Launcher) erlauben“: Erinnerfant als Home-App eines fest eingerichteten Senioren-Handys; erst nach dem Einschalten bietet Android die App als Startbildschirm an („Standard-Startbildschirm wählen“)
   - Die Home-Taste und jeder „Start“-Eintrag der App führen immer zur Startseite – aus jedem Tab und jeder Unterseite (#52)
   - Schnellstart-Apps (#38): vom Betreuer freigegebene Apps (z. B. WhatsApp); die als Favoriten markierten („Auf Startseite anzeigen“) stehen in fester Reihenfolge als Kacheln auf der Startseite, der schlichte Textbutton „Alle Apps“ öffnet den Vollbild-App-Drawer mit Suchleiste, „Zuletzt genutzt“ und allen freigegebenen Apps von A–Z (#65) – auch in der einfachen Darstellung erreichbar; im Kioskmodus (angeheftet) werden keine externen Apps angeboten: „Meine Apps“ und „Alle Apps“ sind dann ausgeblendet (#52)

7. **Elefant-Tamagotchi „Eli Elefant“ (kurz „Eli“)** (Gamification, standardmäßig an, nur in der normalen Ansicht)
   - Eli lebt im Kopfbereich der Startseite: Himmel mit Wiese oder Wüste, das Wetter rückt neben die Uhrzeit, der Elefant steht rechts
   - Gefüttert wird er in einem gleitenden Fenster von 48 Stunden nur aus Alltag und sozialen Kontakten: Anrufe mit bekannten Kontakten, erkannte Orte & Wege, Tagebuch-Einträge und Spielzeit – nie aus Spielergebnissen; ausgeschlossene Einträge zählen nicht, abgeschaltete Funktionen machen ihn nicht hungrig
   - Alte offene Aufgaben (#111): Sind mindestens 3 Aufgaben, die auf der Aufgabenseite noch offen sichtbar sind, älter als 48 Stunden (im Demo-Modus älter als das Demo-Fenster), ist der Elefant höchstens traurig, auch wenn Anrufe und Orte erfüllt sind; erledigte, weggewischte und zurückgestellte Aufgaben zählen nicht, 1–2 alte Aufgaben ändern nichts, und alte Aufgaben werden nicht automatisch verworfen
   - Das Zustandsdiagramm der Stimmung steht in [docs/elephant-mood.md](docs/elephant-mood.md) und wird mit jeder Änderung an den Stimmungsregeln oder ihrer Darstellung aktualisiert
   - Stimmungen: **Glücklich** (ab 65 % Erfüllung oder zwei voll erfüllten Bereichen, tänzelt), **Traurig** (25–64 %, müde), **Sauer** (unter 25 %, komisch grummelig; für Betreuende auf „Höchstens traurig“ begrenzbar)
   - Eingangsanimation und ruhige Stimmungs-Bewegung, bei „Animationen reduzieren“ ohne Bewegung; Antippen öffnet die Futter-Übersicht
   - Einstellungen unter „Darstellung“: Erinnerfant anzeigen, Landschaft (Wiese/Wüste), Stimmung „Sauer“
   - Soziale Besucher-Tiere: nach Anrufen mit bekannten Kontakten besuchen ihn kleine Tiere (Wiese: Vogel und Igel, Wüste: Erdmännchen und Fennek)

8. **Kennzahlen-Dashboard** (Betreuer-Bereich)
   - Kurven für Anrufe mit Kontakten, Wege & Orte, Tagebuch-Einträge, Spielzeit und Gesamtaktivität
   - Zeiträume 7 Tage und 1 Monat (täglich), 3 Monate (wöchentlich), 1 Jahr und 3 Jahre (monatlich) mit Summe und Durchschnitt
   - Die Berechnung der kognitiven Werte steht in [docs/cognitive-metrics.md](docs/cognitive-metrics.md) und wird mit jeder Änderung an dieser Berechnung aktualisiert

9. **Anruf-Erinnerung, Startton und Demo-Modus** (#33)
   - Nach einem beendeten Anruf erinnert Erinnerfant freundlich daran, kurz zu notieren, worum es ging – wahlweise als Android-Benachrichtigung, als Hinweis-Karte im Dashboard oder beides (Standard); keine SMS
   - Jede App-Nachricht beginnt mit einem festen, etwa einsekündigen Elefantentröten: warmer, tiefer Grundton mit gut hörbarem höherem Anteil für ältere Ohren, nicht aufdringlich; Stumm- und Nicht-stören-Modus werden beachtet; „Ton testen“ in den Einstellungen
   - Demo-Modus (ein Schalter im Betreuer-Bereich, standardmäßig aus): Fütterung und Stimmung in 1–3 Minuten, Besucher-Tiere alle 90 Sekunden, Hinweise kommen und gehen in 20–45 Sekunden; echte Daten bleiben unverändert
   - Hilferuf: die erste Kontaktperson erhält vor dem Anruf automatisch eine SMS mit Google-Maps-Link zur Position; scheitert die SMS, wird trotzdem sofort angerufen (offen: Feinortung im Setup oder erst beim Einrichten des Hilfe-Knopfs)

10. **Zentraler Fotopool** (#34)
   - Ein gemeinsamer Dienst liefert die Bilder für alle Spiele und Widgets: eigene Fotos (über die Android-Fotoauswahl oder per „Teilen“ aus anderen Apps hinzugefügt, ohne Berechtigung), neueste zuerst, Anzahl einstellbar (10, 20, 50 oder alle)
   - Bildschirmfotos (Dateiname mit „Screenshot“, Screenshots-Ordner) werden vor der Auswahl der neuesten Fotos aussortiert
   - Kontaktbilder für kontaktbasierte Spiele, ohne 800-Pixel-Mindestgröße
   - Fehlen Fotos, springen zehn mitgelieferte Landschaftsbilder (1024 px) bzw. zehn gezeichnete Comic-Figuren mit erfundenen Namen (Hugo, Frieda, Otto …) ein; echte Fotos haben immer Vorrang, Comic-Figuren nie im Bilder-Puzzle
   - Von der Familie geschickte Fotos folgen in einer späteren Version

11. **„Finde Hugo“** (#28)
   - Kontaktkarten (echte Kontaktfotos, aufgefüllt mit den Comic-Figuren) liegen offen auf dem Spieltisch und werden eingeprägt; danach werden sie verdeckt und die genannte Person wird wiedergefunden – in höheren Stufen alle zwei oder drei Karten dieser Person
   - 20 feste Stufen von 2×2 über 2×3, 3×3, 3×4, 4×4 und 4×5 bis 5×5 Karten
   - Stufen 1–5: händisches Umdrehen mit „Karten umdrehen“, ganz ohne Zeitlimit; ab Stufe 6 drehen sich die Karten nach einer ruhigen Vorschau (12–18 Sekunden) von selbst um
   - Richtig aufgedeckt: grüner Rahmen mit Haken, andere Person: roter Rahmen mit Kreuz; danach liegen alle Karten offen, mit „Nächste Stufe“, „Nochmal“ und „Zurück“
   - Punkte für das Kurzzeitgedächtnis: Treffsicherheit (80 %) und Suchzeit (20 %); „Wer spielt?“, Vorlesen, Weiterspielen und Bestleistung wie bei allen Spielen

12. **Zentraler Antwort-Abgleich (`MatchingService`)** (#35) – Basis für alle Quizzes und Funktionen
   - Eingaben (getippt, gesprochen oder angetippt) werden normalisiert: Kleinschreibung, ohne Satzzeichen, Abkürzungen aufgelöst (z. B. „z. B.“, „ca.“, „Str.“), Umlaute und ß tolerant („Muenchen“ = „München“)
   - Abgleich gegen akzeptierte Antworten und Synonyme pro Frage; kleine Tipp- und Hörfehler bei längeren Wörtern werden toleriert
   - Verneinungen („nicht“, „kein“, „nie“, „glaube nicht“, „auf keinen Fall“, „eher nicht“ …) kippen die Antwort; bei Widersprüchen („ich glaube nicht, oder doch, eigentlich schon“) entscheidet das letzte klare Signalwort
   - Zahlwörter und Ziffern sind gleichwertig („drei“ = „3“, „drei und fünf“ = „3 5“)
   - Nicht erkannte Eingaben („unbekannt“) werden **verworfen**: Sie zählen als falsche Antwort, es wird nichts gespeichert, und der Spieler bekommt eine ruhige, klare Rückmeldung, dass die Antwort nicht erkannt wurde
   - Vorbereitet: eine optionale spätere KI-Schicht, die ausschließlich bei „unbekannt“ gefragt wird (`IUnknownMatchAiFallback`, derzeit ohne Funktion)

13. **„Durchgerüttelt“** (#35) – Arbeitsgedächtnis, Ablenkungsresistenz und sanfter Profilaufbau
   - Ablauf: Merken (Würfel wird gewürfelt bzw. Stimulus gezeigt/abgespielt, ruhiger Countdown, „Weiter“ jederzeit) → 3 bis 8 Zwischenfragen → Kernfrage „Welche Augenzahl hast du gewürfelt?“ (bzw. passend zum Modus)
   - Sechs Modi: Würfel, Bilder/Symbole, Farben mit Namen, Zahlenkombinationen, kurze Wörter, Tierstimmen (Audio-Modus mit „Nochmal anhören“ und zuschaltbarem Text; sechs eindeutige echte Aufnahmen: Hahn, Hund, Katze, Kuh, Schaf, Pferd – Tiername und Tierruf wie „Kikeriki“ oder „Miau“ zählen als Antwort)
   - Der Modus wird nicht vom Spieler gewählt, sondern wechselt automatisch mit der Stufennummer: `(Stufe − 1) mod 6` in der Reihenfolge Würfel, Bilder/Symbole, Farben, Zahlen, Wörter, Tierstimmen (Stufe 1 = Würfel, Stufe 6 = Tierstimmen, Stufe 7 = Würfel … Stufe 20 = Bilder/Symbole). Das Stufen-Briefing nennt Stufe und Modus in der Überschrift.
   - 20 feste Stufen: 1 → 2 → 3 → 4 Dinge zum Merken und 3 → 5 → 7 → 8 Zwischenfragen; alle zwei Stufen ein Schritt mehr, die zweite Stufe eines Paares zeigt etwas kürzer
   - Fragenkatalog: 100 profilbildende Fragen (Basisdaten, Wohnen, Familie, Alltag, Gesundheit, Biografie, Vorlieben, Gewohnheiten; je mit Profilfeld und Wiederholungsintervall, die fälligen werden gezogen) und 300 Alltagsfragen (Wetter, Tagesablauf, Allgemeinwissen; nie geloggt, nie gewertet)
   - Drei getrennte Maße: sichtbare Trefferquote mit kurzer Ermutigung; still im Hintergrund die Profilstabilität (stimmen wiederholte Antworten überein?) und die Ablenkungsresistenz (viele vs. wenige Zwischenfragen)
   - Gastmodus: nur Alltagsfragen, keine Profilantworten werden gespeichert, Gäste werden nicht gewertet

### Gestaltungsregeln für alle Spiele
- **Spiel-Header:** Oben links steht der Spielname, oben rechts der aktuelle Spielername. Ein Tipp auf den Spielernamen öffnet die Spielerauswahl zum Wechseln. (Begründung: spart Platz gegenüber einer dauerhaft sichtbaren Spielerauswahl-Leiste.) – *Umgesetzt in 1.16.0 für „Bilder-Puzzle“, „Finde Hugo“ und „Durchgerüttelt“ ([#36](https://github.com/frogsters/Erinnerfant/issues/36)).*
- **Kompakter Footer & kein Scrollen im Spielbereich:** Der Footer ist kompakt (geringe Höhe, reduzierte Ränder/Padding). Während des Spiels darf kein Scrollen nötig sein – alle Karten/Elemente sind vollständig sichtbar, und zentrale Aktionsbuttons (wie „Karten umdrehen“ bei „Finde Hugo“) bleiben dauerhaft im Blickfeld und erreichbar. Sinnvolle Ausnahme: Brauchen Inhalte mehr Platz (z. B. viele Antwortvorschläge bei „Durchgerüttelt“ oder große Schriftgrößen), darf der mittlere Spielbereich sauber scrollen, damit nie etwas abgeschnitten oder gequetscht wird – Header, Footer und Antwort-Buttons bleiben dabei fest sichtbar. – *Umgesetzt in 1.16.0 für alle drei Spiele ([#36](https://github.com/frogsters/Erinnerfant/issues/36)).*
- **Verlassen mit der Zurück-Taste:** Läuft eine Runde, fragt die Zurück-Taste (Pfeil oben und System-Zurück) nach: Das Spiel bleibt als offenes Spiel gespeichert, Auswahl „Wirklich verlassen“ oder „Zurück zum Spiel“. Normales Beenden, „Später weiter“ und das Ergebnis fragen nicht nach.
- **Spielemenü und „Wer spielt?“:** kompakte Kacheln, zwei nebeneinander; „Überrasch mich“ steht ganz oben über beide Spalten, ohne Einleitungstext darüber.
- Gilt für Bilder-Puzzle, „Finde Hugo“, „Durchgerüttelt“ und alle künftigen Spiele; die Umsetzung im Code folgt in einem eigenen Schritt.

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
