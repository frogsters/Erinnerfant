# Berechnung der kognitiven Werte

Diese Diagramme zeigen, wie aus einer Spielrunde ein Score von 0 bis 100 wird und wie der Betreuer-Bereich daraus die kognitiven Kurven bildet. Stand: Build 47.

Wenn sich die Berechnung ändert, wird dieses Dokument im selben Schritt aktualisiert.

## Vom Spiel zur Kurve

```mermaid
flowchart TD
    Round([Spielrunde]) --> Fast{Beendet und kürzer als 3 Sekunden?}
    Fast -->|ja| Skip[Gespeichert, aber von der Wertung ausgeschlossen]
    Fast -->|nein| Game[Das Spiel berechnet einen Score von 0 bis 100]
    Game --> Store[Score wird mit dem Haupt-Denkbereich des Spiels gespeichert]
    Store --> Dim[Score je Denkbereich]
    Store --> Best[Nähe zur Bestleistung]
    Dice([Runden von Durchgerüttelt]) --> Dist[Ablenkungsresistenz]
    Profile([Wiederholte Profilantwort in Durchgerüttelt]) --> Stab[Profilstabilität]
```

Ein abgebrochener Durchgang der Hauptperson wird gespeichert und zählt für den Score je Denkbereich, aber nicht für die Nähe zur Bestleistung. Nur eine beendete Runde unter 3 Sekunden wird von der Wertung ausgeschlossen.

Jedes Spiel schreibt den Score nur auf seinen Haupt-Denkbereich:

| Spiel | Haupt-Denkbereich |
| --- | --- |
| Bilder-Puzzle | Räumliche Orientierung |
| Finde Hugo | Kurzzeitgedächtnis |
| Durchgerüttelt | Kurzzeitgedächtnis |
| Startampel | Exekutive Kontrolle |
| Klangfolge | Auditives Arbeitsgedächtnis |
| Blitzschnell | Reaktion |
| Malstunde | Feinmotorik |
| Erinnerungs-Quiz | Langzeitgedächtnis |

Klangfolge nennt zusätzlich die Reaktion, Malstunde die räumliche Orientierung und das Erinnerungs-Quiz das Kurzzeitgedächtnis. Diese zweiten Bereiche steuern die Spielauswahl, bekommen aber keinen eigenen gespeicherten Score.

## Score je Spiel

### Bilder-Puzzle

```mermaid
flowchart TD
    A[Richtig liegende Teile geteilt durch alle Teile] --> S["Score = 100 × Genauigkeit × (0,5 + 0,3 × Zugeffizienz + 0,2 × Tempo)"]
    M[Mindestzüge geteilt durch gebrauchte Züge, höchstens 1] --> S
    T[Referenzzeit geteilt durch Spielzeit, höchstens 1] --> S
```

Züge und Tempo zählen nur über die Genauigkeit. Ein unfertiges Brett kann deshalb nicht hoch punkten.

### Finde Hugo

```mermaid
flowchart TD
    F[Gefundene Kopien geteilt durch gesuchte Kopien] --> S["Score = 100 × gefunden × (0,8 × Trefferquote + 0,2 × Tempo)"]
    P[Gefundene Kopien geteilt durch alle umgedrehten Karten] --> S
    T[Referenzzeit geteilt durch Suchzeit, höchstens 1] --> S
```

Wurde keine Karte umgedreht, ist die Trefferquote 0.

### Durchgerüttelt

```mermaid
flowchart TD
    R[Erinnerte Begriffe] --> S["Score = 100 × Trefferquote"]
    U[Nicht erkannte Antwort zählt als kein Treffer] --> S
    Z[Zwischenfragen zählen nicht] --> S
```

### Startampel

```mermaid
flowchart TD
    P[Richtige Antworten, inkongruente Wörter zählen doppelt] --> S["Score = 100 × (0,75 × Genauigkeit + 0,25 × Tempo × Anteil richtiger Antworten)"]
    T[Referenzzeit geteilt durch mittlere Reaktionszeit der richtigen Antworten, höchstens 1] --> S
```

Ohne richtige Antwort ist das Tempo 0.

### Klangfolge

