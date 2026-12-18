# Google Play: Berechtigungserklärung für Build 69 (Telefon-App, #132)

Stand: 18.12.2026, geprüft auf main (Commit 349643f) und am zusammengeführten Manifest der zuletzt gebauten Release-APK (aapt2 dump xmltree).

Dieses Dokument sammelt, was für die **Berechtigungserklärung (Permissions Declaration Form)** in der Play Console beim nächsten Upload in den geschlossenen Test gebraucht wird. Es ändert nichts an der Play Console, am geschlossenen Test oder an der Datenschutzerklärung. Ein Upload und das Ausfüllen des Formulars erfolgen nur, wenn Martin den Build ausdrücklich auswählt und freigibt.

## 1. Ergebnis in Kürze

| Berechtigung | Im Manifest | Play-Erklärung nötig? |
| --- | --- | --- |
| READ_CALL_LOG | ja, neu seit #132 | **Ja**, neu. Kernfunktion „Standard-Telefon-App“ (Default Phone handler). Demo-Video nötig. |
| SEND_SMS | ja, seit #33/#51 (Notfall-SMS) | **Ja**, falls noch nicht bei einem früheren Upload erklärt. Ausnahme „Notfall-/Sicherheits-SMS“. |
| ACCESS_BACKGROUND_LOCATION | ja, Orte/Wege (#14) | **Ja**, falls noch nicht erklärt. Eigene Erklärung mit Video (≤ 30 s) und auffälligem Hinweis in der App. |
| Vordergrunddienst Typ location (FOREGROUND_SERVICE, FOREGROUND_SERVICE_LOCATION) | ja | **Ja**, Erklärung „Vordergrunddienst-Typen“ unter App-Inhalte (mit Video), falls noch nicht erklärt. |
| USE_FULL_SCREEN_INTENT | ja, Wecker (#106) und Anrufbildschirm (#134) | **Optional.** Die Erklärung macht die Berechtigung nur automatisch erteilt. Erlaubt sind Wecker und Anrufe, beides trifft zu. |
| SCHEDULE_EXACT_ALARM | ja, Wecker (#106) | Nein. Eingeschränkt ist nur USE_EXACT_ALARM, das die App nicht nutzt. |
| READ_PHONE_STATE, CALL_PHONE | ja | Nein (keine Gruppe „Anrufliste“). |
| READ_CONTACTS, WRITE_CONTACTS | ja | Nein, heute. Ab 27.01.2027 kündigt Google Einschränkungen für breiten Kontaktzugriff an (siehe Abschnitt 5). |
| READ_CALENDAR, RECORD_AUDIO, POST_NOTIFICATIONS, Standort im Vordergrund, BLUETOOTH_CONNECT | ja | Nein. |
| Benachrichtigungszugriff (NotificationListenerService) | ja (#65, #116) | Keine eigene Erklärung in den Richtlinien gefunden. Der Nutzer gibt den Zugriff in den Systemeinstellungen frei. |
| ROLE_CALL_SCREENING (Anruf-Erkennung #69) | ja | Keine Erklärung nötig. |
| Startbildschirm-Rolle (Kiosk-Launcher, #30) | ja (Alias, standardmäßig aus) | Keine Erklärung nötig. |
| WRITE_CALL_LOG, PROCESS_OUTGOING_CALLS, ANSWER_PHONE_CALLS, QUERY_ALL_PACKAGES, USE_EXACT_ALARM, SYSTEM_ALERT_WINDOW, Bedienungshilfen-Dienst | **nein** | – |

**Neu durch Build 69 ist nur READ_CALL_LOG.** Ob SEND_SMS, Hintergrund-Standort und der Vordergrunddienst schon einmal erklärt wurden, lässt sich nur in der Play Console sehen (App-Inhalte → Berechtigungserklärung, Häkchen = bereits erklärt). Das habe ich nicht geprüft.

## 2. Was die App mit der Anrufliste macht (Grundlage für die Erklärung)

- Erinnerfant kann Standard-Telefon-App werden (ROLE_DIALER, Schalter **„Erinnerfant als Telefon-App verwenden“** unter Einstellungen → Sicherheit & Gerät → App fixieren, im Einrichtungsassistenten und über den Hinweis auf der Telefonseite). Im Kiosk-Modus ist die Rolle Pflicht.
- Als Standard-Telefon-App zeigt Erinnerfant eingehende und laufende Anrufe im eigenen großen Anrufbildschirm (ErinnerfantInCallService + InCallActivity, #134), auch über dem Sperrbildschirm und bei fixierter App.
- AndroidCallLogSource liest CallLog.Calls (Nummer, gespeicherter Name, Dauer, Art, Zeitpunkt) **nur**, wenn RoleManager.IsRoleHeld(ROLE_DIALER) gilt und READ_CALL_LOG erteilt ist. Das wird vor jeder Abfrage geprüft. Ohne Rolle wird das Protokoll nie gelesen, und die App fällt auf die bisherige Anruf-Erkennung zurück (Anruf-Filter + Telefonstatus).
- Die Rolle wird zuerst angefragt, erst danach READ_CALL_LOG: im Einrichtungsassistenten (SetupViewModel.EnsureDialerRoleIfRequestedAsync) und in den Kiosk-Einstellungen (KioskSettingsViewModel.ChangeDefaultDialerAsync).
- CallLogService.SyncCallHistoryAsync übernimmt bis zu 200 Einträge rückwirkend ohne Duplikate in die lokale SQLite-Datenbank (erinnerfant.db3, Tabelle der Anrufe). Genutzt werden sie für das Tagebuch (Filter „Telefonate“), den Hinweis auf verpasste Anrufe auf der Startseite und Erinnerungen zu Kontakten.
- Die Anrufdaten werden nicht an einen Server geschickt. Es gibt derzeit kein Backend (Hilfe-Push und KI-Backend sind nicht konfiguriert). Die Sicherungsregeln nehmen nur Einstellungen (sharedpref) auf, nicht die Datenbank.
- Die App schreibt oder löscht nichts in der Anrufliste (WRITE_CALL_LOG fehlt).

## 3. Entwürfe für die Erklärungen

Die Formularfelder in der Play Console können anders heißen. Die Texte sind zum Übernehmen oder Kürzen gedacht. Englische Fachbegriffe stehen in Klammern, falls das Formular auf Englisch ist.

### 3.1 READ_CALL_LOG (neu, #132)

**Kernfunktion der App (core functionality)**
> Erinnerfant ist ein digitaler Begleiter für ältere Menschen. Es kann die Standard-Telefon-App des Geräts sein: Anrufe werden dann im eigenen, großen und gut lesbaren Anrufbildschirm angenommen und geführt, auch über dem Sperrbildschirm und wenn die App als Startbildschirm fixiert ist (Kiosk-Modus). Erinnerfant führt außerdem ein Tagebuch, in dem Telefonate mit Angehörigen und Betreuern als Gedächtnisstütze festgehalten werden.

**Warum die Berechtigung gebraucht wird**
> Als Standard-Telefon-App zeigt Erinnerfant die vollständige Anrufliste im Tagebuch, weist auf der Startseite auf verpasste Anrufe hin und erinnert daran, wann zuletzt mit einem Kontakt telefoniert wurde. Ältere Menschen vergessen sonst oft, wer angerufen hat oder ob sie zurückrufen wollten. Dafür liest die App das Anrufprotokoll des Geräts (Nummer, Name, Zeitpunkt, Dauer, Richtung), auch rückwirkend, damit die Liste von Anfang an vollständig ist.

**Zulässige Nutzung / Ausnahme (permitted use)**
> Standard-Telefon-App (Default Phone handler). Erinnerfant ist nur dann Standard-Telefon-App, wenn der Nutzer oder Betreuer das ausdrücklich bestätigt. Die App fragt READ_CALL_LOG erst an, nachdem sie die Rolle ROLE_DIALER erhalten hat. Ist sie nicht mehr Standard-Telefon-App, liest sie das Anrufprotokoll nicht mehr und nutzt stattdessen die Anruf-Erkennung über den Anruf-Filter und den Telefonstatus.

**Verwendung der Daten**
> Die Anrufdaten werden nur auf dem Gerät in der lokalen Datenbank gespeichert und nur für die genannten Funktionen in der App verwendet. Sie werden nicht an Server übertragen, nicht geteilt, nicht verkauft und nicht für Werbung genutzt.

**Hinweise für die Prüfung (instructions for app review)**
> Die Telefon-App-Rolle wird unter „Einstellungen → Sicherheit & Gerät → App fixieren → Erinnerfant als Telefon-App verwenden“ eingeschaltet (Einstellungen sind mit einer Betreuer-PIN geschützt, siehe Zugangsdaten) oder auf der Seite „Telefon“ über „Als Standard festlegen“. Danach fragt Android nach der Anrufliste. Die übernommenen Anrufe stehen im „Tagebuch“ unter dem Filter „Telefonate“.

**Zugang zu geschützten Inhalten**
> Die App braucht kein Konto. Die Betreuer-Einstellungen sind mit einer PIN geschützt, die beim Einrichten selbst festgelegt wird. [Hier ggf. eine Test-PIN oder den Hinweis eintragen, dass der Prüfer die PIN im Assistenten selbst setzt – Martin entscheidet.]

### 3.2 SEND_SMS (Notfall-SMS, #33/#51)

**Funktion**
> Mit dem Hilfe-Knopf „Hilfe rufen“ auf der Startseite kann ein älterer Mensch im Notfall, zum Beispiel wenn er sich verlaufen hat, Hilfe holen.

**Warum die Berechtigung gebraucht wird**
> Nach dem Tippen auf „Hilfe rufen“ (mit 5 Sekunden zum Abbrechen) schickt Erinnerfant dem ersten eingetragenen Notfallkontakt eine SMS, auf Wunsch mit einem Google-Maps-Link zum aktuellen Standort. Die SMS geht direkt über das Mobilfunknetz, auch wenn kein Internet da ist.

**Zulässige Ausnahme**
> Notfall- und Sicherheitswarnungen per SMS (Physical safety/emergency alerts to send SMS). Erinnerfant ist keine SMS-App und liest keine SMS.

**Verwendung der Daten**
> SEND_SMS wird nur zum Senden dieser einen Hilfe-SMS an die vom Betreuer eingetragene Nummer verwendet. Die SMS enthält nur einen kurzen Hilfetext und gegebenenfalls den Standort.

### 3.3 ACCESS_BACKGROUND_LOCATION (Orte und Wege, #14)

**Funktion**
> Erinnerfant erkennt automatisch Orte, an denen sich der Nutzer häufig aufhält, und Wege (zu Fuß, im Auto), und trägt sie als Gedächtnisstütze ins Tagebuch ein („Wo war ich heute?“).

**Warum im Hintergrund**
> Orte und Wege entstehen gerade dann, wenn die App nicht geöffnet ist, also unterwegs. Ohne Standort im Hintergrund fehlen diese Einträge im Tagebuch.

**Verwendung der Daten**
> Die Standortdaten bleiben auf dem Gerät. Rohdaten werden nach 12, 24 (Standard) oder 36 Monaten gelöscht. Keine Weitergabe, keine Werbung.

**Video (Google empfiehlt ≤ 30 s):** Funktion einschalten, den auffälligen Hinweis in der App zeigen, die Laufzeitabfrage und „Immer zulassen“ zeigen, danach das Ergebnis im Tagebuch.

### 3.4 Vordergrunddienst Typ location

- **Funktion:** Hält die Standorterfassung für die Orts- und Wegeerkennung am Laufen, während die App nicht sichtbar ist. Eine dauerhafte Benachrichtigung zeigt das an.
- **Wenn das System die Aufgabe verzögert:** Orte und Wege werden später erkannt, einzelne Aufenthalte können fehlen.
- **Wenn das System die Aufgabe unterbricht:** Die Erfassung wird fortgesetzt, sobald der Dienst neu startet. Kurze Lücken sind möglich.
- **Anwendungsfall:** Hintergrund-Standortaktualisierungen (Background Location Updates).
- **Video:** Einschalten der Ortserkennung in der App und die dauerhafte Benachrichtigung zeigen.

### 3.5 USE_FULL_SCREEN_INTENT (optional)

> Erinnerfant hat einen eigenen Wecker, der zur eingestellten Minute über dem Sperrbildschirm klingelt, und zeigt als Standard-Telefon-App eingehende Anrufe im Vollbild über dem Sperrbildschirm an. Beides sind zulässige Kernfunktionen (Wecker stellen, Anrufe empfangen).

Ohne Erklärung funktioniert der Vollbild-Wecker trotzdem, wenn der Nutzer die Berechtigung auf Android 14+ selbst freigibt.

## 4. Demo-Video für READ_CALL_LOG (ca. 45–60 s)

Aufnahme: Bildschirmaufnahme auf dem S22 Ultra, Hochformat, Build 69. Vorher mit einem zweiten Telefon ein paar Testanrufe machen (eingehend, ausgehend, einer verpasst), damit die Anrufliste Einträge hat. Keine echten Nummern oder Namen von Angehörigen zeigen, sonst unkenntlich machen. Erinnerfant ist zu Beginn **nicht** die Standard-Telefon-App.

| Zeit | Bild | Text / Hinweis (optional als Untertitel) |
| --- | --- | --- |
| 0–5 s | Startseite von Erinnerfant | „Erinnerfant – digitaler Begleiter im Alter, mit eigener Telefon-App.“ |
| 5–12 s | Unten auf **Telefon** tippen. Der Hinweis „Erinnerfant ist nicht die Standard-Telefon-App“ ist zu sehen. | „Solange Erinnerfant nicht die Standard-Telefon-App ist, liest es die Anrufliste nicht.“ |
| 12–22 s | **Als Standard festlegen** tippen. Der Android-Dialog „Erinnerfant als Standard-Telefon-App festlegen?“ erscheint, **Als Standard festlegen** bestätigen. | „Der Nutzer oder Betreuer macht Erinnerfant ausdrücklich zur Standard-Telefon-App.“ |
| 22–30 s | Direkt danach erscheint die Android-Abfrage zur Anrufliste, **Zulassen** tippen. | „Erst jetzt, nach der Rolle, fragt Erinnerfant nach der Anrufliste.“ |
| 30–40 s | Auf **Telefon** eine Nummer wählen, anrufen, der eigene Anrufbildschirm mit **Auflegen** ist zu sehen. Danach vom zweiten Telefon anrufen und mit **Annehmen** annehmen. | „Anrufe laufen im großen Anrufbildschirm von Erinnerfant.“ |
| 40–52 s | Zurück zur Startseite, **Tagebuch** öffnen, Filter **Telefonate** wählen. Die übernommenen Anrufe mit Name, Zeit und Dauer sind zu sehen. Wenn vorhanden, den Hinweis auf verpasste Anrufe auf der Startseite zeigen. | „Die Anrufliste steht im Tagebuch und erinnert an verpasste Anrufe. Alles bleibt auf dem Gerät.“ |
| 52–60 s | Optional: Einstellungen → Sicherheit & Gerät → Berechtigungen, Zeilen „Standard-Telefon-App“ und „Anrufprotokoll lesen“ mit Status. | „Rolle und Berechtigung sind in der Berechtigungsübersicht sichtbar.“ |

Das Video muss als Link hochgeladen werden (YouTube, nicht gelistet, wird bevorzugt, oder Cloud-Speicher mit MP4). Den Link trägst du im Formular ein.

## 5. Hinweise und offene Punkte

1. **Berechtigungsübersicht – behoben (#148):** Früher konnte die Zeile „Anrufprotokoll lesen“ in „Einstellungen → Sicherheit & Gerät → Berechtigungen“ `READ_CALL_LOG` auch dann anfragen, wenn Erinnerfant **nicht** Standard-Telefon-App ist. Jetzt prüft die Anfrage selbst (`AndroidCallLogSource.RequestPermissionAsync`), ob `ROLE_DIALER` gehalten wird, und zeigt sonst keinen Dialog. Ohne Rolle zeigt die Zeile den Hinweis „Erst Erinnerfant als Telefon-App festlegen“, und ihre Aktion **Als Standard festlegen** fragt zuerst die Telefon-App-Rolle an. Nur wenn die Rolle danach gehalten wird, folgt die Abfrage der Anrufliste.
2. **SEND_SMS, Hintergrund-Standort, Vordergrunddienst:** Falls diese schon in einem früheren Upload des geschlossenen Tests erklärt und genehmigt wurden, erscheinen sie im Formular mit Häkchen. Sonst müssen die Entwürfe aus 3.2–3.4 mit ausgefüllt werden, und für den Hintergrund-Standort braucht es ein eigenes kurzes Video.
3. **Store-Beschreibung:** Google verlangt, dass die Kernfunktionen, für die eingeschränkte Berechtigungen genutzt werden, in der Store-Beschreibung deutlich genannt werden. Die Telefon-App und das Tagebuch mit Anrufen sollten dort vorkommen. Die Beschreibung selbst habe ich nicht geändert.
4. **Prüfdauer:** Nach dem Einreichen kann die Prüfung laut Google mehrere Wochen dauern. Bis dahin bleibt das Release „ausstehend“.
5. **Angekündigte Änderungen ab 27.01.2027:** Google kündigt Einschränkungen für breiten Kontaktzugriff an (Kontaktauswahl statt READ_CONTACTS). Für Apps mit Ziel-API 37+ soll außerdem ACCESS_FINE_LOCATION eine Erklärung brauchen. Für Build 69 (Ziel-API 36) gilt das noch nicht, für spätere Uploads sollte man es im Blick behalten.
6. **Änderung der Nutzung:** Ändert sich später, wofür die Anrufliste oder SMS genutzt wird, muss die Erklärung erneut eingereicht werden.

## Quellen (Google Play Console-Hilfe, abgerufen am 18.12.2026)

- Use of SMS or Call Log permission groups: https://support.google.com/googleplay/android-developer/answer/9047303
- Permissions and APIs that Access Sensitive Information (SMS/Anrufliste, Standort, App-Sichtbarkeit, genaue Wecker, Vollbild-Intent): https://support.google.com/googleplay/android-developer/answer/13161072
- Declare permissions for your app (Ablauf des Formulars, Video, Prüfdauer): https://support.google.com/googleplay/android-developer/answer/9214102
- Understanding location in the background permissions: https://support.google.com/googleplay/android-developer/answer/9799150
- Understanding foreground service and full-screen intent requirements: https://support.google.com/googleplay/android-developer/answer/13392821
