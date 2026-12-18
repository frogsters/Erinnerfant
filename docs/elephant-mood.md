# Stimmung von Eli Elefant

Der Elefant auf der Startseite heißt **Eli Elefant**, kurz **Eli** (früher in der App „Erinnerfant“ genannt). Das Spiel „Finde Hugo“ trägt den Namen der gezeichneten Comic-Figur Hugo auf den Kontaktkarten und ist davon unabhängig.

Dieses Diagramm zeigt, wie die Stimmung von Eli berechnet wird. Stand: Build 46, einschließlich der Begrenzung durch alte offene Aufgaben aus [#111](https://github.com/frogsters/Erinnerfant/issues/111).

Es ist kein Ablauf, der von der vorherigen Stimmung abhängt. Die App wertet jedes Mal das gleitende Fenster neu aus, im Normalbetrieb die letzten 48 Stunden.

```mermaid
flowchart TD
    Start([Aktivität der letzten 48 Stunden]) --> None{Kein Bereich verfügbar?}
    None -->|ja| Happy[Glücklich]
    None -->|nein| CallsFull{Anrufe voll erfüllt oder Anrufe zählen nicht?}
    CallsFull -->|nein| Gate
    CallsFull -->|ja| Few{Weniger als 3 Bereiche verfügbar?}
    Few -->|ja| AllFed{Alle verfügbaren Bereiche voll?}
    Few -->|nein| Share{Erfüllung mindestens 80 % oder mindestens 3 Bereiche voll?}
    AllFed -->|ja| Over[Überglücklich]
    AllFed -->|nein| Gate
    Share -->|ja| Over
    Share -->|nein| Gate
    Gate{Anrufe zählen nicht oder mindestens zur Hälfte erfüllt?}
    Gate -->|nein| Low
    Gate -->|ja| HappyRule{Erfüllung mindestens 65 % oder mindestens 2 Bereiche voll?}
    HappyRule -->|ja| Happy
    HappyRule -->|nein| Low
    Low{Erfüllung unter 25 % und Sauer erlaubt?}
    Low -->|ja| Angry[Sauer]
    Low -->|nein| Sad[Traurig]
    Over --> Cap{Mindestens 3 sichtbare offene Aufgaben älter als 48 Stunden?}
    Happy --> Cap
    Cap -->|ja| Sad
    Cap -->|nein| Stay[Diese Stimmung bleibt]
```

## Regeln

- Die Bereiche sind Anrufe, Orte, Tagebuch und Spielen. Ein Bereich ist voll bei 2 Anrufen, 2 Orten, 2 Tagebucheinträgen oder 20 Minuten Spielen.
- Die Erfüllung ist der Durchschnitt der Füllstände der verfügbaren Bereiche. Jeder Bereich zählt höchstens bis zu seinem Ziel.
- Ein abgeschalteter oder nicht lesbarer Bereich zählt weder als Futter noch als Mangel.
- Glücklich braucht zusätzlich, dass die Anrufe mindestens zur Hälfte erfüllt sind, außer wenn der Bereich Anrufe nicht zählt.
- Überglücklich braucht volle Anrufe, außer wenn dieser Bereich nicht zählt. Sind weniger als 3 Bereiche verfügbar, müssen alle verfügbaren voll sein. Ohne verfügbaren Bereich bleibt Eli glücklich, nicht überglücklich.
- Ist „Sauer“ in den Einstellungen abgeschaltet, ist die niedrigste Stimmung traurig.
- Eine Aufgabe zählt für die Begrenzung erst, wenn sie älter als das Fenster ist, und nur, wenn sie auf der Aufgabenseite noch offen sichtbar ist. Erledigte, weggewischte und noch zurückgestellte Aufgaben zählen nicht. Eine zurückgestellte Aufgabe zählt, sobald sie wieder sichtbar und alt genug ist. 1 oder 2 alte offene Aufgaben ändern nichts. Die Begrenzung macht Eli höchstens traurig, nie sauer. Alte Aufgaben werden nicht verworfen. Kann die Aufgabenliste nicht gelesen werden, greift die Begrenzung nicht.
- Glücklich und überglücklich stehen auf der Wiese, traurig und sauer in der Wüste.
- Im Demo-Modus gelten dieselben Regeln, nur mit einem Fenster von Minuten und dem Ziel 1 je Bereich.
- Die Stimmungsauswahl im Demo-Bereich kann die angezeigte Stimmung überschreiben. Die berechnete Stimmung bleibt dabei unverändert.

## Noch nicht eingebaut

Die deutlichere Darstellung der Stimmungen aus [#112](https://github.com/frogsters/Erinnerfant/issues/112) ist noch nicht eingebaut und deshalb nicht im Diagramm. Geplant sind dort unter anderem eine Träne bei Traurig, eine bewölkte Wiese bei Traurig und die Wüste bei Sauer.

Wenn sich die Regeln oder die Darstellung der Stimmung ändern, wird dieses Dokument im selben Schritt aktualisiert.