```mermaid
flowchart TD
    C{Folge gelöst?} -->|beim ersten Versuch| Full[1]
    C -->|nach dem Wiederholen| Second[0,6]
    C -->|nicht gelöst| Part["0,3 × richtige Tipper vom Anfang geteilt durch Länge"]
    Full --> M[Mittelwert der Folgen]
    Second --> M
    Part --> M
    M --> S["Score = 100 × (0,75 × Gedächtnis + 0,25 × Tempo × Anteil gelöster Folgen)"]
    T[Referenzzeit geteilt durch mittlere Tippzeit der gelösten Versuche, höchstens 1] --> S
```

### Blitzschnell

```mermaid
flowchart TD
    A[Rechtzeitig getroffene Felder geteilt durch alle Durchgänge] --> S["Score = 100 × (0,4 × Trefferquote + 0,6 × Tempo × Trefferquote) − Abzug"]
    T[Referenzzeit geteilt durch mittlere Reaktionszeit der Treffer, höchstens 1] --> S
    E[Tipper vor dem Signal oder auf gelbes Aufblinken: 2 Punkte, höchstens 10] --> S
```

### Malstunde

```mermaid
flowchart TD
    C[Nachgefahrener Anteil, 90 % gilt schon als vollständig] --> S["Score = 100 × Abdeckung × (0,4 + 0,6 × Genauigkeit) × Zurückhaltung"]
    P[Anteil der Linie nahe der Vorlage, 80 % gilt als ganz genau] --> S
    L[Gezeichnete Länge bis zum 2,5-Fachen der Vorlage kostet nichts, darüber sinkt der Score] --> S
```

Eine leere Zeichnung ergibt 0. Wackelige Linien behalten mindestens 40 % der Abdeckung.

### Erinnerungs-Quiz

```mermaid
flowchart TD
    R[Richtige Antworten geteilt durch alle Fragen] --> S["Score = 100 × Anteil richtiger Antworten"]
```

Es gibt keinen Zeitdruck.

## Kognitive Kurven

```mermaid
flowchart TD
    Scores[Gespeicherte Spiel-Scores] --> Played{Denkbereich im Punkt selbst gespielt?}
    Played -->|nein| Gap1[Lücke, nicht 0]
    Played -->|ja| EMA[Laufender Score im Fenster 30, 90 oder 365 Tage bis zum Punkt]
    EMA --> One[Kurve dieses Denkbereichs]
    EMA --> Mean[Score je Denkbereich: Mittelwert der in diesem Punkt gespielten Bereiche]

    Prof[Profilantworten mit Vergleich zur früheren Antwort] --> PW{Vergleich im Fenster?}
    PW -->|nein| Gap2[Lücke]
    PW -->|ja| Stab["Profilstabilität = 100 × übereinstimmende Vergleiche / alle Vergleiche"]

    Dice[Runden von Durchgerüttelt im Fenster von 14 Tagen] --> Both{Mindestens eine Runde mit höchstens 3 und eine mit mindestens 7 Zwischenfragen?}
    Both -->|nein| Gap3[Lücke]
    Both -->|ja| Dist["Ablenkungsresistenz = 100 × mittlere Trefferquote bei vielen / mittlere Trefferquote bei wenigen"]

    Fin[Beendete Runden eines Spiels im Punkt] --> PB["Beste Runde im Punkt / beste Runde dieses Spiels bis zum Ende des Punkts"]
    Fin --> PA["Durchschnitt im Punkt / dieselbe Bestleistung"]
    PB --> Avg1[Nähe zur Bestleistung, beste Runde: Mittelwert über die gespielten Spiele]
    PA --> Avg2[Nähe zur Bestleistung, Durchschnitt: Mittelwert über die gespielten Spiele]
```

Der laufende Score ist ein exponentiell gleitender Mittelwert. Die erste Runde ist der Startwert. Jede weitere Runde verschiebt ihn um 30 % des Abstands zu ihrem Score. Ohne Runde wäre der neutrale Wert 50, aber ein Punkt ohne gespielten Denkbereich wird als Lücke gezeigt.

Bei der Ablenkungsresistenz zählen Runden mit 4 bis 6 Zwischenfragen weder als wenig noch als viel Ablenkung. Ist die mittlere Trefferquote bei wenigen Zwischenfragen 0, ist der Wert 100, wenn bei vielen Zwischenfragen noch etwas getroffen wurde, sonst eine Lücke.

100 bei der Nähe zur Bestleistung heißt: die Bestleistung wurde erreicht oder eingestellt. Die Kurve des Durchschnitts liegt nie über der Kurve der besten Runden.
