# Implementierte Features

> Historie aller abgeschlossenen Tasks. Quelle der offenen Arbeit: [`plan.md`](./plan.md).
> **Regel W2:** Jeder Eintrag enthält Datum · Task-ID · Titel · geänderte Dateien · Verifikation · Entscheidungen & Gotchas.

**Legende:** ✅ verifiziert (Build + Test grün) · 🧪 nur manuell geprüft · ⚠️ mit offenen Nacharbeiten

---

## Übersicht

| Datum | ID | Titel | Status |
|-------|----|-------|--------|
| 2026-11-29 | BUG-DI-SUBAGENT | Startblocker: `ISemanticKernelService` ↔ `ISubagentService` bildeten einen Zyklus, den MS DI still blockiert – Auflösung jetzt über `Func<ISemanticKernelService>`, abgesichert durch `CoreServiceGraphTests` | ✅ |
| 2026-11-29 | UPDATE-GH-RELEASE | Updater liest GitHub-Releases (`GithubSource`) statt des nicht erreichbaren Forgejo-Feeds; Repository ist die einzige Quelle für Pakete und Notizen | ✅ |
| 2026-11-29 | PA.1 | Beitrags-Vertrag für Plugin-Agenten: `IPluginAgentProvider` mit Definition, Kontext, Funktionsrolle und Datenabruf-Typen – ohne UI-, Kernel- oder Host-Typen | ✅ |
| 2026-11-29 | 8.1 | Workflows: Agenten als Pipeline A → B → C, jeder Schritt bekommt das Ergebnis des vorherigen, Verwaltung und Lauf auf einer eigenen Seite | ✅ |
| 2026-11-29 | SA.4 | Agent-Editor: Subagenten freigeben (Mehrfachauswahl), Grenzen für Tiefe/Läufe/Timeout setzen, lokalisierte Validierung; ohne Freigabe sieht das Modell die Delegations-Werkzeuge nicht | ✅ |
| 2026-11-29 | 8.4 | Lokales RAG: Wissensbasis indexiert Textordner im Prozess (Chunking, Embeddings über den aktiven Provider, Kosinus-Suche) mit Werkzeug `Knowledge` und Verwaltung in den Einstellungen | ✅ |
| 2026-11-29 | UPDATE-RELEASE-NOTES | Release-Notizen des passenden GitHub-Releases vor der Installation im Update-Dialog anzeigen | ✅ |
| 2026-11-29 | SA.3 | Lokalisierte Subagenten-Blöcke in der Chat-Aktivitätsfolge mit Status, Dauer, verschachtelten Werkzeugen und Markdown-Ergebnis | ✅ |
| 2026-11-29 | SA.2 | Persistenz und Live-Modell der Subagenten-Läufe pro Chatnachricht, inklusive Wiederherstellung und stabiler Parent-/Run-IDs | ✅ |
| 2026-11-29 | DOTNET-11 | Upgrade auf .NET 11: alle Projekte/Plugins/Tests auf net11.0, Windows-App auf net11.0-windows, SDK 11.0.100, Preview-Sprachfeatures und Pkcs 11.0.0 | ✅ |
| 2026-11-29 | SA.1 | Delegations-Vertrag und Ausführung: Kernel-Plugin `SubAgent`, erlaubte Agenten, Tiefe/Budget/Timeout und Live-Laufupdates in Core | ✅ |
| 2026-11-29 | 4.9 | Selbstkonfiguration: Agent ändert seine Konfiguration nur nach bestätigtem PleasantUI-Dialog über das Kernel-Plugin `AgentConfig`, inklusive Feld-Registry, Validierung und Sitzungsprotokoll | ✅ |
| 2026-11-12 | 8.6 | Token- & Kosten-Dashboard: eigene Seite zeigt Anfragen, Tokens (Prompt/Antwort) und geschätzte Kosten je Zeitraum (heute, Woche, Monat, gesamt) – gesamt sowie aufgeteilt nach Agent und Modell mit Balken relativ zur größten Zeile; Anfragen ohne bekannten Preis bleiben als unbekannt (`*`) sichtbar, lokale Modelle als „keine Kostenangabe" | ✅ |
| 2026-11-12 | MP.12 | Kostenbericht: jede Anfrage landet in einem Nutzungsprotokoll (`usage-log.json`), das eingebaute Plugin `CostReport` beantwortet „was habe ich verbraucht" als Markdown- oder CSV-Bericht – je Zeitraum, Agent und Modell, mit Requests und Tokens; lokale Modelle erscheinen als „lokal (keine Kostenangabe)", fehlende Preise als unbekannt statt 0 | ✅ |
| 2026-11-12 | 5.6 | Tool Execution Inspector (DevTools): eigene Seite zeigt jeden Werkzeugaufruf mit rohem Argument-JSON, Ergebnis, Dauer, Status und Sitzung, filterbar und auf Fehlschläge einschränkbar | ✅ |
| 2026-11-10 | PLUGIN-PROGRAM-CONTROL | Eingebautes Plugin `ProgramControl`: `open_program` startet ein Programm über die Shell, `write_text_to_program` tippt Text per simulierten Tastatureingaben in ein Fenster; dafür das neue Recht `Input` | ✅ |
| 2026-11-11 | QR-CODES | QR-Codes in gesendeten Bildern werden automatisch erkannt und dem Modell beschrieben; zusätzlich liest das neue Werkzeug `read_qr_code` (Plugin `QrCode`) ein Bild aus dem Arbeitsbereich oder dem Anhang-Ordner und gibt den Inhalt typisiert aus (Link, WLAN, Kontakt, E-Mail, Telefon, SMS, Position, Zwei-Faktor-Code) | ✅ |
| 2026-11-11 | TELEGRAM-FILES | Dateien per Telegram an den Agent senden: Textdokumente (txt, md, csv, json, Quellcode) werden gelesen, gekürzt und als Anhang an das Modell gegeben, alles andere wird mit lokalisiertem Hinweis abgelehnt | ✅ |
| 2026-11-11 | 7.6 | Optionale Code-Signierung im Release-Pfad: das Pack-Skript und der Release-Workflow können signieren, wenn ein Zertifikat oder ein Signatur-Befehl hinterlegt ist – ohne Signier-Secrets bleibt der Release unverändert unsigniert | ✅ |
| 2026-11-11 | 5.16 | Slash-Commands im Chat: `/` öffnet eine gefilterte Vorschlagsliste (Pfeiltasten/Tab/Escape/Enter), `/compact` fasst den Verlauf per LLM zusammen, `/new`, `/clear`, `/model`, `/agent`, `/help`; unbekannte Befehle werden nie gesendet | ✅ |
| 2026-11-08 | UX-INPUT-MULTILINE | Das Eingabefeld im Chat ist mehrzeilig: es wächst mit dem Text (bis 160 px, danach scrollt es), Enter sendet, Shift+Enter fügt einen Zeilenumbruch ein | ✅ |
| 2026-11-11 | 5.17 | Statusmeldungen beim Warten: nach ~600 ms erscheinen wechselnde, augenzwinkernde Zeilen in der Antwort-Blase, die mit dem ersten Text-Token verschwinden; bei laufendem Werkzeug neutrale Formulierung, bei aktivem Reasoning bleibt „Denkt nach …" führend | ✅ |
| 2026-11-11 | TS.1 / TS.2 | Sprachausgabe: Antworten vorlesen – Lautsprecher-Knopf je Nachricht, Stimme/Geschwindigkeit/Lautstärke in den Einstellungen, optionales Auto-Vorlesen | ✅ |
| 2026-11-11 | 5.15 | Nachrichten-Warteschlange: eine während der Antwort abgeschickte Nachricht wartet sichtbar unter dem Eingabefeld (Chips mit Position, Verschieben, Entfernen), wird danach automatisch gesendet und überlebt Sitzungswechsel und *Stop* | ✅ |
| 2026-11-11 | CARD-COPY-JSON | Unter jeder Adaptive Card kopiert ein Knopf das Karten-JSON in die Zwischenablage | ✅ |
| 2026-11-11 | FIX-CHAT-PICKERS | Die Auswahlfelder *Reasoning effort* und *Tool calls* über dem Eingabefeld sind ab dem Start gefüllt – sie wurden bisher erst nach einem Sprachwechsel befüllt | ✅ |
| 2026-11-11 | 5.10 | Adaptive Cards: tolerante Erkennung – `"type": "card"`/`"adaptivecard"`, erfundene oder fehlende `$schema`, fehlende `version` und Karten ohne Fence im Fließtext werden jetzt gerendert statt als JSON-Codeblock zu erscheinen | ✅ |
| 2026-11-11 | 5.4 | Tool-Ausführungs-Logs: jede Werkzeugausführung erscheint als einklappbares Akkordeon in der Chat-Blase (Funktion, Parameter, Ergebnis, Dauer, Status) und überlebt einen Neustart | ✅ |
| 2026-11-11 | 5.13 | Anhänge im Chat: Knopf und Drag & Drop hängen Bilder und Textdateien an, Chips lassen sich entfernen, nur Modelle mit Bildverständnis bekommen den Knopf | ✅ |
| 2026-11-11 | 5.14 | Bilder einfügen (Strg+V, Dateiauswahl, Drag & Drop) und als Vorschaubild in der Chat-Blase rendern, per Klick vergrößerbar | ✅ |
| 2026-11-11 | PLUGIN-OCR | Eingebautes Plugin `Ocr`: `read_image_text` liest Text aus Bildern, `read_screen_text` aus dem aktiven oder einem gesuchten Fenster; ohne Vision-Modell wird ein gesendetes Bild automatisch per OCR beschrieben, optional immer (Einstellung) | ✅ |
| 2026-11-11 | PLUGIN-ARCHIVE | Eingebautes Plugin `Archive`: `list_archive`/`read_archive_entry` für zip, tar, tar.gz und tgz, rein lesend mit Größen- und Eintragsdeckel | ✅ |
| 2026-11-11 | PLUGIN-ENVIRONMENT | Eingebautes Plugin `Environment`: `get_environment_variable`/`list_environment_variables`/`find_executable`, sensible Werte maskiert | ✅ |
| 2026-11-11 | PLUGIN-FILEIO-METADATA | `FileIO` kennt jetzt `get_file_info`, `get_file_hash` (md5/sha1/sha256) und `diff_files` – Metadaten und Vergleiche ohne Volltext zu lesen | ✅ |
| 2026-11-11 | PLUGIN-GREP | Eingebautes Plugin `Grep`: `grep_search`/`grep_list_files`/`grep_count` durchsuchen den Arbeitsbereich rein lesend nach Text oder Regex (Literal-, Ganzwort-, Groß-/Kleinschreibungs-Option, Glob, Kontextzeilen, Build-Ordner und Binärdateien übersprungen) | ✅ |
| 2026-11-11 | PLUGIN-INSTALLED-PROGRAMS | Eingebautes Plugin `InstalledPrograms`: `list_installed_programs` liest die Windows-Deinstallations-Keys, rein lesend, ohne Rückfrage nutzbar | ✅ |
| 2026-11-11 | PLUGIN-INSTALLED-PROGRAMS-SEARCH | `list_installed_programs` kann mehrere Suchwörter (beliebige Reihenfolge) und schlägt bei Teiltreffern ähnliche Programmnamen vor | ✅ |
| 2026-11-08 | SETTINGS-TOOL-GROUPS | Die Werkzeugliste ist nach Plugins gruppiert und startet eingeklappt | ✅ |
| 2026-11-11 | SETTINGS-TOOL-PAGE | Werkzeuge & Freigaben sind ein eigener Unterpunkt der Einstellungen; Lesezugriffe erlaubt der Host standardmäßig ohne Rückfrage | ✅ |
| 2026-11-11 | SETTINGS-TOOL-CATALOG | Die Einstellungen listen alle registrierten Werkzeuge mit Schalter auf – dauerhaft erlauben ohne Namen zu tippen | ✅ |
| 2026-11-11 | TELEGRAM-APPROVAL-NODONE | Die Freigabenachricht im Telegram-Chat zeigt die getroffene Entscheidung statt eines nichtssagenden „Erledigt.“ | ✅ |
| 2026-11-11 | TELEGRAM-APPROVAL-ALWAYS | Auch im Telegram-Chat lässt sich ein Werkzeug dauerhaft erlauben (vierter Knopf), die Bestätigung weist auf das Entziehen in den Einstellungen hin | ✅ |
| 2026-11-11 | TOOL-APPROVAL-GLOBAL | Werkzeug-Freigaben gehen dauerhaft: „Immer erlauben" im Dialog, Verwaltung in den Einstellungen, überstimmt jede Freigabestufe und überlebt Neustarts | ✅ |
| 2026-11-11 | FIX-AUTOPILOT-IMG | Screenshots werden auch im Autopilot aufgenommen und gehen an den Benutzer (das Modell erhält nur einen Satz) – Bilder kommen wieder im Chat an | ✅ |
| 2026-11-11 | TEXT-TOOLCALL | Werkzeugaufrufe, die das Modell nur als Text schreibt, werden erkannt und wirklich ausgeführt statt als JSON in der Chat-Blase zu landen | ✅ |
| 2026-11-11 | IMG-NOVISION | Bilder gehen auch ohne Vision-Modell an den Benutzer: Werkzeuge können Bilder direkt in den Sink legen, `send_image` verschickt Dateien, der Screenshot-Guard verweigert nicht mehr | ✅ |
| 2026-11-11 | FIX-VISIONGATE | Bilder aus dem Chat gehen jetzt an das Modell, das wirklich antwortet – Vision-Prüfung folgt dem Agent-/Sitzungs-Modell statt nur dem Profil | ✅ |
| 2026-11-11 | TOOL-IMG | Bilder aus Werkzeug-Ergebnissen erreichen den Benutzer: Screenshot als Bild in der Chat-Blase und als Foto im Telegram-Chat | ✅ |
| 2026-11-11 | PLUGIN-DESC | Jedes eingebaute Plugin hat eine lokalisierte Beschreibung im Plugin-Manager | ✅ |
| 2026-11-11 | TD.1–TD.4 | Aufgabenübersicht im Chat: `TodoList` je Sitzung, Werkzeug `todo_write` (Plugin `Tasks`), einklappbare Karte über dem Eingabefeld, Systemprompt-Hinweis | ✅ |
| 2026-11-11 | MP.10 | Token-Zahlen pro Antwort und je Sitzung inklusive geschätzter Kosten, Preise pro 1 Mio. Tokens in der Modellliste | ✅ |
| 2026-11-11 | TR-Lifecycle-Silent | Start- und Beenden-Trigger melden ihr Ergebnis nicht mehr (weder Benachrichtigung noch Kanal-Zustellung), Bestätigungsoptionen im Editor entfallen für diese Arten | ✅ |
| 2026-11-11 | UI-Nav-PluginPages | Plugin-Seiten hängen jetzt als Unterpunkte unter *Einstellungen* statt auf oberster Ebene | ✅ |
| 2026-11-11 | UI-Nav-PluginManager | Der Eintrag *Plugins* (Plugin-Manager) ist ebenfalls ein Unterpunkt von *Einstellungen* | ✅ |
| 2026-11-11 | PB.5 | Doku & manuelle Verifikation der Beispiel-Plugins (SKILL-Abschnitt „eigenes Plugin schreiben“) | ✅ |
| 2026-11-11 | PB.4 | Beispiel-Plugin „Notizen“: UI-Seite + `list_notes`/`add_note`/`delete_note`, `FileSystem`-Freigabe erzwungen | ✅ |
| 2026-11-11 | PB.3 | Beispiel-Plugin „Rechner“: `calculate` plus eigene Navigationsseite mit Ausdrucksauswertung | ✅ |
| 2026-11-11 | PB.2 | Beispiel-Plugin „Uhrzeit“: `get_current_time`/`get_current_date`/`get_current_weekday`, rechtefrei | ✅ |
| 2026-11-11 | PB.1 | Grundgerüst `src/Plugins/`: gemeinsame Build-Einstellungen, Deploy-Target in den Plugin-Ordner, NuGet-Paket pro Plugin, Solution-Einträge | ✅ |
| 2026-11-11 | BP.8 | Doku & Entscheidungshilfe für die neuen Built-ins: `implemented.md`-Einträge und `SKILL.md`-Abschnitt „welches Plugin wofür, welche Tokens“ | ✅ |
| 2026-11-11 | BP.7 | Eingebautes Plugin `Notes` (`remember`/`recall`) auf `notes.json`, atomar geschrieben, user-weit statt sitzungsgebunden | ✅ |
| 2026-11-11 | BP.6 | Eingebautes Plugin `Processes`: `list_processes`/`get_process_info`, rein lesend, Rechte `Processes` | ✅ |
| 2026-11-11 | BP.5 | Eingebautes Plugin `WindowContext`: aktives Fenster, Fenstertext, Screenshot (Win32, Vision- und Freigabe-Guard, Skalierung auf 1600 px) | ✅ |
| 2026-11-11 | BP.4 | Eingebautes Plugin `Git` (read-only): `git_status`, `git_diff`, `git_log`, `git_show` mit Timeout und Zeichen-/Zeilenkappung | ✅ |
| 2026-11-11 | BP.3 | `FileIO` erweitert: `search_files` (Regex, Glob, Limits) und `read_file_range` gegen Datei-Raten | ✅ |
| 2026-11-11 | BP.2 | Eingebautes Plugin `Clipboard`: `read_clipboard`/`write_clipboard` über `IClipboardReader`/`IClipboardWriter`, UI-Thread-Marshalling | ✅ |
| 2026-11-11 | BP.1 | Rechte-Modell um `Clipboard`, `Screen`, `Processes` erweitert (Werte 16/32/64, da 8 bereits `Scheduling` ist) | ✅ |
| 2026-11-11 | BUG-DialogCancel | „Abbrechen“ im Automations-Dialog schloss nichts und warf eine Thread-`InvalidOperationException`: expliziter `Click`-Handler + Schließen über den Dispatcher, `ConfigureAwait(false)` vor UI-Updates entfernt | ✅ |
| 2026-11-11 | TR-EditorDialog | Automations-Seite nur noch Liste: „+“-Button öffnet den Editor als PleasantUI-`ContentDialog` (Anlegen und Bearbeiten) | ✅ |
| 2026-11-11 | BUG-TriggerThread | Start-`InvalidOperationException` (`The calling thread cannot access this object…`): Automationen und der Verfügbarkeits-Check aktualisieren ihre gebundenen Sammlungen jetzt über den Dispatcher | ✅ |
| 2026-11-11 | TR-Tray-Delivery | Tray-Eintrag *Automationen*, Trigger-Ergebnisse gehen als reiner Modelltext raus, neue Zustelloption „An alle freigegebenen Chats“ (`telegram:*`) | ✅ |
| 2026-11-11 | TR-Shutdown | Neue Auslöseart *Beim Beenden*: aktivierte Shutdown-Trigger laufen einmal beim Herunterfahren, mit begrenztem Zeitbudget | ✅ |
| 2026-11-11 | TG-Typing-Proactive | Schreibt das Modell von sich aus in einen Telegram-Chat (Plugin oder Trigger-Ergebnis), steht vorher der Status „tippt …" | ✅ |
| 2026-11-11 | BUG-ChatScroll | Eine geöffnete Sitzung startet jetzt immer bei der neuesten Nachricht – Wachstum des Inhalts hebt das „am Ende folgen"-Flag nicht mehr auf | ✅ |
| 2026-11-10 | TR-Delivery | Trigger-Ergebnisse lassen sich zusätzlich an einen freigegebenen Telegram-Chat zustellen – ohne dass Core die Telegram-Welt kennt | ✅ |
| 2026-11-08 | TG-Send-Direct | `send_telegram_message` funktioniert jetzt auch aus dem Desktop-Chat: der Agent nennt einen freigegebenen Chat (Name oder Id), die Allow-List bleibt die Grenze | ✅ |
| 2026-11-10 | TG-Model-Click | Der Klick auf einen Modell-Knopf im Telegram-Chat wechselt jetzt wirklich das Modell und meldet sich sichtbar zurück (Toast + umgeschriebene Liste ohne Tasten + Antwortnachricht) | ✅ |
| 2026-11-10 | BUG-AVLN5001 | `NotificationHostWindow` nutzt `WindowDecorations` statt des in Avalonia 12 veralteten `SystemDecorations` – Warnung AVLN5001 weg | ✅ |
| 2026-11-09 | UI-Nav | Telegram-Seite hängt jetzt als Unterpunkt unter *Einstellungen*; der Eintrag *Einstellungen* ist ein reiner Container mit den Kindern *Allgemein* und *Telegram* | ✅ |
| 2026-11-09 | BUG-Start | Startblocker behoben: zirkuläre DI-Abhängigkeit `ISemanticKernelService` ↔ `ITriggerRunner` ließ die App ohne Fenster hängen | ✅ |
| 2026-11-09 | TG.1–TG.7 | Telegram-Bot: Long-Polling-API, Chat-Brücke mit Befehlen und Streaming, Werkzeug-Freigabe im Chat, Sprache ein/aus, Bild-Anhänge mit Vision-Gate, Einstellungsseite und Kanal-Hinweis im Systemprompt | ✅ |
| 2026-11-09 | TG-Discovery | Telegram-Kanal startet auch mit leerer Allow-List (Discovery-Modus); jeder fremde Chat bekommt genau einmal seine eigene Chat-ID als Absage, damit die Freigabe ohne Fremdwerkzeug eingetragen werden kann | ✅ |
| 2026-11-09 | TG-Approval | Freigabe unbekannter Telegram-Chats per Desktop-Dialog statt Chat-ID-Absage; die Einstellungsseite listet freigegebene Chats mit Namen und Entzugs-Button statt eines ID-Textfelds | ✅ |
| 2026-11-09 | BUG-Thread | `The calling thread cannot access this object…` behoben: Dialog-Prompts lesen keine Avalonia-Properties mehr aus Hintergrundthreads, Abbrüche schließen den Dialog über den Dispatcher | ✅ |
| 2026-11-09 | TG-Approval-Shake | Die Nachricht, die die Chat-Freigabe auslöst, geht nicht mehr an das Modell – sie ist nur der Handshake für den Dialog | ✅ |
| 2026-11-09 | TG-Typing | Der Bot zeigt im Telegram-Chat dauerhaft „schreibt …“, solange das Modell arbeitet (auch während Reasoning, Werkzeugaufrufen und offenen Freigabedialogen) | ✅ |
| 2026-11-09 | TG-Modul | Der Telegram-Kanal liegt geschlossen in einem eigenen Modul (`src/Core/Telegram`, `AddTelegramModule()`), und der Agent kann per Kernel-Funktion `send_telegram_message` selbst in den laufenden Chat schreiben | ✅ |
| 2026-11-08 | TZ.1–TZ.4 | Zeitpläne in natürlicher Sprache: Parser, Baustein-Editor, Cron-Feld und eingebautes Plugin `Scheduling` | ✅ |
| 2026-11-08 | TN.3 | Benachrichtigungszentrum: Verlauf im Tray-Menü und als Seite | ✅ |
| 2026-11-08 | Global-Prompt | Eigene Anweisungen für alle Agenten: ein Freitextfeld in den Einstellungen, das jedem Agenten zusätzlich vor dessen eigenem Systemprompt mitgegeben wird (Antwortsprache, Stil, dauerhafte Vorgaben), inkl. „Vorlage einfügen" | ✅ |
| 2026-11-08 | TR.3 | Trigger-Verwaltung: Seite zum Anlegen, Bearbeiten, Aktivieren, Löschen und sofortigen Ausführen von Triggern mit Vorschau des nächsten Feuerns und Inline-Validierung | ✅ |
| 2026-11-08 | TR.2 | Trigger-Ausführung: Läufe gehen durch den normalen Chat-/Tool-Pfad, im Modus *Bestätigen* fragt vorher ein Toast, Ablehnung/Timeout wird als „übersprungen" protokolliert | ✅ |
| 2026-11-08 | TR.1 | Trigger-Modell + Scheduler: `AgentTrigger` in den Einstellungen, fällige Läufe per Cron, Start-Trigger einmalig, Überlappungsschutz, fehlerhafte Konfiguration als sichtbarer Lauf-Eintrag | ✅ |
| 2026-11-08 | TN.2 | Agent fragt per Toast: eingebautes Kernel-Plugin `Notify` mit `ask_user`/`notify_user`, Entscheidungen laufen über eine serialisierte Warteschlange und enden nach Timeout mit „keine Antwort" statt mit einer Ausnahme | ✅ |
| 2026-11-08 | TN.1 | Benachrichtigungsdienst: `IHostNotificationService` in Core, Avalonia-Umsetzung über `WindowNotificationManager` an einem eigenen, immer vorhandenen Host-Fenster, Fallback für Headless/Tests | ✅ |
| 2026-11-08 | 5.12 | Berechtigungsstufe für Tool-Aufrufe: Auswahl *Automatisch* / *Jedes Mal fragen* / *Einmal fragen* unter dem Chatfenster, Stufe gehört zur Sitzung und wird gespeichert; im manuellen Modus fragt ein lokalisierter Dialog mit Funktionsname und Parametern, eine Ablehnung geht als Fehlerergebnis an das Modell statt die Antwort abzubrechen | ✅ |
| 2026-11-08 | MP.11 | Reasoning-Stufe: `Default`/`Off`/`Low`/`Medium`/`High` pro Agent und pro Sitzung, Auswahl im Chat über der Eingabe und im Agent-Editor, lokalisierte Warnung wenn weder Modell noch Provider die Stufe kennen | ✅ |
| 2026-11-08 | 3.10 | Eigene Plugin-Berechtigungen: Pakete deklarieren über `IPluginCustomPermissions` eigene Fähigkeiten, der Nutzer gibt sie in einem `ContentDialog` frei oder entzieht sie; Rechte fremder Pakete werden verworfen | ✅ |
| 2026-11-08 | Model-Metadata | Modellauswahlen zeigen Kontextfenster ("128K") und Referenzpreis pro 1 Mio. Tokens ("$3.00 / $15.00"); die Angaben kommen aus einem lokal zwischengespeicherten models.dev-Snapshot, nicht mehr aus dem Modellnamen | ✅ |
| 2026-11-08 | Chat-Scroll | Schwebende Pfeil-Buttons im Chat springen an den Anfang bzw. ans Ende der Nachrichtenliste; die Auto-Scroll-Verfolgung pausiert, sobald man hochscrollt | ✅ |
| 2026-11-08 | 8.5 | Autostart: „Mit Windows starten“ (HKCU-Run-Eintrag) und „Minimiert starten“ (nur Infobereich, kein Hauptfenster) in den Einstellungen | ✅ |
| 2026-11-08 | 2.7 | MCP-Server-Seite: Server per Befehl (stdio) oder URL (SSE) hinzufügen, Werkzeuge werden beim Verbinden erkannt und als Semantic-Kernel-Plugin registriert | ✅ |
| 2026-11-07 | 5.11-Modellfähigkeiten | Modelle zeigen ihre Fähigkeiten (Vision, Reasoning, Tools) als Icons in beiden Modellauswahlen; der Denk-Block erscheint nur noch bei Modellen, die laut Katalog nachdenken können | ✅ |
| 2026-11-07 | 5.7-Hotkey | Globaler Hotkey `Alt+Space` blendet das Chat-Overlay ein und aus: eigener Nachrichten-Thread mit `RegisterHotKey`, Rücksprung auf den UI-Thread, fehlende Registrierung wird nur geloggt | ✅ |
| 2026-11-07 | 5.9-fix | Denk-Block klappt beim ersten Antwort-Fragment zu, ist auf 180 px begrenzt (scrollbar) und die Tipp-Animation sitzt jetzt in der Antwort-Bubble statt unter der Liste | ✅ |
| 2026-11-07 | Tray-Autonomie | Chat-Overlay und Tray-Icon überleben das Schließen des Hauptfensters: `ShutdownMode.OnExplicitShutdown`, Fenster-✕ legt die App in den Tray | ✅ |
| 2026-11-07 | 4.6 | Prompt-Optimierer als eingebaute Agent-Vorlage: Meta-Agent überarbeitet Prompts nach Best Practices (Rolle, Aufgabe, Format, Grenzen, Beispiele) mit Leitplanken gegen erfundene Anforderungen, `Temperature` 0.3 | ✅ |
| 2026-11-07 | 5.9 | Reasoning-Anzeige live und ausklappbar: SSE-Mitschnitt von `reasoning_content` am HTTP-Handler, getrennte Stream-Fragmente, Denk-Block mit Dauer in der Überschrift, eigenes Session-Feld | ✅ |
| 2026-11-07 | Tray-Agenten-2 | Tray-Agent öffnet eine **neue** Session und klappt die Session-Liste ein; Liste startet generell eingeklappt | ✅ |
| 2026-11-07 | Tray-Agenten | Tray-Untermenü „Agenten“: zeigt alle gespeicherten Agents und öffnet beim Klick das Chat-Overlay mit dem gewählten Agent | ✅ |
| 2026-11-07 | PC.5–PC.7 | Chat-Sessions in der UI: ein-/ausblendbare Session-Sidebar (umbenennen/löschen), Modellauswahl als Session-Override, Store-Tests | ✅ |
| 2026-11-07 | PC.1–PC.4 | Chat-Bubbles links/rechts mit zwei Kopier-Aktionen, Session-Modell + JSON-Persistenz, Session-Verwaltung im ViewModel | ✅ |
| 2026-11-07 | 5.8 | Adaptive Cards über das NuGet-Paket `Iciclecreek.AdaptiveCards.Rendering.Avalonia`: Ursache der leeren Karten war ein auf 11.1.1 festgenagelter `Avalonia.Markup.Xaml.Loader`, Eigenbau-Renderer gelöscht | ✅ |
| 2026-11-07 | 6.5 | Plugin-Konfiguration pro Paket: Einstellungs-Panel im Plugin-Manager mit granularen Freigabe-Checkboxen und einer host-verwalteten Schlüssel/Wert-Liste (`IPluginSettingsService`) | ✅ |
| 2026-11-07 | 8.5c-fix | Kartentexte waren unsichtbar: `Foreground = null` im `TextBlock`-Initializer hebelte die Vererbung aus (Text wurde vermessen, aber nicht gezeichnet) – Farb-Override jetzt nur noch bedingt | ✅ |
| 2026-11-07 | 8.5c | Adaptive Cards nativ gerendert: `Iciclecreek`-Renderer (Avalonia 11) entfernt, eigener `Controls.AdaptiveCardView` für Avalonia 12, dazu eine Drei-Punkte-Tipp-Animation während der LLM-Antwort | ✅ |
| 2026-11-07 | 8.5b | Eingebaute Agenten-Vorlagen: `BuiltInAgentCatalog` in Core (Schlüssel statt Texte), Auswahl im Agent-Editor legt eine editierbare Kopie an, Vorlagen „Lokaler Assistent“, „Karten-Assistent“ und neu „Markdown-Assistent“ | ✅ |
| 2026-11-07 | 8.5 | Adaptive Cards: `AdaptiveCardParser` erkennt `AdaptiveCard`-JSON in Assistenten-Antworten (Fence oder nacktes Objekt), `AdaptiveCardView` rendert sie im Chat, Beispiel-Agent `Karten-Assistent` liefert strukturierte Antworten | ✅ |
| 2026-11-07 | MP.9 | Lokale Provider automatisch erkennen: `ILocalProviderDiscoveryService` prüft LM Studio `:1234` und Ollama `:11434` parallel über den Modell-Katalog, Settings-UI bietet Treffer zum Übernehmen an | ✅ |
| 2026-11-07 | MP.6 | Settings-UI für Provider: Anbieterauswahl, Endpoint, Modell (mit Dropdown aus `IModelCatalogService`), API-Key (nur zur Laufzeit) und Verbindungstest mit Inline-Ergebnis | ✅ |
| 2026-11-07 | MP.5 | Modell-Katalog: `IModelCatalogService` liest `GET {endpoint}/models` tolerant für LM Studio, Ollama und OpenRouter, inkl. Token-Preisen (nur OpenRouter publiziert sie) | ✅ |
| 2026-11-07 | MP.1–MP.3 | Modell-Provider als Profile: `ModelProviderKind`/`ModelProviderProfile`/`ModelProviderDefaults` + `IModelProviderCatalog`, `AppSettings` migriert das flache Tripel verlustfrei, `SemanticKernelService` baut den Kernel aus dem aktiven Profil inkl. Provider-Header | ✅ |
| 2026-11-07 | MP.4 | API-Key-Verschlüsselung (DPAPI) – **auf Wunsch übersprungen und zurückgestellt**; Keys bleiben unpersistiert, `ApiKeyProtected` wartet auf einen späteren Task | ⏭ |
| 2026-11-07 | 7.5 | Auto-Update-Check in der App: `IUpdateInstaller`/`IUpdateService` in Core (Velopack nur in `src/App`), Startprüfung öffnet lokalisierten `UpdateDialogWindow`, manuelle Prüfung in den Settings | ✅ |
| 2026-11-07 | 5.7 | Tray-Icon + Chat-Overlay: `TrayIcon` in `App.axaml.cs` (Klick öffnet/schließt das Overlay, Menü mit Overlay/Hauptfenster/Beenden), `ChatOverlayWindow` unten rechts, Tray-Texte lokalisiert und live umgeschaltet | ✅ |
| 2026-11-07 | 7.4 | Release-Pipeline: `.github/workflows/release.yml` (Tag `v*` → `vpk download` → `tools/Pack-Release.ps1` → `vpk upload github --merge --publish` inkl. Feed), läuft auf `ubuntu-latest` | ✅ |
| 2026-11-07 | 7.3 | Velopack-Packaging: `Velopack` 1.2.161 in `src/App` inkl. `VelopackApp.Build().Run()`, `tools/Pack-Release.ps1` (Publish → `vpk pack`, Version aus GitVersion), `UpdateFeedSettings` als Update-Feed-Konfiguration | ✅ |
| 2026-11-07 | 7.2 | CI-Pipeline: `.github/workflows/ci.yml` (restore → build → test → Localization-Check → Publish + Artefakte) und `tools/Test-Localization.ps1` als Gate für referenzierte Schlüssel | ✅ |
| 2026-11-07 | 7.1 | GitVersion-basierte Versionierung: `GitVersion.yml` (GitHubFlow, Branch-Strategien, Conventional-Commit-Inkremente) + `Directory.Build.props` (`GitVersion.MsBuild` 6.8.2 für alle Projekte), Test `AssemblyVersionTests` | ✅ |
| 2026-11-07 | 5.3 | Markdown-Darstellung der Assistenten-Antworten: `MarkdownParser` (Markdig), `SyntaxHighlighter` (ColorCode), `MarkdownView`-Control (Überschriften, Listen, Tabellen, Zitate, Codeblöcke mit Sprachlabel) | ✅ |
| 2026-11-07 | 6.8 | Startprüfung des LLM-Dienstes: `GET /models` beim App-Start, Chat bei nicht erreichbarem Dienst gesperrt, differenzierte/lokalisierte Diagnose mit „Erneut prüfen“ | ✅ |
| 2026-11-07 | 6.7 | Marketplace-Suche: Enter startet die Suche, Treffer auf Semantic-Kernel-Pakete und Pakete mit Tag `agentic-framework` begrenzt (`PluginPackageRelevance`) | ✅ |
| 2026-11-07 | 6.4 | Plugins zur Laufzeit umschalten und deinstallieren: Aktivieren/Deaktivieren im `PluginManagerView`, Deinstallation mit Inline-Bestätigung | ✅ |
| 2026-11-07 | 6.2 | Install-Button im Marketplace: `LoadAsync` installiert und aktiviert, bei fehlender Freigabe Inline-Consent mit „Freigeben und installieren“ | ✅ |
| 2026-11-07 | 6.1 | `PluginMarketplaceView` + `PluginMarketplaceViewModel`: NuGet-Suche mit Ergebnisliste, Prerelease-Filter und lokalisierten Paketdetails | ✅ |
| 2026-11-07 | 3.9 | Plugin-Berechtigungen (FS/Network/System): Deklaration, Einwilligung vor Aktivierung, Freigabe/Widerruf in der Plugin-Verwaltung | ✅ |
| 2026-11-07 | 3.8 | Plugin entladen (`UnloadAsync`/`UninstallAsync`): Kernel-Funktionen abgemeldet, Navigationsseiten entfernt, ALC entsorgt | ✅ |
| 2026-11-07 | 3.7 | UI-Beiträge in der Navigation (`IUiPlugin` → `IPluginUiRegistry` → `NavigationView`): Plugin-Seite erscheint ohne Neustart | ✅ |
| 2026-11-07 | 3.6 | Agent-Fähigkeiten registrieren (`IAgentPlugin` → SK-Kernel): Paket installieren, MEF-komponieren, `[KernelFunction]`s registrieren, `FunctionNames` füllen | ✅ |
| 2026-11-07 | 3.5 | MEF-Komposition in collectiblem `AssemblyLoadContext` (`IPluginCompositionService`, `PluginLoadContext`, `ComposedPlugin`, `HostSharedAssemblies`) | ✅ |
| 2026-11-07 | 3.3 | Download & Extraktion von Plugin-Paketen nach `{DataDirectory}/plugins/{id}/{version}` (`IPluginPackageManager`, atomar über Staging-Verzeichnis) | ✅ |
| 2026-11-07 | 3.4 | MEF-Kontrakte in Core (`IAgentWorkspacePlugin`, `IAgentPlugin`, `IUiPlugin`, `PluginViewContribution`) – UI-frei, per Reflection-Test abgesichert | ✅ |
| 2026-11-07 | 3.2 | NuGet-v3-Suche im `DynamicPluginLoader` (Paket- und Versionssuche mit `NuGet.Protocol`, offline-tolerant) | ✅ |
| 2026-11-07 | 3.1 | `INuGetPluginLoader` (Vertrag für Suche, Laden und Entladen von NuGet-Plugins inkl. Modelle und Headless-Fallback) | ✅ |
| 2026-11-07 | 6.6 | Settings: Datenverzeichnis wählbar (Ordner-Dialog, Fallback auf `%APPDATA%`, wirkt sofort auf alle Speichervorgänge) | ✅ |
| 2026-11-07 | 5.5 | Agent-Switcher im Chat (Auswahl des aktiven Agenten steuert Modell, Temperatur, System-Prompt und Plugins pro Anfrage) | ✅ |
| 2026-11-07 | 4.8 | Agent-Karten exportieren/importieren (`.json`-Karte, `.zip`-Paket mit Manifest, Plugin-Abgleich) | ✅ |
| 2026-11-07 | 4.2 | Agent-Konfigurationen als JSON persistieren (versioniertes Dokument, Autosave, Toleranz gegen kaputte Dateien) | ✅ |
| 2026-11-07 | 4.5 | Variablen-Injektion im Prompt Builder (`{{current_date}}`, `{{user_name}}`, `{{clipboard}}`, `{{installed_plugins}}`) | ✅ |
| 2026-11-07 | 4.9 | Prompt-Templates im Prompt Builder (Auswahl belegt das CO-STAR-Formular vor) | ✅ |
| 2026-11-07 | 4.3.1 | Stil, Tonfall und Antwortformat als `AutoCompleteBox` mit lokalisierten Standardwerten | ✅ |
| 2026-11-07 | UI.2.3 | Navigationsseiten rendern als View-Instanzen (kein roher Typname mehr) | ✅ |
| 2026-11-07 | UI.2.2 | Navigationsinhalt wird angezeigt (`SelectedContentTemplate` + Auswahl-Nachziehen) | ✅ |
| 2026-11-07 | 6.3 | `PluginManagerView` + `PluginManagerViewModel` (registrierte Plugins mit lokalisierten Beschreibungen) | ✅ |
| 2026-11-07 | 4.3 | `PromptBuilderView` + `PromptBuilderViewModel` (CO-STAR-Formular mit Live-Vorschau) | ✅ |
| 2026-11-07 | 4.4 | CO-STAR Prompt-Generator (Context, Objective, Style, Tone, Audience, Response) | ✅ |
| 2026-11-07 | 4.1 | `AgentEditorView` + `AgentEditorViewModel` (Agenten-Liste mit Detailformular) | ✅ |
| 2026-11-07 | 5.2 | Streaming-Antworten in der Chat-UI | 🧪 |
| 2026-11-07 | 5.1 | `ChatView` + `ChatViewModel` mit Verlauf, Senden und Stoppen | ✅ |
| 2026-11-07 | UI.5 | UI-Strings vollständig lokalisiert (Sprachnamen, `ViewLocator`-Fallback) | ✅ |
| 2026-11-07 | REPO.1 | Fremdänderungen übernommen (ToolKit-Dictionary entfernt, `.fake` ignoriert) | ✅ |
| 2026-11-07 | UI.2.1 | Navigations-Labels sichtbar (`Header` + `Title` in `NavigationViewItem`) | ✅ |
| 2026-11-07 | 2.4 | `WebScraperPlugin` — Webseiten zu Titel, Beschreibung, Text und Links reduzieren | ✅ |
| 2026-11-07 | 2.3 | `UtcpBridgePlugin` — JSON-RPC-2.0-Brücke zu den SK-Plugins | ✅ |
| 2026-11-07 | UI.4 | PleasantUI-Control-Referenz für künftige Views dokumentiert | ✅ |
| 2026-11-07 | UI.3 | Theme-Umschaltung (Hell/Dunkel/Akzent) an Settings gebunden | ✅ |
| 2026-11-07 | UI.2 | Shell auf `PleasantWindow` + `NavigationView` umgebaut | ✅ |
| 2026-11-07 | UI.1 | PleasantUI-Theme, `MaterialIcons` und `ToolKit` aktiviert | ✅ |
| 2026-11-07 | 2.6 | `LocalMcpAdapter` (stdio + SSE) + SK-Plugin-Brücke | ✅ |
| 2026-11-07 | 2.5 | `IMCPServerAdapter` + MCP-Modelle | ✅ |
| 2026-11-07 | 2.2 | `SystemInfoPlugin` (OS, CPU, RAM) | ✅ |
| 2026-11-07 | 2.1 | Built-in SK-Plugins: Time, FileIO, Http | ✅ |
| 2026-11-07 | 1.12 | App-Icon + finale Startgröße | ✅ |
| 2026-11-07 | 1.9 | `LocalizeExtension` + Live-Sprachwechsel | ✅ |
| 2026-11-07 | 1.11 | `LocalizationTests` (Vollständigkeit & Fallback) | ✅ |
| 2026-11-07 | 1.6 | Shell (`MainWindow` mit SplitView) | ✅ |
| 2026-11-07 | 1.7 | `MainViewModel` + Navigation | ✅ |
| 2026-11-07 | 1.10 | Settings-UI (Sprache, Theme, Endpunkt) an Persistenz gebunden | ✅ |
| 2026-11-07 | 1.3 | DI-Container in `App.axaml.cs` | ✅ |
| 2026-11-07 | 1.8 | Lokalisierungs-Grundgerüst (JSON-Resources, Culture-Erkennung) | ✅ |
| 2026-11-07 | 1.5 | Core-Modelle | ✅ |
| 2026-11-07 | 1.4 | `ISemanticKernelService` + LM-Studio-Anbindung | 🧪 |
| 2026-11-07 | 1.2 | NuGet-Pakete (SK, DI, Logging) | ✅ |
| 2026-11-07 | 1.1 | Solution + Projekte | ✅ |

---

## Details

### [2026-11-12] 8.6 – Token- & Kosten-Dashboard
- **Status:** ✅
- **Dateien:** `src/App/ViewModels/CostDashboardViewModel.cs` (neu), `src/App/ViewModels/CostDashboardGroupViewModel.cs` (neu), `src/App/ViewModels/UsagePeriodOption.cs` (neu), `src/App/Views/CostDashboardView.axaml`(+`.cs`) (neu), `src/App/ViewModels/MainViewModel.cs` (`CostDashboardPage`), `src/App/App.axaml.cs` (explizite Singleton-Fabrik), `src/App/Views/MainWindow.axaml` (`Nav.CostDashboard`, Icon `ChartBoxOutline`), `src/Core/Localization/Lang/{de,en}.json` (18 × `CostDashboard.*` + `Nav.CostDashboard`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1362/1362, unverändert – siehe Entscheidungen) · `tools/Test-Localization.ps1` ✅ (697 referenzierte Schlüssel / 2 Kataloge)
- **Entscheidungen:** Die Seite rechnet **nichts** selbst nach, sondern ruft `CostReportBuilder.Build` über `IUsageLog.Snapshot()` auf und formatiert nur das Ergebnis – Dashboard, Werkzeug `get_cost_report` und CSV-Export können damit nie unterschiedliche Zahlen zeigen. Kein Core-Code geändert. Der Zeitraum ist eine `ComboBox` über `UsagePeriodOption`-Werte statt einer Command-Reihe: die Auswahl überlebt so einen Sprachwechsel (Labels werden neu gebaut, die Auswahl wird über `Period` wiedergefunden) und bleibt per Tastatur bedienbar. Die Balken sind **relativ zur größten Zeile derselben Liste** (`BarWidth`, `FullBarWidth = 160`), nicht zum Periodentotal – sonst wäre bei vielen Agenten jede Zeile ein Haarstrich. `IModelMetadataSource` und `IUiThreadDispatcher` sind optionale Konstruktor-Parameter: eine frische Installation ohne Modelldatenbank zeigt „kein Preis bekannt" statt zu werfen, und die Log-Events kommen vom antwortenden Thread, während die gebundenen Collections der UI gehören. Bewusst **keine** neuen Tests: das Testprojekt referenziert `App` nicht (nur `Core`/`Telegram`), die Aggregation ist bereits in `CostReportBuilderTests`/`CostReportFormatterTests` abgedeckt.
- **Gotchas:** `CostDashboardGroupViewModel`/`CostDashboardViewModel` sind in `App`, also vom Testprojekt aus **nicht** erreichbar – wer die Formatierung testen will, muesste sie nach `Core` ziehen. Unbekannte Preise erscheinen als `*`-Suffix **und** als zusätzliche Notiz (`UnknownCostNote`), lokale Modelle als eigener Hinweis – beide Notizen sind an `HasUnknownCostNote`/`HasLocalNote` gebunden, weil eine leere Zeile sonst als Zeilenumbruch sichtbar bleibt. Die Balkenfarbe ist ein Literal (`#3B82C4` / `#7A7A7A`), weil das Projekt keine `PleasantUI.*Brush`-Ressourcen verwendet (vorhandene Views nutzen ebenfalls Hex-Werte). `MaterialIcons.ChartBoxOutline` existiert in `PleasantUI.MaterialIcons` 5.2.2 – Namen vor dem Einsatz im Paket prüfen, statt zu raten.

### [2026-11-12] MP.12 – Kostenbericht & 5.6 – Tool Execution Inspector
- **Status:** ✅
- **Dateien:** `src/Core/Models/UsageLogEntry.cs` (neu), `src/Core/Models/UsagePeriod.cs` (neu: `UsagePeriod`, `UsagePeriods`), `src/Core/Models/CostReport.cs` (neu: `CostReport`, `CostReportGroup`), `src/Core/Interfaces/IUsageLog.cs` (neu), `src/Core/Services/JsonUsageLog.cs` (neu, `usage-log.json`), `src/Core/Services/CostReportBuilder.cs` (neu), `src/Core/Services/CostReportFormatter.cs` (neu: Markdown + CSV), `src/Core/Plugins/BuiltIn/CostReportPlugin.cs` (neu: `get_cost_report`, `export_cost_report`), `src/Core/Models/ToolCallLogEntry.cs` (neu), `src/Core/Interfaces/IToolCallLog.cs` (neu), `src/Core/Services/ToolCallLog.cs` (neu), `src/Core/Services/ToolActivityFormatter.cs` (neu), `src/Core/Services/ToolActivityCaptureFilter.cs` (schreibt jetzt in das Tool-Log), `src/Core/Services/SemanticKernelService.cs` (Nutzung je Runde/Rückruf protokolliert), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/ViewModels/ToolInspectorViewModel.cs` (neu), `src/App/ViewModels/ToolInspectorItemViewModel.cs` (neu), `src/App/Views/ToolInspectorView.axaml`(+`.cs`) (neu), `src/App/ViewModels/MainViewModel.cs`, `src/App/App.axaml.cs`, `src/App/Views/MainWindow.axaml` (`Nav.DevTools`), `src/Core/Localization/Lang/{de,en}.json` (53 neue Schlüssel), `tests/AvaloniaAgentWorkspace.Tests/{CostReportBuilderTests,CostReportFormatterTests,JsonUsageLogTests,ToolCallLogTests}.cs` (neu, 38 Tests)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1362/1362, davon 38 neue) · `tools/Test-Localization.ps1` ✅
- **Entscheidungen:** Der Kostenbericht rechnet **nie** selbst nach, sondern aggregiert nur das gespeicherte Protokoll (`usage-log.json`, 2 000 Einträge, atomar über `.tmp` + `File.Move`), damit ein Bericht über den Monat nicht von einem Modellwechsel rückwirkend verfälscht wird. Fehlende Preise sind `null` und werden **nie** zu `0`: `ModelPricing.EstimateCost` gibt `null` zurück, wenn eine Seite keinen Preis hat, und der Bericht zählt solche Anfragen als `UnknownCostRequests` und markiert sie in der Ausgabe mit `*`. Lokale Provider (LM Studio, Ollama) haben überhaupt keinen Preis – sie landen in `LocalRequests` und **nicht** in `UnknownCostRequests` (sonst hieße „ich weiß den Preis nicht" für etwas, das nie Geld kostet); ist der ganze Bericht lokal, druckt der Formatter „lokal (keine Kostenangabe)" statt einer Nullsumme. Das Nutzungsprotokoll hängt an `IUsageLog` und wird vom `SemanticKernelService` pro Runde gefüllt (bei `StreamAsync` aus dem akkumulierten `ChatTokenUsage`), sodass Chat, Telegram und Automationen dieselbe Quelle nutzen. Das Tool-Log ist **absichtlich nur im Speicher** (500 Einträge): es dient dem Debuggen der laufenden Sitzung, enthält rohe Argumente und Ergebnisse (bis 20 000 Zeichen je Feld, Anzeige auf 4 000 gekürzt) und wäre als Datei ein Datenleck-Risiko. Argumente und Ergebnisse werden über `ToolActivityFormatter` serialisiert (JSON, Ein-Zeilen-Kürzung), damit der Inspector das sieht, was das Modell gesehen hat.
- **Gotchas:** `CostReportFormatter` erkennt einen fehlenden Schlüssel daran, dass der Wert **gleich dem Schlüssel** ist (die Lokalisierung gibt bei fehlendem Key den Key zurück) – deshalb prüft `Text`/`Format` auf Gleichheit statt auf `null`. `UsagePeriods` muss den Enum-Namen in **CamelCase** an `"PeriodName." + period` hängen (`Today` → `PeriodName.Today`), sonst greift die Lokalisierung nicht. `CostReportBuilder.Estimate` gibt für lokale Provider `null` zurück – der Aufrufer muss lokale Einträge **vorher** überspringen (`continue`), sonst zählt jeder lokale Request zusätzlich als unbekannter Preis (genau das schlug in den Tests zu). Beim Gruppieren gilt: Sortierung nach `TotalTokens` **absteigend**, Gleichstand nach Key – Tests dürfen deshalb nicht die Einfügereihenfolge erwarten. `JsonUsageLog` lädt lazy und behandelt eine kaputte Datei als leeres Protokoll statt zu werfen. Rechte: `CostReportPlugin` verlangt `FileSystem` nur für den CSV-Export; `get_cost_report` liest ausschließlich den eigenen Speicher.

### [2026-11-10] PLUGIN-PROGRAM-CONTROL – Programme starten und Text hineintippen

- **Status:** ✅
- **Dateien:** `src/Core/Interfaces/IProgramLauncher.cs` (neu: `ProgramLaunchResult`, `IProgramLauncher`), `src/Core/Interfaces/IWindowInputService.cs` (neu: `WindowInputResult`, `IWindowInputService`), `src/Core/Plugins/BuiltIn/ProgramControlPlugin.cs` (neu: `open_program`, `write_text_to_program`, `MaxTextCharacters = 2000`), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs` (`ProgramControlPluginName`, `KnownNames`, Parameter `programLauncher`/`windowInput`), `src/Core/Plugins/Contracts/PluginPermission.cs` (`Input = 128`, `All` = 255), `src/Core/Plugins/Security/PluginPermissions.cs` (`Individual`), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/Services/WindowsProgramLauncher.cs` (neu), `src/App/Services/Win32WindowInputService.cs` (neu), `src/App/App.axaml.cs`, `src/Core/Localization/Lang/{de,en}.json` (14 × `Plugin.BuiltIn.ProgramControl.*`, 2 × `PluginManager.Permission.Input*`), `tests/AvaloniaAgentWorkspace.Tests/ProgramControlPluginTests.cs` (neu, 15 Tests), `tests/AvaloniaAgentWorkspace.Tests/{BuiltInPluginTests,PluginPermissionServiceTests}.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1324/1324, davon 15 neue) · `tools/Test-Localization.ps1` ✅ („Localization check passed.“, 668 referenzierte Schlüssel)
- **Entscheidungen:** Zwei **getrennte** Rechte statt einem: `open_program` braucht `System` (dessen Hinweis bereits „Prozesse starten“ lautet), das Tippen bekommt mit `Input = 128` ein eigenes, invasiveres Recht. `System` weiter zu benutzen hätte jedem, der schon einmal „Prozesse starten“ erlaubt hat, stillschweigend Tastatureingaben in fremde Programme mitgegeben. Beide Host-Fähigkeiten (`IProgramLauncher`, `IWindowInputService`) sind **optionale** Konstruktor-Parameter: ein Host ohne Desktop (Tests, künftige Headless-Läufe) liefert eine lokalisierte Erklärung statt einer Ausnahme. Gestartet wird über `ProcessStartInfo` mit `UseShellExecute = true`, damit `PATH`, die `App Paths`-Registry, Dokumente und URLs genauso funktionieren wie im Explorer. Getippt wird mit `SendInput` und `KEYEVENTF_UNICODE` (layoutunabhängig, deutsche Umlaute funktionieren ohne Tastaturlayout-Emulation); `
` und `	` gehen als echte Return-/Tab-Tasten raus, weil viele Anwendungen sie als Unicode-Zeichen ignorieren. Text wird bei 2 000 Zeichen gekürzt **und** das dem Modell mitgeteilt. Beide Funktionen sind destruktiv im Sinne von `ToolSafety` (`open`/`write`/`type`) und brauchen daher ohnehin eine Freigabe.
- **Gotchas:** Vor dem Tippen wird das Zielfenster per `ShowWindow(SW_RESTORE)` + `SetForegroundWindow` nach vorn geholt, ~150 ms gewartet und dann mit `GetForegroundWindow()` **geprüft**, ob es wirklich vorn ist – schlägt das fehl, bricht der Dienst ab, statt in das falsche Programm zu tippen. Ohne diese Prüfung landen Tastendrücke in dem Fenster, das zufällig den Fokus hat. `INPUT` muss die Größe des **größten** Union-Mitglieds haben (`MOUSEINPUT`, mit `nint`-Padding), sonst lehnt `SendInput` den Aufruf ab; der Rückgabewert ist `uint` und muss gegen `(uint)buffer.Length` verglichen werden (CS0019 sonst). Ersatzpaare (Emoji) werden als zwei aufeinanderfolgende Ereignisse gesendet und vom Zielfenster wieder zusammengesetzt. Rechte-Bits **niemals** umnummerieren: gespeicherte Freigaben (`PluginPermission`-Strings in den Einstellungen) würden sonst stillschweigend falsche Rechte bedeuten – deshalb `Input = 128` und `All = 255` statt einer Umordnung.

### [2026-11-11] QR-CODES – QR-Codes erkennen und per Werkzeug auslesen
- **Status:** ✅
- **Dateien:** `src/App/AvaloniaAgentWorkspace.App.csproj` (`ZXing.Net` 0.16.11), `src/Core/Interfaces/IBarcodeService.cs` (neu), `src/Core/Models/BarcodePayload.cs` (neu: `BarcodePayloadKind`, `BarcodeField`, `BarcodePayload`), `src/Core/Services/NullBarcodeService.cs` (neu), `src/Core/Services/BarcodeContent.cs` (neu: Parser für `WIFI:`, `MECARD:`, vCard, `MATMSG:`, `SMSTO:`, `MAILTO:`, `TEL:`, `SMS:`, `GEO:`, `OTPAUTH://`, URLs inkl. `MaskSecret`), `src/Core/Services/BarcodeTextFormatter.cs` (neu: `MaxCharacters`, `Format`, `KindLabel`, `FieldLabel`, `FieldValue`), `src/Core/Plugins/BuiltIn/QrCodePlugin.cs` (neu: `read_qr_code`, `DecodeAsync`), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs` (`QrCodePluginName`, `KnownNames`, `barcode`-Parameter, `ResolveAttachmentDirectory`), `src/Core/Services/SemanticKernelService.cs` (automatische Erkennung beim Bild-Versand), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/Services/WindowsBarcodeService.cs` (neu), `src/App/App.axaml.cs`, `src/Core/Localization/Lang/{de,en}.json` (28 × `Plugin.BuiltIn.QrCode.*`, `Chat.Attachment.QrCode`), `tests/AvaloniaAgentWorkspace.Tests/{QrCodePluginTests,BarcodeContentTests,BarcodeTextFormatterTests}.cs` (neu, 34 Tests), `tests/AvaloniaAgentWorkspace.Tests/BuiltInPluginTests.cs` (18 Plugins)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1307/1307, davon 34 neue) · `tools/Test-Localization.ps1` ✅ („Localization check passed.", 668 referenzierte Schlüssel)
- **Entscheidungen:** Der Dekodier-Code steckt hinter `IBarcodeService` in `Core` (Fallback `NullBarcodeService`), die Windows-Umsetzung mit WinRT-Pixeln (`BitmapDecoder` → `RGBLuminanceSource`) und `ZXing.Net` lebt in `App` – **ZXing.Net wird nur dort referenziert**, weil die CI auf `ubuntu-latest` läuft und `Core`/Tests keine Windows-only-Pakete ziehen dürfen. Ein Vision-Modell sieht die Pixel eines Codes, liest aber keine Module – deshalb bekommt **jedes** gesendete Bild automatisch einen beschreibenden Textblock (`Chat.Attachment.QrCode`) und das Modell kann zusätzlich das Werkzeug `read_qr_code` aufrufen. Der Parser (`BarcodeContent`) ist bewusst ohne IO und liefert `BarcodePayload` statt Rohtext, damit die Ausgabe lesbar wird („Network: …", „Password: …") und nicht als URL-Kette im Kontext landet. Grenzen: 20 MB Bild, 2 000 Zeichen Ausgabe (danach Hinweis).
- **Gotchas:** Der **OTP-Seed wird doppelt maskiert** – einmal als Feld in `BarcodeContent.FromOtpAuth`, zusätzlich ersetzt `MaskSecret` ihn im rohen `Text` und `BarcodeTextFormatter.FieldValue` im Feld, weil jeder der drei Ausgabepfade ein Credential leaken könnte. `DecodingOptions.PossibleFormats` ist `IList<BarcodeFormat>`, ein `IReadOnlyList<BarcodeFormat>`-Feld ergibt CS0266 → `BarcodeFormat[]` verwenden. Anhänge liegen **außerhalb** des Plugin-Arbeitsbereichs, deshalb sucht `QrCodePlugin` in zwei Roots – und darf einen Treffer nicht an einen fehlenden Kandidaten im ersten Root verlieren (`File.Exists` vor der Rückgabe, sonst meldet ein gültiger Anhang „No file found at that path."). Kleine Bilder werden bei `MaxEdge = 1600` fehlerhaft erkannt; `WindowsBarcodeService` wiederholt den Lauf daher mit doppelter Kantenlänge. Ein `BitmapTransform` mit `RespectExifOrientation` ist nötig, sonst scheitert das Dekodieren an Fotos, die Windows nur gedreht anzeigt.

### [2026-11-11] TELEGRAM-FILES – Dateien per Telegram an den Agent senden
- **Status:** ✅
- **Dateien:** `src/Telegram/TelegramFileReader.cs` (neu: `TelegramFileKind`, `Classify`, `LimitFor`, `DecodeText`, `ComposeBlock`, `MaxTextBytes`, `MaxDocumentBytes`), `src/Telegram/TelegramBridge.cs` (`AnswerAsync` nutzt `ReadContentAsync` → `TelegramContent`, neue `ReadTextFile`, `ReadContentAsync` unterscheidet jetzt Bild/Text/Audio/sonstiges), `src/Core/Localization/Lang/de.json`/`en.json` (`Telegram.Text.FileReceived`, `Telegram.Text.FileUnsupported`, `Telegram.Text.FileNotReadable`; `Telegram.Text.Help` und `Telegram.Text.EmptyMessage` erweitert), `tests/AvaloniaAgentWorkspace.Tests/TelegramFileReaderTests.cs` (neu, 25 Tests)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1276/1276, davon 25 neue) · `tools/Test-Localization.ps1` ✅ („Localization check passed.", 664 referenzierte Schlüssel / 2 Kataloge)
- **Entscheidungen:** Textdokumente (`.txt`, `.md`, `.csv`, `.json`, Quellcode u. ä.) gehen **denselben Weg wie ein Desktop-Anhang**: der Inhalt landet als `AttachedText` an der `ChatMessageModel`, nicht als `Content`. `ChatMessageModel.Content` bleibt der Chat-Text (Caption, sonst `Telegram.Text.FileReceived`), damit die Blase im Verlauf weiterhin eine sinnvolle Überschrift hat und Modell wie Desktop-Chat identisch mit dem Block umgehen. Die Erkennung liegt in `TelegramFileReader` und ist **ohne IO** testbar (`Classify`, `LimitFor`, `DecodeText`, `ComposeBlock`); der Mime-Typ wird zusätzlich zum Dateinamen ausgewertet, weil Telegram bei Dokumenten oft nur den Mime setzt. Grenzen: Text 2 MB (`ChatAttachmentComposer.MaxTextBytes`, danach gekürzt), Dokument-Download 20 MB, Bilder weiterhin 10 MB, Audio 20 MB. Alles Nicht-Textliche (PDF, Office, ZIP) wird mit lokalisiertem Hinweis **inklusive Dateinamen** abgelehnt statt still zu verschwinden. Binärdateien werden nach dem Download verworfen (`NUL` in den ersten 8000 Bytes), damit eine umbenannte `.exe` keinen Müll ins Modell schiebt.
- **Gotchas:** Die Binärerkennung muss das **UTF-16-BOM** respektieren – UTF-16-Text enthält naturgemäß NUL-Bytes und wäre sonst komplett abgelehnt worden (`HasUtf16Bom` `FF FE`/`FE FF` schaltet die Prüfung ab, `StreamReader` mit `detectEncodingFromByteOrderMarks` liest dann korrekt). UTF-8 wird strikt dekodiert (`UTF8Encoding(false, throwOnInvalidBytes: true)`), bei `DecoderFallbackException` übernimmt `Encoding.Latin1` – so bleiben deutsche Umlaute aus alten Windows-1252-Dateien lesbar, statt als Ersatzzeichen zu enden. Ein `\uFEFF` am Textanfang wird entfernt, sonst steht ein unsichtbares Zeichen vor der ersten Zeile. `ChatAttachmentComposer.Classify` wertet nur die **Endung** aus und liefert nur `Text`/`Image` – die Mime-Prüfung ist deshalb separat und muss Office-Container (`…officedocument…`, enthält „xml") vor den Text-Markern ausschließen.

### [2026-11-11] 7.6 – Code-Signing vorbereitet
- **Status:** ✅
- **Dateien:** `tools/Pack-Release.ps1` (neue Parameter `-SignParams`, `-SignTemplate`, `-CertificatePath`, `-CertificatePassword`, `-TimestampUrl`, `-AzureTrustedSignFile`, `-SkipSigning`; Helfer `Read-Setting`/`Resolve-SigningArguments`; `vpk pack` baut seine Argumente jetzt in `$packArguments`), `.github/workflows/release.yml` (Schritt *Prepare code signing* vor dem Packen)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1251/1251) · `tools/Test-Localization.ps1` ✅ · Syntaxprüfung `[Parser]::ParseFile` ✅ (0 Fehler) · `Resolve-SigningArguments` isoliert geprüft (keine Eingabe ⇒ „no signing secrets configured“, `-SignTemplate` ⇒ Template, `-SignParams` ohne `signtool` ⇒ Rückfall auf unsigniert, `-SkipSigning` ⇒ aus)
- **Entscheidungen:** Signierung ist **optional und niemals blockierend** – fehlt das Zertifikat, fehlt `signtool` oder scheitert die Auflösung, packt `vpk` unsigniert weiter und schreibt den Grund ins Log bzw. als `::notice::` in den Workflow. Reihenfolge der Verfahren: `-SignTemplate` > `-AzureTrustedSignFile` > `-SignParams` (signtool). Alle Eingaben gibt es zusätzlich als Umgebungsvariable (`SIGNING_SIGNPARAMS`, `SIGNING_TEMPLATE`, `SIGNING_PFX_PATH`, `SIGNING_PFX_PASSWORD`, `SIGNING_TIMESTAMP_URL`, `SIGNING_AZURE_FILE`), damit der Workflow Signierung **allein durch Secrets** aktiviert – kein Workflow-Edit nötig, und derselbe Code läuft auf dem Linux-Runner (`--signTemplate` statt `signtool`). Zeitstempel-Default: `http://timestamp.digicert.com`.
- **Gotchas:** Der Release läuft auf `ubuntu-latest`, dort existiert `signtool.exe` nicht – `Resolve-SigningArguments` prüft die Verfügbarkeit und degradiert statt zu werfen; für Linux-Signierung ist `--signTemplate` (z. B. `osslsigncode sign -in {{file}} -out {{file}}`) der richtige Weg. In PowerShell 5.1 beendet ein nicht escaptes `"` in einem doppelt gequoteten String den String; `"…`"$pw`""` erzeugt ein offenes Literal und **sechs** Folge-Parsefehler – Signier-Parameter deshalb mit Single-Quotes und `-f`-Formatierung bauen. Benötigte Secrets: `WINDOWS_SIGNING_CERTIFICATE_BASE64`, `WINDOWS_SIGNING_CERTIFICATE_PASSWORD`, optional `WINDOWS_SIGNING_TIMESTAMP_URL`, `WINDOWS_SIGNING_SIGNPARAMS`, `WINDOWS_SIGNING_TEMPLATE`.

### [2026-11-11] 5.16 – Slash-Commands im Chat
- **Status:** ✅
- **Dateien:** `src/Core/Models/ChatCommand.cs` (neu: `ChatCommandDescriptor`, `ChatCommandInvocation`, statisches `ChatCommandCatalog` mit `All`/`Find`/`Filter`/`TryParse`), `src/Core/Interfaces/IChatCompactionService.cs` (neu), `src/Core/Services/ChatCompactionService.cs` (neu), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (Registrierung), `src/App/ViewModels/ChatCommandSuggestionViewModel.cs` (neu), `src/App/ViewModels/ChatViewModel.cs` (Vorschlagsliste + Ausführung), `src/App/Views/ChatView.axaml` (Vorschlags-`ListBox` über dem Eingabefeld), `src/App/Views/ChatView.axaml.cs` (`OnInputKeyDown`: Pfeile/Tab/Escape/Enter), `src/Core/Localization/Lang/{de,en}.json` (29 × `Chat.Command.*`), `tests/AvaloniaAgentWorkspace.Tests/ChatCommandCatalogTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1251/1251, davon 28 neue) · `tools/Test-Localization.ps1` ✅ („Localization check passed.")
- **Entscheidungen:** Registry, Parsing und Filterung liegen UI-frei in `Core` (`ChatCommandCatalog` als einfache Liste – ein neuer Befehl ist **eine Zeile** in `All` plus Ausführung im `switch`, keine UI-Änderung). `TryParse` liefert `false` für unbekannte Namen, dadurch wird eine falsch getippte Slash-Eingabe **nie** als Prompt gesendet, sondern über `Chat.Command.Unknown` gemeldet. `Filter` zeigt bei einem einzelnen `/` **alle** Befehle, filtert sonst nach dem Präfix vor dem ersten Leerzeichen und liefert ab dem Leerzeichen eine leere Liste, weil dann bereits das Argument getippt wird. `/model` und `/agent` zeigen ohne Argument die verfügbare Auswahl als **Statuszeile** statt in einem `ContentDialog` – die Chat-Seite besitzt keinen Dialog-Dienst, und ein Dialog würde den Fokus im Eingabefeld zerstören; mit Argument wird über Modell-ID/Name bzw. Agenten-Name/ID umgeschaltet. `/compact` ersetzt den Verlauf **erst nach** einer erfolgreichen Antwort: Fehler oder Abbruch lassen die History unverändert und melden den Grund. Bei laufendem Stream werden Befehle abgelehnt (`Chat.Command.Busy`), normale Nachrichten landen weiterhin in der Warteschlange.
- **Gotchas:** Der `KeyDown`-Handler muss die Vorschlagsliste **vor** der Enter-Sende-Logik auswerten, sonst sendet Enter den halb getippten Command. Enter ruft erst `AcceptCommandSuggestion()` und dann `SendCommand` auf, damit „was ausgeführt wird" exakt der markierten Zeile entspricht. `Key.Down`/`Key.Up` in einem mehrzeiligen `TextBox` verschieben sonst nur den Cursor. Die Liste braucht `MaxHeight`, sonst schiebt sie die Nachrichten weg; `SelectedIndex` muss `TwoWay` gebunden sein, damit die Pfeiltasten den Treffer in der Liste sichtbar machen. Der `LocalizationService`-Check meldet die neuen `Chat.Command.*`-Keys als „defined but never referenced", weil sie über die Registry-Konstanten (nicht als Literal) aufgelöst werden – das ist erwartetes INFO, kein Fehler.

### [2026-11-08] UX-INPUT-MULTILINE – Mehrzeiliges Eingabefeld im Chat
- **Status:** ✅
- **Dateien:** `src/App/Views/ChatView.axaml` (`AcceptsReturn="True"`, `TextWrapping="Wrap"`, `MinHeight="38"`, `MaxHeight="160"`, `VerticalContentAlignment="Top"`, `KeyBindings`-Block entfernt), `src/App/Views/ChatView.axaml.cs` (`OnInputKeyDown` wertet Enter vor der Paste-Logik aus)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1223/1223)
- **Entscheidungen:** Bei einem mehrzeiligen Feld ist eine `KeyBinding Gesture="Enter"` nicht mehr tragfähig, weil sie Shift+Enter nicht unterscheidet und das `IsDefault`-Button-Verhalten doppelt senden kann. Deshalb sendet der `KeyDown`-Handler bei Enter **ohne** Shift (und setzt `Handled`), während Shift+Enter ein Zeilenumbruch ist, den das `TextBox` selbst einfügt. `IsDefault="True"` am Senden-Knopf wurde entfernt, damit Enter nicht zweimal auslöst. Der Handler behandelt Paste (Strg+V mit Bild/Datei) unverändert danach.
- **Gotchas:** `MaxHeight` ist nötig, sonst schiebt ein langer Text die Nachrichtenliste weg – danach scrollt das TextBox intern. Bei `AcceptsReturn="True"` **muss** `e.Handled = true` gesetzt werden, sonst fügt das Feld zusätzlich einen Zeilenumbruch ein.

### [2026-11-11] 5.17 – Statusmeldungen während der Wartezeit
- **Status:** ✅
- **Dateien:** `src/Core/Services/ChatStatusPhrases.cs` (neu: `ChatStatusKind`, `ChatStatusPhrases`, `ChatStatusRotator`), `src/App/ViewModels/ChatMessageItemViewModel.cs` (`StatusText`/`HasStatusText`, `IsToolRunning`), `src/App/ViewModels/ChatViewModel.cs` (`RunStatusLoopAsync` + Start/Stop im Austausch), `src/App/Views/ChatView.axaml` (Statuszeile unter den Tipp-Punkten), `src/Core/Localization/Lang/{de,en}.json` (`Chat.Status.Waiting.1…6`, `Chat.Status.Tool.1…3`), `tests/AvaloniaAgentWorkspace.Tests/ChatStatusPhraseTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1223/1223, davon 10 neue) · `tools/Test-Localization.ps1` ✅ („Localization check passed.")
- **Entscheidungen:** Die Auswahl-Logik liegt komplett in `Core` und hält **keinen Timer**: `ChatStatusRotator.Next(kind)` gibt nur einen Schlüssel zurück, `ChatStatusPhrases.ShouldShow(elapsed)`/`DelayFor(index)` liefern das Timing-Fenster – dadurch ohne `Task.Delay` testbar. Jede Kategorie (`Waiting`, `Tool`) hat ihren eigenen Zyklus in einer `Queue`, die per Fisher-Yates gemischt nachgefüllt wird; endete der vorige Zyklus mit derselben Phrase, werden die ersten beiden Plätze getauscht, damit die Zeile nicht „hängt". Der Text wird bei jedem Tick über `_localization[key]` aufgelöst, deshalb greift ein Kulturwechsel mitten im Lauf automatisch für die nächste Phrase. Die Schleife in `ChatViewModel` startet mit dem Anlegen der Antwort-Blase (600 ms Vorlauf, danach alle 5 s), endet beim ersten Text-Token (`StatusText = null`), bei aktivem Reasoning (`HasReasoning` ⇒ die „Denkt nach …"-Kopfzeile bleibt führend) und über ein `CancellationTokenSource`, das im `finally` abgebrochen wird. Bei laufendem Werkzeug (`IsToolRunning`) wechselt die Formulierung auf die neutrale `Chat.Status.Tool.*`-Sätze.
- **Gotchas:** `Dictionary<K,V>` lässt sich **nicht** per Collection-Expression (`= []`) initialisieren – `new()` verwenden. Die Statuszeile sitzt als eigenes `TextBlock` **unter** dem Tipp-Punkte-`StackPanel` (nicht darin), weil die Punkte nur bei `IsStreaming` sichtbar sind, die Zeile aber zusätzlich an `HasStatusText` hängt. `answer.Content.Length > 0` ist der Abbruchkriterium im Loop, weil ein bereits eingetroffenes Token jede weitere Phrase überflüssig macht – auch wenn `StatusText` schon genullt wurde.

### [2026-11-11] TS.1 / TS.2 – Sprachausgabe (Vorlesen)
- **Status:** ✅
- **Dateien:** `src/Core/Models/SpeechSynthesisModels.cs` (neu), `src/Core/Interfaces/ISpeechSynthesisService.cs` (neu), `src/Core/Services/SpeechServices.cs` (neu, `NullSpeechSynthesisService`), `src/Core/Services/SpeechTextFormatter.cs` (neu), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/Settings/AppSettings.cs`, `src/App/Services/WindowsSpeechSynthesisService.cs` (neu), `src/App/App.axaml.cs`, `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/ViewModels/SettingsViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/App/Views/SettingsView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/SpeechTextFormatterTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1213/1213, davon 24 neue Formatter-Tests) · `tools/Test-Localization.ps1` ✅ („Localization check passed.")
- **Entscheidungen:** **Kein neues NuGet-Paket** – das App-Projekt zielt bereits auf `net10.0-windows10.0.19041.0`, damit sind `Windows.Media.SpeechSynthesis`, `Windows.Media.Playback.MediaPlayer` und `Windows.Media.Core` als WinRT-Projektion verfügbar (gleiche Vorgehensweise wie bei `WindowsOcrService`; die Task-Formulierung „neues Plattform-Paket" ist damit gegenstandslos). Der Dienst steckt hinter `ISpeechSynthesisService` in `Core`, `NullSpeechSynthesisService` ist der DI-Fallback, die Windows-Umsetzung wird in `App.axaml.cs` **nach** der Core-Registrierung überschrieben. Die Textaufbereitung (Markdown, Codeblöcke, Tabellen, JSON, HTML, URLs, Aufzählungen) liegt UI-frei in `SpeechTextFormatter` und ist ohne Plattform testbar. Für die **Klangwiedergabe** wird `MediaPlayer` mit einem `InMemoryRandomAccessStream` benutzt statt `SpeechSynthesizer`-Events, weil nur so Lautstärke und Abbruch sauber steuerbar sind; ein `SemaphoreSlim` serialisiert Wiedergaben, ein aus der Textlänge geschätztes Zeitlimit (`10 s + len/10`) verhindert, dass ein hängendes Ereignis den Aufruf blockiert. Das **Auto-Vorlesen** startet erst im `finally` von `RunExchangeAsync` (also nach dem letzten Token) und wird durch Senden, *Stop*, *Leeren* und Sitzungswechsel abgebrochen. Die Einstellungen (Stimme, Rate 0.5–2.0, Lautstärke 0–1, Auto-Vorlesen) liegen in den globalen `AppSettings`; eine Feld-Registry (Task 4.9) existiert im Projekt nicht, deshalb bleibt das Kriterium „in der Agent-Konfiguration registriert" bewusst auf App-Ebene gelöst.
- **Gotchas:** Zwei `PathIcon` **direkt** als `Button.Content` erzeugen `AVLN3000` („Unable to find a setter that allows multiple assignments to the property Content") – die Icons müssen in ein `<Panel>` (oder `StackPanel`) verpackt werden. Die Icons `VolumeHigh` und `SpeakerStop` liegen in `PleasantUI.MaterialIcons.dll` (5.2.2), **nicht** in `PleasantUI.dll`; `Assembly.LoadFrom` scheitert in PowerShell 5.1 an der net10-Assembly, deshalb Icons per Byte→ASCII-Extraktion im DLL-Binärbild suchen. `SpeechSynthesisOptions.Normalize()` delegiert an `NormalizeRate`/`NormalizeVolume`, damit Tests die Klammerung ohne Optionsobjekt prüfen können. Sprache wird über `StopSpeech`-Aufrufe vor `Messages.Clear()` beendet, sonst spricht der Player in die nächste Sitzung hinein.

### [2026-11-11] 5.15 – Nachrichten-Warteschlange während laufender Antwort
- **Status:** ✅
- **Dateien:** `src/Core/Models/QueuedChatMessage.cs` (neu), `src/Core/Models/ChatMessageQueue.cs` (neu), `src/Core/Models/ChatSession.cs`, `src/App/ViewModels/QueuedMessageItemViewModel.cs` (neu), `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/ChatMessageQueueTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1189/1189, 10 neue Tests) · `tools/Test-Localization.ps1` ✅ (885 Schlüssel je Katalog, 635 referenziert)
- **Entscheidungen:** Die Warteschlange liegt als **Daten** an der Sitzung (`ChatSession.PendingMessages`), nicht als Event-Quelle wie `TodoList` – dadurch wird sie automatisch mit der Sitzung gespeichert und ein Sitzungswechsel zeigt die Queue der neu gewählten Sitzung. Die Regeln (Einreihen, Abarbeiten, Entfernen, Verschieben) stehen in `ChatMessageQueue` als statische Operationen auf `IList<QueuedChatMessage>` und sind ohne UI testbar; das ViewModel spiegelt sie nur in `ObservableCollection<QueuedMessageItemViewModel>`. Statt `SendAsync` rekursiv aufzurufen, arbeitet eine `while`-Schleife die Queue ab: sie bricht bei `IsBusy`, fehlender Modellverfügbarkeit oder abgebrochenem Austausch ab – deshalb leert *Stop* die Warteschlange nicht. `CanSend` prüft `IsBusy` bewusst nicht mehr, damit Senden/Enter während des Streamings einreihen statt wirkungslos zu sein. Der ehemalige `SendAsync`-Rumpf lebt als `RunExchangeAsync(text, drafts)` weiter und meldet per `bool`, ob der Austausch abgeschlossen wurde.
- **Gotchas:** `PendingMessages` hat einen `?? []`-Setter, damit Sitzungsdateien aus der Zeit vor 5.15 weiter laden. Die Chips tragen ihre Position als vorberechnetes Label (`SetPosition`), weil `ItemsControl` keinen Index liefert; nach jedem Einreihen/Entfernen/Verschieben muss `UpdateQueuePositions()` laufen. `MaterialIcons.ArrowUpward`/`ArrowDownward` gibt es im PleasantUI-Icon-Satz **nicht** (Avalonia-Fehler `AVLN2000`) – die Verschiebe-Knöpfe nutzen `ChevronUp`/`ChevronDown`. Position-Labels werden über `RebuildQueue` in `OnCultureChanged` erneuert, nicht über `RefreshLocalizedText`.

### [2026-11-11] CARD-COPY-JSON – Karten-JSON in die Zwischenablage kopieren
- **Status:** ✅
- **Dateien:** `src/App/ViewModels/AdaptiveCardItemViewModel.cs` (neu), `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/AdaptiveCardParserTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1179/1179, ein neuer Test) · `tools/Test-Localization.ps1` ✅ (630 Schlüssel, „Localization check passed.")
- **Entscheidungen:** `ChatMessageItemViewModel.Cards` hält nicht mehr die nackten `AdaptiveCard`-Objekte, sondern `AdaptiveCardItemViewModel` – eine Karte braucht ihren eigenen Knopf, ihren eigenen Fehlertext und ihre eigene Fehlermeldung, was an einem Bibliothekstyp nicht hängt. Das JSON entsteht über `AdaptiveCard.ToJson()` aus dem geparsten Modell statt aus dem Originaltext: Der Parser verteilt Karten über Fences und Fließtext, eine verlässliche 1:1-Zuordnung zum Rohtext gäbe es dort nicht. Der Knopf ist **immer sichtbar** (nicht erst bei Hover wie die Kopierknöpfe der Blase), weil er sonst niemand findet; `CanCopyJson` blendet ihn aus, falls die Bibliothek ein Modell nicht serialisieren kann.
- **Gotchas:** `card.ToJson()` kann für ein Modell werfen, das die Bibliothek selbst erzeugt hat – deshalb `try/catch` in `Serialize` (leerer String statt Ausnahme, Knopf verschwindet). `ToJson()` normalisiert den Kopf (`type`, `$schema`, `version`), was für die Wiederverwendung in einem anderen Chat genau richtig ist. `AdaptiveCardItemViewModel` liegt im selben Namespace wie die Blase, der `vm:`-Präfix im XAML reicht also; das ungenutzte `xmlns:acards` ist entfernt.

### [2026-11-11] FIX-CHAT-PICKERS – Leere Auswahlfelder *Reasoning effort* und *Tool calls*
- **Status:** ✅
- **Dateien:** `src/App/ViewModels/ChatViewModel.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1178/1178)
- **Entscheidungen:** `ReloadAgents()` setzt den `SelectedAgent` **innerhalb** des `_isReloadingAgents`-Guards, damit der Wechsel-Handler (`OnSelectedAgentChanged`) nicht feuert. Genau dieser Handler war aber der einzige Pfad, der `RebuildReasoningOptions()` aufrief; `RebuildToolApprovalOptions()` lief ausschließlich in `OnCultureChanged`. Beim Start blieben beide `ObservableCollection` daher leer (Avalonia zeigt dann „No elements“). Der Fix ruft beide Aufbauten am Ende von `ReloadAgents()` auf – damit sind sie im Konstruktor und bei jedem `AgentsChanged` befüllt, ohne dass die Auswahl-Logik doppelt läuft.
- **Gotchas:** Ein Guard um eine Property-Zuweisung schaltet **auch** die Datenbeschaffung ab, die im Change-Handler hängt. Wer eine Liste im Handler füllt, muss sie am Ende des Reloads explizit nachziehen.

### [2026-11-11] 5.10 – Adaptive Cards: tolerante Erkennung
- **Status:** ✅
- **Dateien:** `src/Core/Cards/AdaptiveCardParser.cs`, `tests/AvaloniaAgentWorkspace.Tests/AdaptiveCardParserTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1178/1178, davon 12 neue Parser-Tests)
- **Entscheidungen:** `LooksLikeCard` (verlangte exakt `"type": "AdaptiveCard"`) ist durch `Normalize(json, requireContent)` ersetzt: Der Kopf wird **vor** dem Deserialisieren zurechtgebogen – `type` aus `AdaptiveCard`/`card`/`adaptivecard` (case-insensitive) wird auf `AdaptiveCard` gesetzt, ein fehlendes oder erfundenes `$schema` auf `http://adaptivecards.io/schemas/adaptive-card.json`, eine fehlende/leere `version` auf `1.5`. Unbekannte Top-Level-Felder (z. B. `title`) bleiben stehen und werden von der Bibliothek ignoriert. `Extract` arbeitet jetzt in **einem** sequenziellen Durchlauf: Freitext zwischen Fences wird als Region zusammen gescannt (`ExtractInlineCards` mit `FindObjectEnd`, klammerbilanziert und stringbewusst), damit eine Karte auch **ohne Fence im Fließtext** erkannt wird und Text und Karten in **Dokumentreihenfolge** bleiben. Für Objekte im Fließtext gilt zusätzlich `requireContent` (`body` oder `actions` muss vorhanden sein), damit `{ "type": "card" }` in normaler Prosa kein Fehltreffer wird.
- **Gotchas:** Ein **nicht geschlossener** Fence darf nicht in die Inline-Erkennung rutschen – sonst „verschluckt" der Parser eine Karte, die bewusst als Codeblock gezeigt werden soll (`Extract_UnterminatedFence_KeepsLinesVerbatim`). Der Rest des Dokuments wird in diesem Fall verbatim übernommen. Ungültiges JSON bleibt als Codeblock sichtbar (kein stiller Verlust). Im `AdaptiveCards`-Paket heißt der Textblock `AdaptiveTextBlock`, nicht `TextBlock` (CS0234 in Tests).

### [2026-11-11] 5.4 – Tool-Ausführungs-Logs als Akkordeons
- **Status:** ✅
- **Dateien:** `src/Core/Models/ToolActivity.cs` (neu), `src/Core/Services/ToolActivityScope.cs` (neu), `src/Core/Services/ToolActivityFormatter.cs` (neu), `src/Core/Services/ToolActivityCaptureFilter.cs` (neu), `src/Core/Services/ToolApprovalFunctionFilter.cs`, `src/Core/Services/SemanticKernelService.cs`, `src/Core/Interfaces/ISemanticKernelService.cs`, `src/Core/Models/ChatMessageModel.cs`, `src/App/ViewModels/ToolCallViewModel.cs` (neu), `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/ToolActivityFormatterTests.cs` (neu), `tests/AvaloniaAgentWorkspace.Tests/McpServerServiceTests.cs`, `tests/AvaloniaAgentWorkspace.Tests/PromptVariableResolverTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1166/1166) · `tools/Test-Localization.ps1` ✅ (628 Schlüssel, „Localization check passed.")
- **Entscheidungen:** Der Kanal ist ein `AsyncLocal`-Callback (`ToolActivityScope.Begin(Action<ToolActivity>)`) statt einer Sammlung – nur so kann die Blase einen **laufenden** Eintrag zeigen, der später aktualisiert wird. Der `ToolActivityCaptureFilter` ist **vor** dem Freigabe-Filter registriert (Filter laufen in Registrierungsreihenfolge): dadurch erscheint ein Aufruf schon, während der Nutzer noch gefragt wird, und ein abgelehnter Aufruf läuft trotzdem durch `next(...)` zurück, sodass er über `ToolApprovalFunctionFilter.DeniedResultText` als *abgelehnt* erkannt wird. Parameter und Ergebnis werden von `ToolActivityFormatter` auf 4000 Zeichen gekürzt, damit die Sitzungsdatei lesbar bleibt. Die Logs werden als `ToolCallRecord` in `ChatMessageModel.ToolCalls` mitgespeichert und beim Öffnen einer Sitzung über `RestoreToolCall` wieder aufgebaut (ein wiederhergestellter Aufruf gilt immer als beendet, Dauer gibt es nicht).
- **Gotchas:** `Chat.ToolCall.Result` enthielt bereits Formatargumente (`„{0}" … {1}`) für den Systemhinweis – die Beschriftung im Akkordeon nutzt deshalb den eigenen Schlüssel `Chat.ToolCall.ResultLabel`. `Chat.ToolCall.ImageDelivered` bleibt ein reiner Hinweistext.

### [2026-11-11] 5.13 / 5.14 – Anhänge und Bilder im Chat
- **Status:** ✅
- **Dateien:** `src/Core/Services/ChatAttachmentComposer.cs` (neu), `src/Core/Models/ChatMessageModel.cs`, `src/Core/Interfaces/IFilePickerService.cs`, `src/Core/Services/NullFilePickerService.cs`, `src/App/Services/AvaloniaFilePickerService.cs`, `src/App/ViewModels/ChatAttachmentDraftViewModel.cs` (neu), `src/App/ViewModels/ChatMessageImage.cs`, `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/App/Views/ChatView.axaml.cs`, `src/App/App.axaml.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/ChatAttachmentComposerTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1157/1157) · `tools/Test-Localization.ps1` ✅ (618 Schlüssel, „Localization check passed.")
- **Entscheidungen:** Die Auswahl-Logik (welche Endung ist Bild, welche Text, welche Grenzen) steckt in der UI-freien `ChatAttachmentComposer` in `Core` – dadurch ohne Avalonia testbar. Bilder gehen als `ChatMessageAttachment` an den bestehenden Vision-Pfad in `SemanticKernelService`; Textdateien werden **vorne in den Nachrichtentext** eingebettet (`Chat.Attachment.TextHeader`, gekappt bei 20 000 Zeichen), weil ein zusätzlicher „Textanhang"-Kanal im Kernel unnötig gewesen wäre. Vergrößern eines Bildes passiert **in der Blase** (Umschalten `MaxWidth`/`MaxHeight`) statt in einem eigenen Dialogfenster – kein neues Fenster, kein Fokusverlust. Der Anhängen-Knopf ist an `SupportsVision` des gewählten Modells gebunden; beim Wechsel auf ein „blindes" Modell werden nur die **Bild**-Chips entfernt (Textdateien bleiben sinnvoll) und eine lokalisierte Meldung gezeigt.
- **Gotchas:** In Avalonia 12 ist `DragEventArgs.DataTransfer` ein **synchrones** `IDataTransfer` – `TryGetFiles()` liefert direkt `IStorageItem[]?` (kein `await`), und `DragDropEffects` heißt nicht mehr `DragEffects`. `TryGetLocalPath()` braucht `using Avalonia.Platform.Storage;`, `ClipboardExtensions.TryGetBitmapAsync()`/`TryGetFilesAsync()` brauchen `using Avalonia.Input.Platform;` (sonst greift `AsyncDataTransferExtensions` → CS1929). Handler werden per `DragDrop.AddDragEnterHandler/…` im Code-Behind verdrahtet; `Bitmap.Save(Stream)` schreibt PNG. Siehe `.github/skills/avalonia-agent-workspace/SKILL.md` (Gotchas → Dateien & Bilder).

### [2026-11-11] PLUGIN-OCR, PLUGIN-ARCHIVE, PLUGIN-ENVIRONMENT, PLUGIN-FILEIO-METADATA – Bildtext, Archive, Umgebung, Datei-Metadaten

**Status:** ✅ (Build 0 Fehler, 1131 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „implementiere ein ocr tool. dabei kann ich einfach ein bild im chat oder telegram senden und wird falls kein vision modell aktiv ist mit ocr gemacht oder wenn der nutzer das wünscht. außerdem dateimetadaten tools, archiv und environment lesen“

**Geänderte Dateien:**
`src/Core/Interfaces/IOcrService.cs` (neu), `src/Core/Services/NullOcrService.cs` (neu),
`src/Core/Plugins/BuiltIn/{OcrPlugin,ArchivePlugin,EnvironmentPlugin}.cs` (neu),
`src/Core/Plugins/BuiltIn/FileIOPlugin.cs`, `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`,
`src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/Services/SemanticKernelService.cs`,
`src/Core/Settings/AppSettings.cs`, `src/Core/Localization/Lang/{de,en}.json`,
`src/App/Services/WindowsOcrService.cs` (neu), `src/App/App.axaml.cs`,
`src/App/Views/SettingsView.axaml`, `src/App/ViewModels/SettingsViewModel.cs`,
`src/App/AvaloniaAgentWorkspace.App.csproj`,
`tests/…/{OcrPluginTests,ArchivePluginTests,EnvironmentPluginTests,FileIOToolTests}.cs` (neu),
`tests/…/{BuiltInPluginTests,ToolSafetyTests}.cs`, `.github/skills/avalonia-agent-workspace/SKILL.md`.

**Entscheidungen:**
- **OCR hinter einer Schnittstelle:** `IOcrService` liegt in Core und bleibt portabel; der Host registriert `WindowsOcrService` (`Windows.Media.Ocr`) und gewinnt gegen das in Core per `TryAddSingleton` hinterlegte `NullOcrService`. Core baut damit weiterhin ohne Windows-SDK.
- **Bilder aus Chat und Telegram landen automatisch in OCR:** `SemanticKernelService` prüft beim Anhängen, ob das antwortende Modell Vision hat. Ohne Vision wird der Bildtext per OCR in die Nachricht geschrieben (`Chat.Attachment.ImageText`) statt das Bild roh zu senden; mit Vision geht das Bild wie bisher raus. `AppSettings.OcrImagesAlways` (Schalter in den Einstellungen) schaltet OCR **zusätzlich** ein – dann steht der abgelesene Text auch bei Vision-Modellen neben dem Bild.
- **OCR-Fehler dürfen den Chat nicht abbrechen:** Ein fehlendes Sprachpaket oder ein kaputtes Bild führt zu einem lokalisierten Hinweis, nicht zu einer Exception – `TryOcrAsync` fängt alles außer Abbruch ab.
- **Archive ohne Fremdpaket:** `System.IO.Compression` (zip) und `System.Formats.Tar` + `GZipStream` (tar/tgz) reichen. Pfad-Traversal beim Lesen einzelner Einträge wird über `GetFullPath` + Präfixvergleich verhindert.
- **Umgebungsvariablen maskiert:** Namen mit `KEY`, `TOKEN`, `SECRET`, `PASSWORD`, `PWD`, `CREDENTIAL` werden in der Liste als `***` ausgegeben. `get_environment_variable` liefert den echten Wert nur bei exakter Namensnennung – so kann der Agent arbeiten, ohne dass Geheimnisse versehentlich im Verlauf landen.
- **Datei-Metadaten statt Volltext:** `get_file_info` meldet Größe, Endung, Zeitstempel und – nur bei Textdateien – die Zeilenzahl. `get_file_hash` erlaubt Vergleich zweier Dateien ohne Inhalt; die Antwort ist `algo:hex`, ein unbekannter Algorithmus ergibt einen Hinweis statt einer Exception. `diff_files` listet nur die abweichenden Zeilen mit `-`/`+`.
- **Werkzeugnamen ohne Schreib-Verb:** Alle neuen Funktionen beginnen mit `read_`/`list_`/`get_`/`find_`/`diff_`, damit `ToolSafety.IsReadOnly` sie ohne Rückfrage durchlässt.

**Gotchas:**
- **Windows-TFM in der App:** `Windows.Media.Ocr` gibt es nur im Windows-Zielframework. Die App zielt jetzt auf `net10.0-windows10.0.19041.0` mit `EnableWindowsTargeting`, `RuntimeIdentifiers` ist auf `win-x64` festgenagelt (die Targets aus `MrtCore.PriGen.targets` setzen sonst `win10-*`-RIDs, die der SDK nicht mehr kennt – NETSDK1083).
- **`Microsoft.WindowsAppSDK` als reine `PackageReference` mit `ExcludeAssets="all"`:** Das Paket kommt transitiv über Iciclecreek → LibVLCSharp und zieht MSBuild-Targets mit, die `Microsoft.Build.AppxPackage.dll` aus Visual Studio erwarten (MSB4062). Die direkte Referenz ohne Assets unterdrückt den Import, ohne die Laufzeit zu ändern.
- Die OCR-Engine muss zuerst `AvailableRecognizerLanguages` befragen; auf Systemen ohne Sprachpaket meldet `IsSupported == false` und das Plugin antwortet mit `Plugin.BuiltIn.Ocr.NotSupported` statt zu scheitern.
- Bildgröße und Kantenlänge sind gedeckelt (20 MB, 1600 px), sonst kostet ein Screenshot eines 4K-Monitors mehr Tokens als die eigentliche Frage.
- `Test-Localization.ps1` meldet `Plugin.BuiltIn.Archive.ReadFailed` und `Plugin.BuiltIn.Ocr.CaptureFailed` als „nie referenziert“, obwohl beide über `Text("…")` benutzt werden – bekannte Erkennungslücke des Skripts, kein Fehler.

### [2026-11-11] PLUGIN-GREP – Werkzeug „Textsuche“ (grep)

**Status:** ✅ (Build 0 Fehler, 1075 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „implementiere ein grep tool“ – der Agent soll Inhalte finden (`wo wird X benutzt?`), statt Dateinamen zu raten oder ganze Dateien zu lesen. `FileIO.search_files` konnte das nur grob (1 Deckel, keine Kontextzeilen, kein Datei- oder Zählmodus, keine Ignorier-Ordner).

**Geänderte Dateien:** `src/Core/Plugins/BuiltIn/GrepPlugin.cs` (neu), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/GrepPluginTests.cs` (neu), `tests/…/BuiltInPluginTests.cs`, `.github/skills/avalonia-agent-workspace/SKILL.md`.

**Entscheidungen:**
- **Eigenes Plugin statt `search_files` umbauen:** `search_files` ist Bestand (Doku, `ToolSafetyTests`, Agent-Karten) und bleibt als schnelle Einzel-Suche erhalten; `Grep` ist der ausführliche Weg. Beide teilen dieselbe Wurzel (`{data dir}/workspace`) und dieselbe `ResolvePath`/`IsInsideRoot`-Absicherung, damit kein Pfad entkommt.
- **Drei Blickwinkel statt einem Mega-Werkzeug:** `grep_search` liefert `pfad:zeile: text` (mit optionalen Kontextzeilen), `grep_list_files` nur die betroffenen Dateien, `grep_count` Treffer pro Datei absteigend plus Summenzeile. Die Werkzeugbeschreibung sagt dem Modell, wann welches passt – kleinere Antworten, weniger Tokens.
- **Suchsemantik:** Standard ist ein regulärer Ausdruck mit `IgnoreCase` + `CultureInvariant` und 2 s Timeout; `literal: true` schaltet auf `Regex.Escape`, `wholeWord: true` klammert `\b(?:…)\b`. Ein ungültiger Ausdruck wird **abgefangen** und als lokalisierter Hinweis zurückgegeben (`Plugin.BuiltIn.Grep.InvalidPattern`) – eine Exception würde den ganzen Tool-Call abbrechen.
- **Rauschen weglassen:** `bin`, `obj`, `node_modules`, `.git`, `dist`, `target`, `.venv`, `__pycache__` usw. werden nicht betreten; Binärdateien werden über ein Null-Byte in den ersten 4 KB erkannt, Dateien über 2 MB übersprungen. Ergebnis: Treffer, die man wirklich lesen will.
- **Namen wieder ohne Schreib-Verb:** `grep_search` (Token `search`), `grep_list_files` (`list`), `grep_count` (`count`). `grep` allein stünde in keiner Erlaubnisliste von `ToolSafety` und würde nachfragen.

**Gotchas:**
- Der Deckel liegt bei 60 Treffern (Standard 30); bei Kürzung beginnt die Antwort mit einem lokalisierten Hinweis, damit das Modell die Suche eingrenzen kann statt sie für vollständig zu halten.
- `grep_count` zählt **alle** Treffer, auch wenn die Dateiliste gekürzt wird – sonst wären die Zahlen falsch.
- Die Wurzel-Ermittlung läuft über `Path.GetFullPath`; `path: "../.."` endet in `Plugin.BuiltIn.Grep.ScopeDenied` statt in einer `UnauthorizedAccessException`.
- `FileSystemName.MatchesSimpleExpression` liegt in `System.IO.Enumeration` – ohne das `using` bricht der Build mit CS0103.

### [2026-11-11] PLUGIN-INSTALLED-PROGRAMS-SEARCH – Mehrwortsuche und Vorschläge

**Status:** ✅ (Build 0 Fehler, 1056 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „macht es sinn auch string tools zu verfügung zu stellen? also dass ich zb nach konkreten programmen fragen kann?“ – ein zusätzliches Werkzeug wäre Duplikat, die **Suche im bestehenden Werkzeug** war nur zu streng: Teilstrings mussten als ein Block vorkommen.

**Geänderte Dateien:** `src/Core/Plugins/BuiltIn/InstalledProgramsPlugin.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/InstalledProgramsPluginTests.cs`.

**Entscheidungen:**
- **Kein zweites Werkzeug:** Jede zusätzliche Funktion kostet Kontext und verwirrt die Werkzeugauswahl. `filter` bleibt der einzige Einstieg, kann aber jetzt mehrere Wörter enthalten – **alle** müssen in Name oder Herausgeber vorkommen, Reihenfolge egal (`"photoshop adobe"` findet `Adobe Photoshop 2024`).
- **Trenner werden ignoriert:** `Tokenize` splittet an Leerzeichen, Bindestrich, Punkt, Klammer usw., damit `"7 zip"` das Programm `7-Zip 24.09 (x64)` findet.
- **Recovery bei Fehlversuch:** Findet nichts, werden bis zu 5 Namen mit Teilübereinstimmung (Token-Treffer absteigend, kürzere Namen zuerst) als „Ähnliche Einträge“ gemeldet (`Plugin.BuiltIn.InstalledPrograms.Suggestions`). Das Modell kann dann gezielt nachfassen, statt blind zu raten.

**Gotchas:**
- Die Vorschlagszeile erscheint **nur**, wenn ein Wort mindestens einmal passt. Passt gar nichts, bleibt es bei `NoMatch` – sonst würde jede Fantasieabfrage eine Zufallsliste liefern.

### [2026-11-11] PLUGIN-INSTALLED-PROGRAMS – Werkzeug „installierte Programme“

**Status:** ✅ (Build 0 Fehler, 1053 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „implementiere ein tool was die liste aller installierten programme anzeigen kann“ – der Agent soll „ist X installiert?“ selbst beantworten können, statt den Benutzer in die Windows-Einstellungen zu schicken.

**Geänderte Dateien:** `src/Core/Interfaces/IInstalledProgramProvider.cs` (neu), `src/Core/Services/SystemInstalledProgramProvider.cs` (neu), `src/Core/Plugins/BuiltIn/InstalledProgramsPlugin.cs` (neu), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/InstalledProgramsPluginTests.cs` (neu), `tests/…/BuiltInPluginTests.cs`.

**Entscheidungen:**
- **Registry statt WMI:** `Win32_Product` löst bei jeder Abfrage eine MSI-Konsistenzprüfung aus (Sekunden bis Minuten, verändert Rechnerzustand). Gelesen werden stattdessen `SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall` aus HKLM 64/32 und HKCU (Default/32) – schnell und ohne Nebenwirkung.
- **Filtern wie die Systemsteuerung:** Einträge ohne `DisplayName`, `SystemComponent=1`, `ParentKeyName` (Patches) und `ReleaseType` Security Update/Update Rollup/Hotfix/ServicePack/Update fallen weg; Duplikate aus 32-/64-Bit-Sicht werden über Name+Version zusammengeführt.
- **Host-Fähigkeit als Interface:** `IInstalledProgramProvider` trennt Plugin und Datenquelle (wie `IProcessSnapshotProvider`) – Tests speisen eine feste Liste, andere Plattformen bekommen eine leere Antwort statt einer Ausnahme. Registriert per `TryAddSingleton`, damit die App-Schicht überschreiben kann.
- **Name bewusst ohne Schreib-Verb:** `list_installed_programs` enthält nur die Token `list`/`installed`/`programs`; `install` steht in der Verbotsliste von `ToolSafety`, `installed` nicht. Damit ist das Werkzeug **automatisch als nur lesend** eingestuft und läuft ohne Freigabedialog.
- **Kontext schonen:** Standard 40 Zeilen, harter Deckel 120; bei Kürzung beginnt die Antwort mit dem lokalisierten Hinweis, wie viele Programme verborgen wurden. `filter` sucht in Name **und** Herausgeber.

**Gotchas:**
- Die Registrierung ist Windows-only (`RegistryKey` ist `[SupportedOSPlatform("windows")]`) – der `OperatingSystem.IsWindows()`-Guard steht deshalb **vor** jedem Zugriff, sonst warnt CA1416.
- `Plugin.BuiltIn.InstalledPrograms.*` erscheinen in `Test-Localization.ps1` als „defined but never referenced“ (INFO): die Schlüssel werden im Plugin zusammengesetzt, genau wie bei `Processes`/`Notes` – kein Fehler.

### [2026-11-08] SETTINGS-TOOL-GROUPS – Werkzeugliste nach Plugins gruppiert, eingeklappt

**Status:** ✅ (Build 0 Fehler, 1043 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „in der tool ansicht sollen die builtins gruppiert sein und standardmäßig eingeklappt sein“ – der flache Katalog wuchs mit jedem Plugin unübersichtlich.

**Geänderte Dateien:** `src/App/ViewModels/ToolApprovalGroupViewModel.cs` (neu), `src/App/ViewModels/ToolApprovalsViewModel.cs`, `src/App/ViewModels/ToolApprovalItemViewModel.cs`, `src/App/Views/ToolApprovalsView.axaml`, `src/Core/Localization/Lang/{de,en}.json`.

**Entscheidungen:**
- **Gruppe = Plugin:** `ToolApprovalGroupViewModel` hält den Plugin-Namen, die Zeilen und `IsExpanded` (Standard `false`). Die Reihenfolge folgt dem ersten Auftreten in den Kernel-Registrierungen, damit die eingebauten Plugins oben bleiben.
- **Kopfzeile verrät den Inhalt:** Neben dem Plugin-Namen steht die lokalisierte Anzahl (`Settings.Tools.GroupCount`, `{0} Werkzeuge`), sonst wäre eine eingeklappte Gruppe nichtssagend.
- **Aufklappzustand überlebt das Neuladen:** `RefreshRegisteredTools` merkt sich die offenen Plugin-Namen und stellt sie nach dem Neuaufbau wieder her (Aktualisieren und Sprachwechsel klappen nichts zu).
- **Badge-Text wandert ins Zeilen-ViewModel:** `ToolApprovalItemViewModel.ReadOnlyLabel` ersetzt die `$parent[ItemsControl]`-Bindung – in der verschachtelten Vorlage (ItemsControl in Expander) würde sie auf das Gruppen-ViewModel zeigen.

**Gotchas:**
- `ToolApprovalItemViewModel` braucht jetzt `ILocalizationService` im Konstruktor; Test-Fakes, die die Zeile von Hand bauen, müssen ihn mitgeben.
- Bilder der Kopfzeile: `Expander.HorizontalContentAlignment="Stretch"` ist nötig, sonst stehen die Zeilen nicht in voller Breite.

### [2026-11-11] SETTINGS-TOOL-PAGE – Nur-Lese-Werkzeuge ohne Rückfrage, Werkzeug-Seite als eigener Unterpunkt

**Status:** ✅ (Build 0 Fehler, 1043 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „readonly tools sollten standardmäßig allowed sein. außerdem die ui zum approven in ein eigenen unterpunkt von settings“ – Lesezugriffe sollen den Benutzer nicht mehr unterbrechen, und die gesamte Werkzeug-Oberfläche gehört nicht mehr in die allgemeinen Einstellungen.

**Geänderte Dateien:** `src/Core/Models/ToolSafety.cs` (neu), `src/Core/Models/ToolCatalogEntry.cs`, `src/Core/Models/ToolApprovalPolicy.cs`, `src/Core/Services/SemanticKernelService.cs`, `src/Core/Services/ToolApprovalFunctionFilter.cs`, `src/App/ViewModels/ToolApprovalsViewModel.cs` (neu), `src/App/ViewModels/ToolApprovalItemViewModel.cs`, `src/App/Views/ToolApprovalsView.axaml` + `.axaml.cs` (neu), `src/App/Views/SettingsView.axaml`, `src/App/ViewModels/SettingsViewModel.cs`, `src/App/ViewModels/MainViewModel.cs`, `src/App/Views/MainWindow.axaml`, `src/App/App.axaml.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/ToolSafetyTests.cs` (neu), `tests/…/ToolApprovalTests.cs`.

**Entscheidungen:**
- **Klassifikation am Namen, nicht an Metadaten:** Weder `[KernelFunction]` noch MCP liefern ein Schreib-Flag (`readOnlyHint` wird von `McpToolDescriptor` nicht durchgereicht), und fremde NuGet-Plugins lassen sich nicht ändern. `ToolSafety.IsReadOnly` zerlegt deshalb den Funktionsnamen (Plugin-Präfix ab, Camel-Humps und Trennzeichen als Token) und wertet eine Erlaubnisliste (lesen/abrufen/suchen/…) gegen eine übersteuernde Verbotsliste (schreiben/löschen/senden/…) aus. Unbekannte Namen bleiben gesperrt und fragen weiter – lieber einmal zu viel nachfragen.
- **Nur-Lese heißt in jeder Stufe ohne Rückfrage:** Die Prüfung sitzt in `ToolApprovalPolicy.NeedsApproval(... , isReadOnly)` vor dem Stufen-Schalter. „Manuell“ bedeutet damit „alles nachfragen, was etwas verändern kann“.
- **Verwaltung umgezogen statt dupliziert:** Katalog und Freigabenliste wandern unverändert in `ToolApprovalsViewModel`; `SettingsViewModel` gibt `IToolApprovalService`/`ISemanticKernelService` ab. Die Freigabe-Befehle aktualisieren zusätzlich den Katalog, damit beide Listen nie auseinanderlaufen.
- **Nur-Lese-Zeilen sind fest angehakt und nicht schaltbar:** `IsEditable`/`IsReadOnly` steuern `IsEnabled` des Kontrollkästchens; ein Badge (`Settings.Tools.ReadOnly`) erklärt, warum.
- **Keine Schlüssel-Umbenennung:** Die bestehenden `Settings.Tools.*`/`Settings.ToolApprovals.*` wandern mit auf die neue Seite, nur `Nav.Settings.Tools`, `Settings.Tools.Title/Description/ReadOnly` kamen hinzu.

**Gotchas:**
- Der Freigabe-Filter prüfte im Test bisher `FileIO.read_file` – unter der neuen Klassifikation wäre der Probe-Aufruf stillschweigend erlaubt gewesen. Der Probe heißt jetzt `write_file`, ein zweiter Probe (`read_file`) deckt den neuen Pfad ab.
- `ToolCatalogEntry` bekam einen vierten Positionsparameter (`IsReadOnly`); Test-Fakes, die den Record von Hand bauen, brauchen ihn.
- `SettingsView.axaml` enthält nach dem Umzug keine Werkzeug-Abschnitte mehr; die Bindungen der neuen Seite zeigen auf `ToolApprovalsViewModel`, die `$parent[ItemsControl]`-Bindungen mussten entsprechend umgeschrieben werden.

### [2026-11-11] SETTINGS-TOOL-CATALOG – Werkzeugkatalog mit Schaltern in den Einstellungen

**Status:** ✅ (Build 0 Fehler, 1001 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „ich möchte unter settings eine ui haben, wo ich alle tools sehe die registriert sind und diese global aktivieren kann“ – die bisherige Verwaltung listete nur bereits erteilte Freigaben und verlangte den Namen `Plugin.Funktion` von Hand.

**Geänderte Dateien:** `src/Core/Models/ToolCatalogEntry.cs` (neu), `src/Core/Interfaces/ISemanticKernelService.cs`, `src/Core/Services/SemanticKernelService.cs`, `src/App/ViewModels/ToolApprovalItemViewModel.cs` (neu), `src/App/ViewModels/SettingsViewModel.cs`, `src/App/Views/SettingsView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/McpServerServiceTests.cs`, `tests/…/PromptVariableResolverTests.cs`, `tests/…/DynamicPluginLoaderTests.cs`.

**Entscheidungen:**
- **Katalog kommt aus dem Kernel selbst:** `ISemanticKernelService.RegisteredTools` liest die registrierten `KernelPlugin`-Instanzen. Damit erscheinen eingebaute Plugins, Plugin-Pakete und MCP-Werkzeuge ohne eigene Registrierung, und die Liste ist immer deckungsgleich mit dem, was das Modell wirklich aufrufen kann.
- **Name wie im Filter:** Der Katalogeintrag wird genau so gebildet wie `ToolApprovalFunctionFilter.GetFunctionName` (`Plugin.Funktion`). Eine Freigabe aus dem Schalter trifft deshalb sicher.
- **Sortiert und ohne Duplikate:** Der Dienst sortiert nach Funktionsnamen, damit die Liste bei jedem Öffnen gleich aussieht.
- **Schalter schreibt sofort:** `ToolApprovalItemViewModel.IsAllowed` ruft beim Umschalten direkt `GrantGlobally`/`RevokeGlobal`. Ein `_isInitializing`-Flag verhindert, dass das Aufbauen der Liste die Einstellungsdatei beschreibt.
- **Zwei Sichten bleiben synchron:** `SettingsViewModel` hört auf `PropertyChanged` der Zeilen und aktualisiert die Liste der dauerhaften Freigaben mit. Die manuelle Eingabe bleibt als Notausgang für Namen erhalten, die (noch) nicht registriert sind.
- **`RefreshToolsCommand`:** Nach dem Laden eines Plugin-Pakets lässt sich der Katalog ohne Neustart neu lesen.

**Gotchas:**
- Ein Test-Double von `ISemanticKernelService` muss `RegisteredTools` mitliefern, sobald es die Schnittstelle implementiert – zwei Fakes in den Tests waren anzupassen.
- `KernelPlugin` ist `IEnumerable<KernelFunction>`; die Beschreibung steht in `function.Description`, der Plugin-Name in `function.Metadata.PluginName` (kann leer sein, dann gilt `plugin.Name`).

### [2026-11-11] TELEGRAM-APPROVAL-NODONE – Freigabeantwort nennt die Entscheidung

**Status:** ✅ (Build 0 Fehler, 1001 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „außerdem soll bei approvals kein done geantwortet werden“ – nach jeder Freigabe erschien im Chat „Erledigt.“, unabhängig davon, welcher Knopf gedrückt wurde.

**Geänderte Dateien:** `src/Telegram/TelegramBridge.cs` (`AskApprovalAsync`, neu `DescribeDecision`), `src/Core/Localization/Lang/{de,en}.json`.

**Entscheidungen:**
- **Die Entscheidung wird gemerkt:** `AskApprovalAsync` hält die Antwort in einer lokalen Variable, bevor `finally` die Nachricht bearbeitet – vorher war sie im `finally` nicht mehr bekannt.
- **Fünf Ergebnis-Texte statt einem:** `Telegram.Approval.Result.Once/Session/Always/Denied/Timeout` sagen, was passiert ist; der Timeout-Text erklärt, dass nichts ausgeführt wurde.
- **`Telegram.Approval.Answered` entfällt** aus beiden Katalogen – ein toter Schlüssel wäre nur noch Rauschen.

**Gotchas:**
- `finally` läuft vor dem `return` des `await`-Ergebnisses, deshalb muss die Zuweisung an `decision` *vor* dem `return` stehen; ein `return await …` ohne Zuweisung hätte weiter den Timeout-Text gezeigt.
- Die Toast-Meldung (`Telegram.Approval.Recorded*`) bleibt unverändert – sie ist eine kurze Quittung, die Nachricht selbst trägt jetzt den Inhalt.

### [2026-11-11] TOOL-APPROVAL-GLOBAL – Werkzeug-Freigaben dauerhaft erteilen

**Status:** ✅ (Build 0 Fehler, 1000 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „dass tool approvals global sein können, z. B. dass ich Screenshots immer erlaube" – bisher galt eine Freigabe nur für eine Sitzung und nur bei `AllowForSession`. Jetzt gibt es eine dauerhafte, app-weite Freigabe je Funktion.

**Geänderte Dateien:** `src/Core/Models/ToolApprovalChoice.cs` (`AllowAlways`), `src/Core/Models/AppSettings.cs` (`GlobalToolApprovals`), `src/Core/Interfaces/IToolApprovalService.cs`, `src/Core/Services/ToolApprovalService.cs`, `src/Core/Services/ToolApprovalFunctionFilter.cs`, `src/App/ViewModels/ToolApprovalDialogViewModel.cs`, `src/App/Services/PleasantToolApprovalPrompt.cs`, `src/App/ViewModels/SettingsViewModel.cs`, `src/App/Views/SettingsView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/ToolApprovalTests.cs`.

**Entscheidungen:**
- **Dauerhafte Freigabe liegt in den Einstellungen** (`AppSettings.GlobalToolApprovals`), nicht in der Sitzung – nur so überlebt sie den Neustart und gilt für jeden Agenten.
- **Vorrang vor der Stufe:** `IsGrantedGlobally` wird vor der Stufenprüfung ausgewertet. `Manual` fragt also nicht mehr nach, sobald die Funktion dauerhaft erlaubt ist.
- **`ToolApprovalService` nimmt die Einstellungen optional:** ohne `IAppSettingsService` (Tests, Headless-Hosts) funktioniert alles weiter, nur ohne Persistenz.
- **Verwalten statt nur erteilen:** Die Einstellungen listen die dauerhaften Freigaben auf und erlauben das Entziehen; ein Freigabe-Name muss die Form `Plugin.Funktion` haben.
- **`ToolTip.Tip` im Objekt-Initialisierer ist ungültig** – die Zuweisung erfolgt über `ToolTip.SetTip(control, text)`.

**Gotchas:**
- `GlobalApprovalStatus` hat keinen Setter für die Sichtbarkeit; `HasGlobalApprovalStatus` wird über den `partial void OnGlobalApprovalStatusChanged`-Hook aktualisiert.
- Der Status-Text wird über einen gespeicherten Schlüssel neu erzeugt, damit er beim Sprachwechsel mitgeht.

### [2026-11-11] TELEGRAM-APPROVAL-ALWAYS – Werkzeuge im Telegram-Chat dauerhaft erlauben

**Status:** ✅ (Build 0 Fehler, 1000 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „im telegram gab es keine option um tools immer zu erlauben" – die Inline-Tastatur der Freigabe kannte nur *Einmal*, *Sitzung* und *Ablehnen*. Jetzt gibt es dort auch *Immer erlauben*.

**Geänderte Dateien:** `src/Telegram/TelegramBridge.cs` (`AskApprovalAsync`, `HandleCallbackAsync`), `src/Core/Localization/Lang/{de,en}.json`.

**Entscheidungen:**
- **Kein neuer Dienst:** Der vierte Knopf schickt `ta:{key}:always`; der Callback mappt auf `ToolApprovalChoice.AllowAlways`, und der bereits vorhandene `ToolApprovalFunctionFilter` persistiert die Freigabe über `GrantGlobally`. Telegram braucht daher keine eigene Verwaltung.
- **Eigene Bestätigung:** `Telegram.Approval.RecordedAlways` weist darauf hin, dass die Freigabe in den Einstellungen entzogen werden kann – sonst wirkt der Knopf wie eine reine Sitzungsfreigabe.
- **Kein Test angepasst:** `TelegramSupportTests` prüft nur, dass das Payload-Format `ta:abc:once` JSON-Parsing übersteht; die Knopfanzahl wird nirgends geprüft.

**Gotchas:**
- Die Bestätigung wird über `choice` gewählt, nicht über einen zweiten Aufruf von `IsGrantedGlobally` – der Callback kennt die Nutzerentscheidung direkt, und der abgelaufene Fall (`answered == false`) bleibt davon unberührt.

### [2026-11-11] FIX-AUTOPILOT-IMG – Screenshot im Autopilot kommt beim Benutzer an

**Status:** ✅ (Build 0 Fehler, 994 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** „das bild kommt niemals im chat an“ – der Screenshot erreichte die Chat-Blase nie. Ursache: `WindowContextPlugin.GuardedCaptureAsync` verweigerte im `Autopilot` die Aufnahme komplett und lieferte nur einen Hinweistext an das Modell. Beide Sitzungen des Benutzers liefen in `Autopilot`, also wurde nie ein Bild erzeugt (die Anhang-Ablage existierte nachweislich nicht einmal).

**Geänderte Dateien:** `src/Core/Plugins/BuiltIn/WindowContextPlugin.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/BuiltInContextPluginTests.cs`, `tests/…/ToolImageCaptureTests.cs`.

**Entscheidungen:**
- **Kein Verweigern mehr:** Im `Autopilot` wird aufgenommen. Das Bild geht **ausschließlich** an den Benutzer (`ToolImageScope.Publish`), das Modell bekommt nur einen Satz (`Plugin.BuiltIn.Window.SentToUserAutopilot`). Damit bleibt die Privatsphäre-Absicht erhalten („niemand hat zugestimmt, also verlässt nichts das Gerät“), ohne die Funktion unbenutzbar zu machen – `Autopilot` heißt ja „Werkzeuge laufen ohne Nachfrage“.
- **Reihenfolge im Guard:** erst `IsSupported`, dann Aufnahme, dann Verteilung (`localOnly` → `Publish`, sonst Vision-Prüfung). Der alte Kommentar „refuse cheap first“ entfällt, weil es keine Verweigerung mehr gibt.
- **Schlüssel ersetzt:** `Plugin.BuiltIn.Window.ApprovalRequired` → `Plugin.BuiltIn.Window.SentToUserAutopilot` (de + en), da der alte Text eine Sperre beschrieb, die es nicht mehr gibt.
- **Regressionstest:** `WindowPlugin_DeliversScreenshotToUserOnlyInAutopilot` prüft, dass im `Autopilot` aufgenommen *und* ein `ToolImage` in den Sink gelegt wird; `CaptureFilterRunsForDirectFunctionInvocation` sichert, dass `IFunctionInvocationFilter` auch bei `KernelFunction.InvokeAsync` (dem Pfad für als Text geschriebene Aufrufe) läuft.

**Gotchas:**
- **Leere Anhang-Ablage ist ein Beweis:** Fehlt `<data dir>/attachments` komplett, wurde nie ein Bild gespeichert – die Ursache liegt dann *vor* `AttachToolImagesAsync` (Plugin, Sink oder Freigabemodus), nicht in der Ablage.
- **Freigabemodus ist persistiert:** `ChatSession.ToolApprovalMode` steht in `chat-sessions.json`; bei „Bild kommt nicht an“ zuerst dort nachsehen (`Autopilot` = kein Modellbild).
- `ToolApprovalScope.Current` ist nur innerhalb eines Requests gesetzt; ein Test ohne Scope verhält sich wie `Manual`.

### [2026-11-11] TEXT-TOOLCALL – als Text geschriebene Werkzeugaufrufe ausführen

**Status:** ✅ (Build 0 Fehler, 993 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Ein lokales Modell antwortete auf „mache ein Screenshot“ mit `{ "name": "Window_screenshot", "arguments": { "monitor": 0 } }` als **Text**. Der native Werkzeugkanal blieb leer, also wurde nichts ausgeführt und der Benutzer bekam rohes JSON zu sehen.

**Geänderte Dateien:** `src/Core/Services/TextualToolCall.cs` (neu), `src/Core/Services/SemanticKernelService.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/TextualToolCallParserTests.cs` (neu).

**Entscheidungen:**
- **Erkennung statt Prompt-Trick:** `TextualToolCallParser` liest einen Aufruf aus dem Antworttext (flaches `name`/`arguments`, verschachteltes `function`-Objekt, ```` ```json ````-Zaun und `<tool_call>`-Tags). Die Anweisung im Systemprompt bleibt unverändert – Modelle, die den Werkzeugkanal korrekt nutzen, werden nicht berührt.
- **Nur der Anfang zählt:** Geprüft wird ausschließlich der Anfang der Antwort. Ein Aufruf, der hinter erklärendem Text steht, bleibt Text – sonst würden Beispiele aus Erklärungen ausgeführt.
- **Ausführung über den Kernel:** `TryRunTextualToolCallAsync` löst den Namen gegen die registrierten Plugins auf (`Window_screenshot`, `Window.screenshot`, `Window-screenshot`, `screenshot`), übernimmt nur deklarierte Parameter und ruft die Funktion normal auf. Damit greifen Freigabe-Filter und Bild-Sink genau wie bei einem nativen Aufruf. Das Ergebnis geht als **User**-Nachricht (`Chat.ToolCall.Result`) zurück in die Konversation, danach wird erneut gefragt.
- **Streaming hält zurück:** Die ersten Zeichen einer Antwort werden nicht sofort angezeigt, sondern gepuffert, solange `CouldStillBecomeToolCall` zustimmt. Erst wenn feststeht, dass kein Aufruf daraus wird, fließt der Text normal. So blitzt kein JSON in der Blase auf.
- **Rundenlimit `MaxTextualToolCallRounds = 3`:** Danach gilt der Text als Antwort. Ein Modell, das denselben Aufruf endlos wiederholt, hängt sonst in einer Endlosschleife.
- **Bild-Ergebnisse werden beschrieben:** Ein `ImageContent` aus dem Aufruf geht über den Bild-Sink an den Benutzer; dem Modell wird nur der Hinweis `Chat.ToolCall.ImageDelivered` gemeldet, weil es das Bild nicht lesen kann.

**Gotchas:**
- `CreateArguments` darf **nicht** `static` sein, obwohl es nur rechnet: der `catch` protokolliert, und `_logger` ist ein Instanzfeld.
- Ohne Parameterprüfung gegen `function.Metadata.Parameters` bricht ein vom Modell erfundenes Feld die Invocation ab.
- Beim Aufräumen der Bilder gilt weiter: `Publish` und `ToolImageCaptureFilter` dürfen dasselbe Bild nicht doppelt in den Sink legen – hier entsteht nur dann ein `ImageContent`, wenn der Filter ihn auch einsammelt.

### [2026-11-11] IMG-NOVISION – Bilder ohne Vision-Modell an den Benutzer

**Status:** ✅ (Build 0 Fehler, 974 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Ein Modell ohne Bildverständnis konnte bisher keine Bilder liefern – der Screenshot-Guard verweigerte den Dienst komplett. Verlangt war: das Modell darf Bilder an den Benutzer schicken, auch wenn es sie selbst nicht lesen kann.

**Geänderte Dateien:** `src/Core/Services/ToolImageScope.cs`, `src/Core/Services/ModelVisionScope.cs` (neu), `src/Core/Services/SemanticKernelService.cs`, `src/Core/Plugins/BuiltIn/WindowContextPlugin.cs`, `src/Core/Plugins/BuiltIn/FileIOPlugin.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/…/ToolImageCaptureTests.cs`, `tests/…/BuiltInContextPluginTests.cs`, `tests/…/BuiltInPluginTests.cs`.

**Entscheidungen:**
- **Direkter Versandweg:** `ToolImageScope.Publish(byte[], mimeType, fileName)` legt ein `ToolImage` in den Sink des laufenden Requests – unabhängig davon, was die Kernel-Funktion zurückgibt. Fehlt der Sink (z. B. MCP-Aufruf), liefert die Methode `false` und das Werkzeug kann das melden.
- **Screenshot ohne Vision:** `WindowContextPlugin.GuardedCaptureAsync` nimmt erst auf und entscheidet dann: mit Vision wie bisher `ImageContent` (Filter sammelt es ein), ohne Vision `Publish` + reiner Text („an den Benutzer gesendet, beschreibe den Inhalt nicht“). Der Text statt Bild ist wichtig, weil Provider ohne Bildunterstützung die Anfrage sonst ablehnen.
- **Antwortendes Modell statt Profil:** Neuer Request-Scope `ModelVisionScope` (AsyncLocal) wird in `SendAsync`/`StreamAsync` aus `ResolveAnswerModel(agent)` gesetzt. Das Plugin fragt zuerst diesen Scope, dann den DI-Callback (Profil-Modell), zuletzt `true`. Damit sind Werkzeug und Chat-Bildpfad derselben Regel unterworfen.
- **`send_image` im `FileIO`-Plugin:** schickt eine Bilddatei aus dem Arbeitsverzeichnis (PNG/JPG/GIF/WEBP/BMP, max. 20 MB) an den Benutzer und funktioniert mit jedem Modell. Deckt „schick mir das Diagramm“ ab, ohne dass ein Vision-Modell nötig ist.
- **Schlüssel `Plugin.BuiltIn.Window.VisionRequired` entfernt:** ersetzt durch `Window.SentToUser` und `Window.DeliveryUnavailable`; neue FileIO-Schlüssel `ImageSent`, `ImageNotFound`, `NotAnImage`, `ImageTooLarge`, `ImageDeliveryUnavailable` (de + en).

**Gotchas:**
- `AsyncLocal`-Werte müssen im `Begin` **gesetzt** werden – ein `Scope`-Konstruktor, der nur den vorherigen Wert merkt, läuft still ins Leere (Test schlug mit `Current == null` fehl).
- `Publish` und der Capture-Filter dürfen nicht beide greifen: bei Vision wird nur `ImageContent` zurückgegeben, ohne Vision nur `Publish`.
- Ohne Sink (MCP-Adapter) ist ein Bild nicht zustellbar; das Werkzeug antwortet dann mit `…DeliveryUnavailable` statt zu werfen.

### [2026-11-11] FIX-VISIONGATE – Bilder gehen an das Modell, das antwortet

**Status:** ✅ (Build 0 Fehler, 967 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Ein in den Chat gezogenes Bild wurde vom Modell mit „image cannot be displayed here“ quittiert, obwohl ein bildfähiges Modell gewählt war. Ursache war nicht die Übertragung, sondern das Gate davor.

**Geänderte Dateien:** `src/Core/Services/SemanticKernelService.cs`.

**Ursache:** `AddUserMessage` entschied über `SupportsVision()`, und das fragte ausschließlich den Snapshot zu `IModelProviderCatalog.ActiveProfile.Model`. Der Request kann aber ein anderes Modell nutzen: `AgentConfig.Model` trägt zusätzlich den Modell-Override der Sitzung aus dem Modellwähler (`ChatViewModel.ResolveRequestAgent`). Wer im Chat ein bildfähiges Modell auswählte, bekam deshalb weiterhin den Platzhalter „das aktive Modell kann keine Bilder lesen“ statt des Bildes.

**Entscheidungen:**
- **Ein Blick auf das antwortende Modell:** `ResolveAnswerModel(agent)` bestimmt das effektive Modell (Agent-Modell, sonst Profil-Modell); `BuildChatHistory` reicht es an `AddUserMessage(…, answerModel)` und `SupportsVision(modelId)` weiter. Damit gilt dieselbe Reihenfolge wie in `CreateExecutionSettings`.
- **Kein Raten aus dem Namen:** Ein unbekanntes Modell bleibt weiterhin „kann keine Bilder“ – die Regel aus `ModelCapabilities` („nicht vom Namen raten“) wird bewusst nicht aufgeweicht.

**Gotchas:**
- Die Vision-Prüfung muss zur Modellwahl passen, sonst zeigt die Modellliste ein Vision-Abzeichen, während der Chat das Bild wegwirft.
- Der Guard des Plugins `Window` (`supportsVision`) bekommt keinen Request-Kontext und prüft deshalb weiterhin das Profil-Modell – dort ist es eine Vorab-Sicherung, kein Gate über die tatsächliche Anfrage.

### [2026-11-11] TOOL-IMG – Bilder aus Werkzeug-Ergebnissen beim Benutzer anzeigen

**Status:** ✅ (Build 0 Fehler, 967 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Sagt der Benutzer „mache ein Screenshot“, antwortet das Modell nur mit „done“ – das Bild blieb im Modellkontext. Jetzt landet es sichtbar beim Benutzer: als Bild in der Antwort-Blase und als Foto im Telegram-Chat.

**Geänderte Dateien:** `src/Core/Models/ToolImage.cs` (neu), `src/Core/Services/ToolImageScope.cs` (neu), `src/Core/Services/ToolImageCaptureFilter.cs` (neu), `src/Core/Interfaces/ISemanticKernelService.cs`, `src/Core/Services/SemanticKernelService.cs`, `src/App/ViewModels/ChatMessageImage.cs` (neu), `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Converters/ChatImageConverter.cs` (neu), `src/App/Views/ChatView.axaml`, `src/Telegram/TelegramBridge.cs`, `tests/.../ToolImageCaptureTests.cs` (neu), `McpServerServiceTests.cs`, `PromptVariableResolverTests.cs`.

**Entscheidungen:**
- **Abfangen am Filter, nicht im Plugin:** Ein `IFunctionInvocationFilter` (`ToolImageCaptureFilter`) prüft nach jedem Werkzeugaufruf das Ergebnis und sammelt `ImageContent` in einen `AsyncLocal`-Sink (`ToolImageScope`, Vorbild `TodoScope`). Damit funktioniert es für jedes Werkzeug – auch für später hinzukommende – ohne dass ein Plugin etwas über die UI wissen muss.
- **Sink nur auf Wunsch:** `SendAsync`/`StreamAsync` bekommen einen optionalen Parameter `toolImages`. Ohne Sink wird nichts gesammelt, der Filter ist also auch in Kanälen ohne Bildübertragung harmlos.
- **Anhänge statt Pfade in der Blase:** `ChatMessageItemViewModel.Images` hält `ChatMessageImage` (Attachment + voller Pfad); `ChatMessageImage` ist ein Aufnahme-Record im App-Layer, das ViewModel bleibt Avalonia-frei. Geladen wird das Bitmap erst im View über `ChatImageConverter` – fehlende Datei ergibt `null` statt Ausnahme.
- **Verlorener Anhang verliert die Antwort nicht:** Schlägt `SaveAsync` fehl, wird das Bild übersprungen, der Text bleibt stehen.
- **Wiederherstellen filtert:** Beim Aktivieren einer Sitzung werden nur Anhänge übernommen, deren Datei noch existiert.
- **Telegram:** Der Bridge sammelt ebenfalls in einen Sink, schickt jedes Bild nach der Textantwort per `SendPhotoAsync` und hängt die gespeicherten Anhänge an die Assistenten-Nachricht, damit die Historie vollständig bleibt. Ein nicht übertragbares Bild wird geloggt, nicht geworfen.

**Gotchas:**
- `FunctionResult` hat **keine** `Value`-Eigenschaft; das Ergebnis kommt über `GetValue<T>()`. Ohne Typargument gibt es CS0411 – `GetValue<object>()` funktioniert.
- Mehrere `IFunctionInvocationFilter` werden in Registrierungsreihenfolge verkettet (per Test `CaptureRunsBehindAnotherFilter` abgesichert): Freigabe-Filter zuerst, Bildfilter registriert danach, sieht also das fertige Ergebnis.
- Zwei Test-Doubles implementieren `ISemanticKernelService` inline; jede Signaturänderung dort erzwingt vier Anpassungen (CS0535).

### [2026-11-11] PLUGIN-DESC – Beschreibungen für alle eingebauten Plugins

**Status:** ✅ (Build 0 Fehler, 967 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Der Plugin-Manager zeigte für `Notify`, `Scheduling`, `Clipboard`, `Git`, `Processes`, `Notes` und `Window` nur den Ersatztext „unbekanntes Plugin“.

**Geänderte Dateien:** `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json`.

**Entscheidungen:**
- **Schlüsselkonvention:** `PluginItemViewModel` bildet die Beschreibung als `Plugins.<PluginName>.Description`. Ein neues Built-in braucht damit genau einen Key in jedem Katalog, sonst greift der Fallback.
- **Text beschreibt die Fähigkeit, nicht die Funktion:** Die Beschreibung nennt, wofür das Plugin gut ist (z. B. „Aktives Fenster prüfen, Fensterinhalt lesen und Screenshots aufnehmen“), nicht die Werkzeugnamen – der Benutzer entscheidet über die Freigabe.

### [2026-11-11] MP.10 – Token-Zahlen und Kosten je Antwort und Sitzung

**Status:** ✅ (Build 0 Fehler, 959 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Jede Antwort zeigt, wie viele Tokens sie verbraucht hat, und die Sitzung summiert sie – mit geschätzten Kosten, wenn der Provider Preise veröffentlicht.

**Geänderte Dateien:** `src/Core/Models/ChatTokenUsage.cs` (neu), `src/Core/Services/TokenUsageReader.cs` (neu), `src/Core/Models/ChatStreamFragment.cs`, `src/Core/Models/ChatMessageModel.cs`, `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `tests/AvaloniaAgentWorkspace.Tests/TokenUsageReaderTests.cs` (neu), beide Sprachkataloge.

**Entscheidungen:**
- **Nutzung kommt aus dem Provider-Fragment:** `ChatStreamFragment` trägt jetzt ein drittes Feld `Usage`; der Reader liest `prompt_tokens`/`completion_tokens`, `input_tokens`/`output_tokens`, `JsonElement`, Dictionaries und die SK-Eigenschaftsnamen – case-insensitiv, weil die Provider hier drei Schreibweisen mischen.
- **Fehlende Preise sind `null`, nicht 0:** lokale Modelle zeigen „lokal (keine Kostenangabe)“; eine 0 würde echte Kosten vortäuschen.
- **Persistenz:** `ChatMessageModel` speichert `PromptTokens`, `CompletionTokens` und `EstimatedCost`, damit die Sitzung nach einem Neustart dieselbe Summe zeigt.

### [2026-11-11] TD.1–TD.4 – Aufgabenübersicht im Chat

**Status:** ✅ (Build 0 Fehler, 959 Tests grün, `Test-Localization.ps1` grün, 568 referenzierte Keys)

**Ziel:** Der Agent führt eine sichtbare Aufgabenliste und arbeitet sie ab – als einklappbare Karte über dem Eingabefeld, Modell im Core, Darstellung in `src/App`.

**Geänderte Dateien:** `src/Core/Models/TodoStatus.cs`, `TodoItem.cs`, `TodoStatusJsonConverter.cs`, `TodoList.cs` (alle neu), `ChatSession.cs`, `src/Core/Services/TodoScope.cs` (neu), `src/Core/Services/SemanticKernelService.cs`, `src/Core/Interfaces/ISemanticKernelService.cs`, `src/Core/Plugins/BuiltIn/TasksPlugin.cs` (neu), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`, `src/App/ViewModels/TodoItemViewModel.cs` (neu), `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `tests/.../TodoListTests.cs` (neu), `TasksPluginTests.cs` (neu), `BuiltInPluginTests.cs`, `McpServerServiceTests.cs`, `PromptVariableResolverTests.cs`, beide Sprachkataloge.

**Entscheidungen:**
- **Voll-Ersetzung statt Diff:** `todo_write(items)` bekommt immer die komplette Liste. Ein Modell, das nur Einzel-Updates schickt, erzeugt sonst stillschweigend Duplikate und verliert die Reihenfolge.
- **Genau ein `in_progress`:** Verstöße (keiner, mehrere, leerer Text, mehr als 20 Einträge) werden als **lokalisierter Fehlertext** an das Modell zurückgegeben, nicht als Ausnahme – der Aufruf bricht die Antwort nicht ab und das Modell kann korrigieren.
- **Liste gehört zur Sitzung:** `ChatSession.Todos` mit tolerantem Setter (`= value ?? new TodoList()`); alte Sitzungsdateien laden ohne Feld weiter, `TodoStatusJsonConverter` liest Namen **und** Zahlen und wirft nie.
- **Kontext über `AsyncLocal`:** `TodoScope.Current` reicht die Liste vom Chat in das Kernel-Plugin, ohne sie durch alle Signaturen zu fädeln; Telegram und andere Kanäle übergeben keine Liste – dort meldet das Werkzeug „keine offene Unterhaltung“.
- **UI-Thread:** `TodoList.Changed` feuert aus dem Streaming-Thread; `ChatViewModel.OnTasksChanged` marshallt über `IUiThreadDispatcher`, die Karte wird also nie aus dem Hintergrund angefasst.
- **Sichtbarkeit bewusst einfach:** Die Karte ist sichtbar, solange die Liste Einträge hat; das automatische Ausblenden „alles erledigt und eingeklappt“ aus der Akzeptanz wurde nicht umgesetzt, weil die Karte sonst mitten in der Antwort verschwindet – der Zähler in der Kopfzeile erklärt den Zustand besser.
- **Klappzustand ist nicht persistiert:** `IsTaskListExpanded` lebt im ViewModel (gilt für die Sitzung im laufenden Programm), nicht in der Sitzungsdatei.
- **Prompt-Hinweis nur bei registriertem Plugin:** `BuildChatHistory` hängt `Tasks.SystemHint` nur an, wenn `RegisteredPlugins` den Namen `Tasks` enthält – sonst würde das Modell ein Werkzeug suchen, das nicht da ist.

**Gotchas:**
- `multi_replace_string_in_file` erwartet die Liste unter `replacements`; ein falsch aufgebauter Aufruf hat in dieser Sitzung zwei Properties zerstört – Änderungen an großen ViewModels lieber einzeln prüfen.
- Das Testprojekt referenziert **nicht** `AvaloniaAgentWorkspace.App`; ViewModels aus `src/App` sind dort nicht testbar. Abgedeckt wird die Logik im Core (`TodoList`, `TasksPlugin`), die App-Seite bleibt manuell geprüft.
- `"""`-Raw-Strings mit interpolierten JSON-Brüchen haben den Status-Test kaputt gemacht; JSON in Tests per String-Konkatenation bauen.
- `BuiltInPluginTests` zählt die Plugins fest (11 → 12): ein neues Built-in bricht den Test sofort – gewollt, aber beim Hinzufügen mitzählen.

### [2026-11-11] UI-Nav-PluginManager – *Plugins* unter *Einstellungen*

**Status:** ✅ (Build 0 Fehler, 915 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Der Plugin-Manager ist Verwaltung, keine eigene Arbeitsfläche – der Eintrag wandert als Kind in den Einstellungs-Container (Reihenfolge: *Allgemein*, *Telegram*, *Plugins*, danach zur Laufzeit die Plugin-Seiten).

**Geänderte Dateien:** `src/App/Views/MainWindow.axaml`.

**Entscheidungen:**
- **Nur XAML, kein Code:** kein Tray-Sprung und kein `ShowXxxPage()` zeigte auf diesen Eintrag, ein `x:Name` war nicht nötig. Die dynamisch angehängten Plugin-Seiten landen weiterhin hinter den festen Kindern.
- **Icon entfällt:** PleasantUI rendert Icons von Unterpunkten nicht – der Eintrag hat wie *Allgemein*/*Telegram* nur `Header` und `Title`.

### [2026-11-11] UI-Nav-PluginPages – Plugin-Seiten unter *Einstellungen*

**Status:** ✅ (Build 0 Fehler, 915 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Eine Plugin-Seite ist eine Einstellungsseite, kein eigener Hauptbereich. Sie erscheint deshalb als Kind des Eintrags *Einstellungen* – neben *Allgemein* und *Telegram*.

**Geänderte Dateien:** `src/App/Views/MainWindow.axaml`, `src/App/Views/MainWindow.axaml.cs`.

**Entscheidungen:**
- **Kein Umbau der Navigation:** PleasantUI-`NavigationViewItem` erbt von `TreeViewItem`, Kinder liegen also in der geerbten `Items`-Collection. `RebuildPluginNavigation()` fügt neue Einträge in `SettingsNavigationItem.Items` ein und entfernt verschwundene wieder – die gebauten Einträge bleiben in `_pluginItems` zwischengespeichert, damit ein Rebuild die View nicht neu erzeugt.
- **Container bleibt offen:** Sobald mindestens eine Plugin-Seite existiert, wird `SettingsNavigationItem.IsExpanded = true` gesetzt; sonst wäre die Seite unerreichbar, wenn der Nutzer den Container vorher zugeklappt hatte.
- **Keine Logik im Code-Behind:** die Änderung betrifft nur die Navigation (Views), ViewModels bleiben unberührt.

### [2026-11-11] TR-Lifecycle-Silent – Start/Beenden-Trigger melden nichts

**Status:** ✅ (Build 0 Fehler, 915 Tests grün, `Test-Localization.ps1` grün)

**Ziel:** Ein Trigger, der beim Start oder beim Beenden läuft, doppelte Meldungen erspart. Bisher kam die Agent-Antwort zusätzlich als Benachrichtigung bzw. als Kanal-Nachricht an – der Nutzer sah „ich bin erreichbar" und „ich habe die Telegram-Nachricht gesendet" doppelt.

**Geänderte Dateien:** `src/Core/Services/TriggerRunner.cs`, `src/App/ViewModels/TriggersViewModel.cs`, `src/App/ViewModels/TriggerItemViewModel.cs`, `src/App/Views/TriggerEditorView.axaml`, `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json` (`Trigger.Confirmation.NotApplicable`).

**Entscheidungen:**
- **Beide Wege still:** im Erfolgsfall werden für `TriggerKind.Startup`/`Shutdown` sowohl `NotifyResultAsync` (Toast) als auch `DeliverResultAsync` (Telegram) übersprungen. Nur *einer* der beiden abzuschalten hätte die Doppelmeldung nicht beseitigt.
- **Fehler bleiben sichtbar:** der Fehlerpfad ist unverändert – ein stiller Fehlschlag wäre schlimmer als eine zusätzliche Meldung.
- **Kein neuer Schalter:** Bestätigungsmodus ist für diese Arten bedeutungslos, deshalb wird die Auswahl im Editor ausgeblendet und durch einen erklärenden Hinweis ersetzt (`IsConfirmationApplicable`).
- **Karte in der Liste bleibt ehrlich:** `TriggerItemViewModel.ConfirmationText` zeigt für Lifecycle-Arten immer den „Silent"-Text, damit die Karte nichts verspricht, was nicht passiert.

**Gotchas:**
- **Nur der Erfolgspfad ist still:** `AskForConfirmationAsync` greift weiterhin, falls jemand den Modus programmatisch auf `Confirm` setzt – der Runner prüft das nicht, die UI bietet es nur nicht mehr an.
- **Lokalisierung ist Paararbeit:** neuer Key muss in `de.json` **und** `en.json` stehen, sonst schlägt `Test-Localization.ps1` fehl.

### [2026-11-11] PB.1–PB.5 – Beispiel-Plugins unter `src/Plugins/`

**Status:** ✅ (915 Tests grün, Build 0 Fehler, `Test-Localization.ps1` grün, Deploy + Pakete manuell geprüft)

**Ziel:** Drei lauffähige Beispiel-Plugins, die den kompletten Autorenweg zeigen (Agent-Funktionen, eigene UI-Seite, Rechte) und als **NuGet-Paket** ausgeliefert werden. Sie sind eigene Projekte und **nicht** Teil des App-/Core-Builds; geladen wird ausschließlich über den bestehenden Plugin-Manager.

**Neue Dateien:**
- `src/Plugins/Directory.Build.props`, `Directory.Build.targets` (gemeinsame Plugin-Einstellungen, Deploy- und Pack-Targets)
- `src/Plugins/Time/Example.Time.csproj`, `TimePlugin.cs`
- `src/Plugins/Calculator/Example.Calculator.csproj`, `CalculatorPlugin.cs`, `Localization.cs`, `Services/ExpressionEvaluator.cs`, `ViewModels/CalculatorViewModel.cs`, `Views/CalculatorView.axaml(.cs)`
- `src/Plugins/Notes/Example.Notes.csproj`, `NotesPlugin.cs`, `Localization.cs`, `NotesStore.cs`, `ViewModels/NotesViewModel.cs`, `Views/NotesView.axaml(.cs)`

**Geänderte Dateien:** `AvaloniaAgentWorkspace.slnx` (Ordner `/src/Plugins/` mit drei Projekten), `src/Core/Localization/Lang/de.json`, `en.json` (`Plugins.Example.*`).

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Fehler; `dotnet test` → 915/915 grün; `tools/Test-Localization.ps1` → „Localization check passed".
- Deploy-Ordner `%APPDATA%\AvaloniaAgentWorkspace\plugins\{example.time,example.calculator,example.notes}\0.1.0-132\` entstehen automatisch; enthalten **keine** Host-Assembly (`AvaloniaAgentWorkspace.*`, `Avalonia*`, `PleasantUI*`, `Microsoft.SemanticKernel*`, `Microsoft.Extensions.*`, `ModelContextProtocol*`, `System.ComponentModel.Composition`), aber die mitgelieferte `CommunityToolkit.Mvvm.dll`.
- `artifacts/packages/{example.time,example.calculator,example.notes}.0.1.0-132.nupkg` enthalten `lib/net10.0/` mit eigener Assembly **und** den gebündelten Abhängigkeiten.

**Entscheidungen:**
- **Shared vs. gebündelt:** Host-geteilte Assemblies werden mit `PrivateAssets="all" ExcludeAssets="runtime"` referenziert (nur Compile-Zeit), alles andere wird über `CopyLocalLockFileAssemblies` mitkopiert. `CommunityToolkit.Mvvm` ist bewusst **nicht** Teil von `HostSharedAssemblies.SharedPrefixes` und reist deshalb mit jedem Plugin.
- **Ein Paket pro Plugin, ohne Abhängigkeitsgruppen:** `SuppressDependenciesWhenPacking=true` + `NoWarn=NU5128`, weil die Abhängigkeiten bereits als Dateien in `lib/net10.0/` liegen. Der Plugin-Manager installiert durch Kopieren des `lib`-Ordners.
- **Version aus GitVersion:** Ordner- und Paketnamen benutzen `GitVersion_NuGetVersion`, per Regex auf `major.minor.patch[-pre]` gekürzt (Build-Metadaten sind kein gültiger Ordnername).
- **Keine automatisierten Tests** für die Beispiele (Entscheidung aus dem Plan) – dafür dokumentierter manueller Ablauf.
- **Notizen-Ablage:** `%APPDATA%\AvaloniaAgentWorkspace\plugin-data\example.notes\notes.json` (Pfad aus `AppSettingsService.AppFolderName`), nicht im generischen `notes.json` des Built-ins.

**Gotchas:**
- **`MSB4186` in Property-Funktionen:** `$([System.Environment]::GetFolderPath('ApplicationData'))` und die `SpecialFolder`-Variante scheitern; `$([System.Environment]::GetEnvironmentVariable('APPDATA'))` funktioniert.
- **Klassenbibliotheken kopieren keine NuGet-Runtime-Assets:** ohne `CopyLocalLockFileAssemblies=true` fehlt z. B. `CommunityToolkit.Mvvm.dll` im Output *und* im Paket – das Plugin lädt dann zur Laufzeit nicht.
- **`BuildOutputInPackage` nur über `TargetsForTfmSpecificBuildOutput`:** Zusätzliche Dateien landen sonst nicht in `lib/{tfm}`; beide Targets nutzen dieselbe Klassifizierung (`_ClassifyPluginOutputs`), damit die Liste der geteilten Assemblies nur an einer Stelle steht.
- **`partial` ist Pflicht:** `[ObservableProperty]`/`[RelayCommand]` erzeugen eine zweite Teilklasse – fehlt `partial`, kommt `CS0260`.
- **Kein `{loc:Localize}` in Plugin-AXAML:** die Extension liegt nur in der App; Plugins lesen Texte zur Laufzeit über `LocalizationLocator.Current` (eigener `Localization`-Helper je Plugin). Resultat: `Title`/Beschreibung der Seite sind ein **Snapshot zum Ladezeitpunkt**; ein Sprachwechsel zur Laufzeit aktualisiert den Navigations-Titel nicht.
- **Icon-Keys** sind PleasantUI-`MaterialIcons`-Namen (`Calculator`, `NotebookOutline`); unbekannte Keys fallen auf `PuzzleOutline` zurück.

**Manueller Prüfablauf:**
1. `dotnet build src/Plugins/<Projekt>` → Ordner unter `%APPDATA%\AvaloniaAgentWorkspace\plugins\` prüfen.
2. App starten → *Plugins*: `example.time`, `example.calculator`, `example.notes` aktivieren.
3. Chat: „Wie spät ist es?" (Uhrzeit), „Rechne (2+3)*4,5" (Rechner), „Notiere: Milch kaufen" + „Welche Notizen habe ich?" (Notizen).
4. `example.notes` **ohne** `FileSystem`-Freigabe aktivieren → Freigabe-Dialog bzw. Rechte-Fehler, kein Absturz.
5. Deaktivieren → Seite und Funktionen verschwinden wieder.

---
### [2026-11-11] BP.1–BP.8 – Erweiterte Built-in-Plugins (Kontext aus dem Host)

**Status:** ✅ (915 Tests grün, Build 0 Fehler, `Test-Localization.ps1` grün)

**Ziel:** Die eingebauten Plugins um die Werkzeuge erweitern, die im Alltag am meisten Tokens sparen: Zwischenablage, Dateisuche statt Datei-Raten, Git-Delta statt Repo-Lesen, Fenster-Kontext (Text → Screenshot), Prozess-Sicht und ein kleines Notiz-Gedächtnis. Alles read-only mit Ausnahme von `write_clipboard` und `remember`.

**Neue Plugins (alle in `src/Core/Plugins/BuiltIn/`, UI-frei, in `BuiltInPlugins.Create` registriert, `UtcpBridgePlugin` bleibt letzter Eintrag):**

| Plugin | Funktionen | Rechte | Kern-Grenzen |
|--------|-----------|--------|--------------|
| `Clipboard` | `read_clipboard`, `write_clipboard` | `Clipboard` | 8 000 Zeichen, Kürzungshinweis |
| `FileIO` (erweitert) | `search_files`, `read_file_range` | `FileSystem` | 20 Treffer, 400 Zeichen/Treffer, 1 MB/Datei, 2 s Regex-Timeout |
| `Git` | `git_status`, `git_diff`, `git_log`, `git_show` | `FileSystem` | 8 000 Zeichen, 400 Diff-Zeilen, 10 s Timeout |
| `WindowContext` | `get_active_window`, `get_window_text`, `screenshot`, `screenshot_window` | `Screen` | 4 000 Zeichen, Bildkante 1 600 px |
| `Processes` | `list_processes`, `get_process_info` | `Processes` | 20 Zeilen |
| `Notes` | `remember`, `recall` | `FileSystem` | 10 Einträge, 400 Zeichen, 4 000 Zeichen Speicher |

**Neue Dateien:**
- `src/Core/Plugins/BuiltIn/{ClipboardPlugin,GitPlugin,ProcessesPlugin,NotesPlugin,WindowContextPlugin}.cs`
- `src/Core/Interfaces/IUiThreadDispatcher.cs`, `IProcessSnapshotProvider.cs`, `IWindowEnumerator.cs` (enthält auch `IScreenCaptureService`)
- `src/Core/Services/ImmediateUiThreadDispatcher.cs`, `SystemProcessSnapshotProvider.cs`
- `src/App/Services/AvaloniaUiThreadDispatcher.cs`, `Win32WindowEnumerator.cs`, `Win32ScreenCaptureService.cs`
- `tests/AvaloniaAgentWorkspace.Tests/BuiltInContextPluginTests.cs` (26 Tests, alle Host-Zugriffe gefälscht)

**Geänderte Dateien:** `PluginPermission.cs`, `PluginPermissions.cs`, `BuiltInPlugins.cs`, `FileIOPlugin.cs`, `CoreServiceCollectionExtensions.cs`, `App.axaml.cs`, `de.json`, `en.json`, `BuiltInPluginTests.cs`, `PluginPermissionServiceTests.cs`.

**Entscheidungen & Abweichungen vom Plan:**
- **Rechte-Werte verschoben:** Der Plan wollte `Clipboard = 8`, `Screen = 16`, `Processes = 32` – `8` ist aber bereits `Scheduling`. Neue Werte: `Clipboard = 16`, `Screen = 32`, `Processes = 64` (`All = 127`). Bereits gespeicherte Freigaben behalten dadurch ihre Bedeutung; `"15"` bleibt FileSystem|Network|System|Scheduling.
- **Kein UI Automation:** `get_window_text` liest über `GetWindowText` (Win32) statt über den Control-Baum. UI Automation hätte ein NuGet-Paket (`UIAutomationClient`, COM) gebraucht und im Test nicht fälschbar gewesen. Für Standard-Dialoge reicht `GetWindowText`; der Control-Baum bleibt ein möglicher Folgetask.
- **Core kennt kein Avalonia:** Für Clipboard/Screenshot-Pflichten des UI-Threads wurde `IUiThreadDispatcher` eingeführt (Core: `ImmediateUiThreadDispatcher`, App: `AvaloniaUiThreadDispatcher`). Plugin-Aufrufe werden dadurch nie aus dem Thread-Pool auf Avalonia-Objekte losgelassen.
- **`IWindowEnumerator`/`IScreenCaptureService` sind plattformgebunden:** Core registriert bewusst *keine* Fallbacks; die Plugins nehmen `null` an und antworten lokalisiert („not available"), statt zu werfen. `GetService<>()` liefert also ggf. `null` – das ist der Vertrag.
- **`ProcessesPlugin` liefert weniger als geplant:** Startzeit, Threadzahl und Pfad fehlen, weil `IProcessSnapshotProvider` nur Id/Name/Arbeitsspeicher/CPU-Zeit führt. Rechte-/Zugriffsfehler werden pro Prozess übersprungen, nie als Abbruch geworfen.
- **`NotesPlugin` ist user-weit, nicht agent-spezifisch:** keine Agent-Id im Eintrag (der Plan erlaubte sie optional). Ablage: `{data dir}/notes.json`, aufgelöst in `BuiltInPlugins.ResolveNotesPath`.
- **Plugin-Manager zeigt die Built-ins weiterhin nicht:** die Lokalisierungs-Keys `Plugin.BuiltIn.*.Name`/`.Description` sind vorhanden und übersetzt, werden aber (noch) von keiner View gelesen – `Test-Localization.ps1` meldet sie folgerichtig als „defined but never referenced" (INFO, kein Fehler). Ein Built-in-Katalog in der Plugin-Seite ist offener Folgetask.
- **Screenshot-Eskalation im Host:** `WindowContextPlugin` prüft in dieser Reihenfolge – nicht unterstützt → `Autopilot` (via `ToolApprovalScope.Current`) → fehlendes Vision-Modell → Aufnahme. Alle drei Fälle sind lokalisierte Texte, keine Ausnahmen.

**Gotchas:**
- **`CS0111`:** Ein P/Invoke namens `GetForegroundWindow` kollidiert mit der Interface-Methode gleichen Namens → Import mit `EntryPoint = "GetForegroundWindow"` als `GetForegroundWindowNative()` deklarieren.
- **`CS0029` bei `Dispatcher.UIThread.InvokeAsync<T>`:** Die Überladungsauflösung scheitert an `Func<Task<T>>` → explizit `TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously)` verwenden, gefüllt im `InvokeAsync`-Lambda.
- **Avalonia-`Rect` hat kein `FromLTRB`:** Bild-/Monitor-Geometrie in `Win32ScreenCaptureService` intern mit `int x, y, width, height` rechnen und erst am Rand in Avalonia-Typen übersetzen.
- **`PrintWindow` mit `PW_RENDERFULLCONTENT = 2`:** nur so liefern GPU-beschleunigte Fenster (Chromium, Electron) echten Inhalt; `BitBlt` bleibt Fallback, `IsIconic` verhindert leere Aufnahmen.
- **Tests dürfen keinen echten Desktop anfassen:** alle sechs Host-Abhängigkeiten sind Interfaces mit Fake-Implementierungen; die Tests laufen damit auch headless in CI.

---

### [2026-11-11] TR-EditorDialog – Automations-Editor als ContentDialog

**Status:** ✅ (885 Tests grün, Build 0 Fehler)

**Ziel:** Die Seite `TriggersView` war mit dem eingebetteten Formular (~240 Zeilen XAML) unübersichtlich. Anlegen und Bearbeiten wandern jetzt in einen Dialog; die Seite zeigt nur noch Titel, Zähler, Aktualisieren, „+“ und die Liste.

**Dateien:**
- `src/App/Views/TriggersView.axaml` (Formular entfernt, Kopfzeile mit „+“-Button ergänzt)
- `src/App/Views/TriggerEditorView.axaml` + `.axaml.cs` (neu, `x:DataType="vm:TriggersViewModel"`, nur Eingabefelder)
- `src/App/Services/ITriggerEditorDialogService.cs`, `TriggerEditorDialogService.cs` (neu)
- `src/App/ViewModels/TriggersViewModel.cs` (`NewCommand`, `NewLabel`, `RequestClose`, `BeginEditAsync` zeigt den Dialog)
- `src/App/App.axaml.cs` (DI-Registrierung)

**Entscheidungen & Gotchas:**
- **PleasantUI-`ContentDialog`-Muster:** `ContentDialog` hat keinen `Title` und keine Button-Properties; die Überschrift steckt im `Content` (`TriggerEditorView`), die Buttons im `BottomPanelContent`. `ShowAsync()` liefert nur `Task`, deshalb transportiert ein `RequestClose`-Event auf dem VM das Ergebnis: Handler ruft `_ = dialog.CloseAsync();`, `SaveAsync` feuert `RequestClose?.Invoke(this, true)`, `Reset` bleibt im Dialog.
- **Ein ViewModel für Seite und Dialog:** `TriggerEditorView` bindet direkt an `TriggersViewModel` – kein zweites VM, kein Kopieren der Felder. Dialog und Seite können nie auseinanderlaufen.
- **`BeginEditAsync` ist jetzt `async`:** Es lädt die Felder und `await`et danach den Dialog; `TriggerItemViewModel` bleibt unverändert (nutzt weiter `Func<TriggerItemViewModel, Task>`).
- **Keine neuen Lokalisierungs-Keys:** wiederverwendet werden `Trigger.NewHeading` (`NewLabel`), `Common.Save`, `Common.Cancel`, `Trigger.Reset`. `NewLabel` wird in `RefreshLocalizedText()` mit-benachrichtigt.
- **XAML-Falle:** Beim Entfernen des alten Formulars per `replace_string_in_file` bleibt schnell ein Waisen-Schließtag übrig – das Ergebnis war nicht mehr wohlgeformt. Deshalb: den Block immer vollständig (inkl. öffnendem `pui:PleasantBorder`) ersetzen, nicht stückeln.

---

### [2026-11-11] BUG-DialogCancel – „Abbrechen“ im Automations-Dialog

**Status:** ✅ (885 Tests grün, Build 0 Fehler)

**Symptom:** Klick auf „Abbrechen“ im neuen Automations-Dialog warf `System.InvalidOperationException` aus `Avalonia.Win32.dll` („The calling thread cannot access this object because a different thread owns it.“).

**Ursache & Fix:**
- **`IsCancel` schließt einen `ContentDialog` nicht:** `ContentDialog` ist ein `PleasantPopupElement`, kein `Window`. Avalonias `Button` hängt bei `IsCancel` nur einen KeyDown-Listener an das RootVisual (Escape ⇒ `OnClick`) – ein Klick blieb folgenlos. Der Button hat jetzt einen expliziten `Click`-Handler.
- **Schließen nur auf dem UI-Thread:** `ContentDialog.CloseAsync()` fährt Hide-/Close-Animationen und ruft `DeleteCoreForTopLevel()`; deshalb geht der neue `CloseDialog`-Helfer über `Dispatcher.UIThread.CheckAccess()` / `Post(...)` (gleiches Muster wie `PleasantTelegramChatApprovalPrompt`). Er wird von Cancel **und** vom `RequestClose`-Handler benutzt.
- **Zusätzlich entschärft:** In `TriggerItemViewModel` (`Remove`/`Run`/`Toggle`) und `TriggersViewModel.RunAsync` stand `ConfigureAwait(false)` vor UI-Updates (`IsBusy = false` im `finally` inkl. `NotifyCanExecuteChanged()`, `SetStatus(...)`). Die Fortsetzung lief damit auf dem Thread-Pool und schrieb gebundene Properties von fremdem Thread – hier auf `await` ohne `ConfigureAwait(false)` umgestellt.

**Dateien:** `src/App/Services/TriggerEditorDialogService.cs`, `src/App/ViewModels/TriggerItemViewModel.cs`, `src/App/ViewModels/TriggersViewModel.cs`

---

### [2026-11-11] BUG-TriggerThread – Start-Exception durch Hintergrund-Updates der Automationen

**Status:** ✅ (885 Tests grün, Build 0 Fehler)

**Symptom:** Beim Start meldete der Debugger `System.InvalidOperationException` aus `Avalonia.Base.dll` – „The calling thread cannot access this object because a different thread owns it.“ – und eine `System.Threading.Tasks.TaskCanceledException` („A task was canceled.“).

**Ursache:**
- **InvalidOperationException:** Der Startup-Trigger (bzw. jeder Automations-Lauf) läuft per `Task.Run` auf dem Thread-Pool. Ruft das Modell dabei das eingebaute Plugin `Scheduling` auf, landet der Aufruf in `TriggerService.Save()` → `Changed` → `TriggersViewModel.Reload()`, das die gebundenen `ObservableCollection`s ohne Thread-Wechsel neu aufbaut. Gleiches Muster beim Verfügbarkeits-Check: `LlmAvailabilityService.RefreshAsync()` wird beim Start fire-and-forget mit `ConfigureAwait(false)` gestartet und meldet `AvailabilityChanged` vom Worker-Thread; `ChatViewModel.OnAvailabilityChanged` setzte daraufhin `IsServiceUnavailable` & Co. direkt – Avalonia-Bindings dürfen das nur auf dem UI-Thread.
- **TaskCanceledException:** erwartete First-Chance-Ausnahme der Erreichbarkeitsprüfung – `LlmConnectionProbe` bricht die Anfrage nach 6 s per `CancelAfter` ab und fängt die Ausnahme selbst ab. Kein Fehler, nur Debugger-Rauschen.

**Dateien:**
- `src/App/ViewModels/TriggersViewModel.cs`
- `src/App/ViewModels/ChatViewModel.cs`

**Entscheidungen:**
- **Marshalling im ViewModel, nicht im Core:** Core bleibt UI-frei. Die Handler prüfen `Dispatcher.UIThread.CheckAccess()` und posten sonst über `Dispatcher.UIThread.Post(...)` – dasselbe Muster wie in `McpServersViewModel`, `NotificationsViewModel` und `TelegramViewModel`.
- **`Reload()` bleibt synchron:** Der Neuaufbau der Sammlungen selbst wurde nicht umgebaut, nur der Einstiegspunkt; so bleibt die Lesbarkeit erhalten und Tests, die `Reload` indirekt auslösen, ändern sich nicht.

**Gotchas:**
- `ITriggerService.Changed` wird **nicht** nur aus der UI ausgelöst: `SchedulingPlugin` schreibt mitten im Agenten-Lauf.
- `ILlmAvailabilityService.AvailabilityChanged` kommt beim Start immer vom Thread-Pool (fire-and-forget + `ConfigureAwait(false)`); nur der „Erneut prüfen“-Knopf liefert auf dem UI-Thread.
- Eine `TaskCanceledException` im Debugger-Output ist hier normal und wird vom Probe gefangen – nicht als Startfehler interpretieren.

### [2026-11-11] TR-Tray-Delivery – Tray-Sprung zu den Automationen & reine Trigger-Nachrichten

**Status:** ✅ (885 Tests grün, Build 0 Fehler, Lokalisierung 525 Schlüssel geprüft)

**Wunsch:** Drei Punkte an den Automationen: (1) ein Tray-Eintrag, der direkt zur Automationsseite springt, (2) die zugestellte Nachricht soll **nur** den Text des Modells enthalten – keinen Automationsnamen und keinen Hinweis „das ist ein Ergebnis aus einer Automation“, (3) ein Ziel, das das Ergebnis an **alle** freigegebenen Chats liefert statt an genau einen.

**Dateien:**
- `src/Core/Models/TriggerDeliveryTarget.cs`, `src/Core/Models/AgentTrigger.cs`
- `src/Telegram/TelegramTriggerDelivery.cs`, `src/Core/Services/TriggerRunner.cs`
- `src/App/ViewModels/TriggersViewModel.cs`, `src/App/App.axaml.cs`, `src/App/Views/MainWindow.axaml` + `.axaml.cs`
- `src/Core/Localization/Lang/{de,en}.json`
- `tests/AvaloniaAgentWorkspace.Tests/TriggerDeliveryTests.cs`

**Entscheidungen:**
- **Tray-Sprung über die Navigation, nicht über einen neuen Dialog:** `NativeMenuItem` → `OpenAutomationsPage()` → `ShowMainWindow()` + `MainWindow.ShowAutomationsPage()` (setzt `MainNavigationView.SelectedItem = AutomationsNavigationItem`). Dasselbe Muster wie der bestehende Benachrichtigungs-Eintrag.
- **Leerer Titel = reine Nachricht:** `ITriggerDelivery.DeliverAsync(target, title, message, ct)` bleibt unverändert; `TriggerRunner` übergibt `string.Empty` als Titel und `TelegramTriggerDelivery` lässt dann den Fettkopf samt Leerzeile weg. Kein Interface-Umbau, andere Kanäle bleiben kompatibel.
- **Voller Text statt Auszug:** Für die Zustellung wird die komplette Antwort genutzt, nicht der auf 400 Zeichen gekürzte `Excerpt`, der in der In-App-Benachrichtigung steht.
- **Sternchen-Ziel statt Sonderfall im Runner:** `TriggerDeliveryTarget.ForTelegramAllChats()` liefert `telegram:*`; `IsTelegramAllChats` prüft getrennt von `TryParseTelegram` (weil `*` nicht numerisch ist) und `IsValid` fragt den Wildcard **zuerst**.
- **Ein Ziel pro Chat bleibt:** `TriggersViewModel` hängt die Option „An alle freigegebenen Chats“ nur an, wenn die Allow-List gefüllt ist; die Auswahl wird weiterhin über den Ziel-String verglichen, deshalb war an der Speicherlogik nichts zu ändern.
- **Tote i18n-Keys entfernt:** `Trigger.Delivery.Title`, `.Succeeded`, `.Failed` werden nicht mehr verwendet; neu sind `Tray.Automations` und `Trigger.DeliveryTargetAllChats`.

**Gotchas:**
- `TryParseTelegram` lehnt `*` ab – wer die Wildcard dort mitprüft, bekommt stillschweigend „ungültiges Ziel“.
- `TelegramTriggerDelivery` liest die Allow-List aus den **Kanal**-Einstellungen, nicht aus dem Ziel; bei leerer Liste gibt es eine Warnung im Log und `false` zurück, statt an alle zu senden.
- Die Chat-Ids werden mit `long.TryParse(..., NumberStyles.Integer, CultureInfo.InvariantCulture)` geparst – die Einstellungsseite erlaubt Freitext, kaputte Einträge werden übersprungen.
- `Task.WhenAll` wäre hier falsch: die Zustellungen laufen nacheinander, damit die Typing-Anzeige pro Chat sauber gesetzt und wieder gelöscht wird; das Ergebnis wird per `&=` gesammelt.
- Der Tray-Eintrag muss in `ApplyTrayTexts()` mitgezogen werden, sonst bleibt er nach einem Sprachwechsel auf dem alten Text stehen.

### [2026-11-09] TG.1–TG.7 – Telegram-Bot als mobiler Zugang

**Status:** ✅ (Solution-Build 0 Fehler, 832 Tests grün, Lokalisierungs-Check grün – 648 Keys je Sprache)

- **Dateien (neu, Core):** `src/Core/Interfaces/ITelegramBotApi.cs`, `ITelegramBridge.cs`, `ITelegramOffsetStore.cs`, `TelegramApprovalChannel.cs`, `IModalToolApprovalPrompt.cs`, `ISpeechServices.cs`, `ISecretProtector.cs`, `IChatAttachmentStore.cs` · `src/Core/Services/Telegram/TelegramBotApi.cs`, `TelegramBotApiFactory.cs`, `TelegramUpdateParser.cs`, `TelegramCommandParser.cs`, `TelegramMarkupConverter.cs`, `TelegramOffsetStore.cs`, `TelegramBridge.cs` · `src/Core/Services/ToolApprovalPromptRouter.cs`, `NullToolApprovalPrompt.cs`, `NullSecretProtector.cs`, `SpeechServices.cs`, `ChatAttachmentStore.cs` · `src/Core/Models/TelegramIncomingMessage.cs`, `TelegramChannelSettings.cs`, `TelegramBotResult.cs`, `TelegramInlineButton.cs`, `ChatAttachment.cs`, `ToolApprovalMode.cs`, `SpeechModels.cs`
- **Dateien (App):** `src/App/Services/DpapiSecretProtector.cs` (neu), `src/App/ViewModels/TelegramViewModel.cs` (neu), `src/App/Views/TelegramView.axaml` + `.axaml.cs` (neu) · `src/App/App.axaml.cs`, `src/App/ViewModels/MainViewModel.cs`, `src/App/Views/MainWindow.axaml`
- **Dateien (geändert, Core):** `SemanticKernelService.cs` (Vision-Gate + `systemHint`), `ISemanticKernelService.cs` (neuer optionaler Parameter `systemHint`), `CoreServiceCollectionExtensions.cs` · `src/App/ViewModels/ChatViewModel.cs` (Anhänge beim Löschen einer Sitzung aufräumen) · `de.json`/`en.json` (Phase-TG-Keys, u. a. `Telegram.SystemPrompt.Hint`)
- **Dateien (Tests):** `tests/AvaloniaAgentWorkspace.Tests/TelegramSupportTests.cs` (neu, 20 Tests) · `McpServerServiceTests.cs`/`PromptVariableResolverTests.cs` (Fake-Signaturen)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 832/832 · `powershell -NoProfile -File tools/Test-Localization.ps1` ✅ (648/648 Keys, Exit 0)
- **Entscheidungen:**
  - **Long Polling statt Webhook** – die App ist eine Desktop-Anwendung ohne öffentliche HTTPS-Adresse; Polling funktioniert hinter NAT, ohne Zertifikat und ohne offenen Port.
  - **Allow-List ist Pflicht.** Der Bot hängt am lokalen Rechner und an Werkzeugen mit Dateisystem-Rechten; nicht freigegebene Chat-Ids bekommen eine lokalisierte Absage. Ohne Token startet der Poller gar nicht (`Telegram.Error.NoToken`). *Nachtrag TG-Discovery:* eine **leere** Allow-List startet den Kanal im Discovery-Modus (siehe unten).
  - **Bot = Transport, kein eigener Agent.** Eine Telegram-Chat-Id gehört zu genau einer normalen `ChatSession` (`TelegramChatId`); Agenten, Werkzeuge, Rechte und Freigabestufen sind dieselben wie im Desktop-Chat.
  - **Freigabe per Router, nicht per Registrierung:** Core registriert `IToolApprovalPrompt` → `ToolApprovalPromptRouter`; die App registriert **nur** `IModalToolApprovalPrompt`. Ein Telegram-Lauf setzt per `TelegramApprovalChannel` (AsyncLocal) einen Kanal, der Router schickt die Rückfrage dorthin und öffnet **keinen** Dialog – sonst würde ein unsichtbarer modaler Dialog den Lauf blockieren.
  - **Timeout ⇒ Ablehnung.** Ohne Antwort nach 2 Minuten geht ein Ablehnungsergebnis an das Modell (Antwort bricht nicht ab) und die Chat-Warteschlange gibt wieder frei.
  - **Medien sind Provider-Fähigkeiten.** Bilder gehen nur bei `SupportsVision` als `ImageContent` mit, sonst ersetzt ein lokalisierter Hinweis das Bild. Audio-Rohdaten gehen **nie** an das Chat-Modell, sondern nur der Transkript.
  - **Token und Transkriptionsschlüssel sind Geheimnisse:** in der Sitzungsdatei steht nur der verschlüsselte Wert (DPAPI via `CryptProtectData`, Fallback `NullSecretProtector` in Core für Headless/Tests).
  - **Kanal-Hinweis über `systemHint`:** der neue optionale Parameter von `SendAsync`/`StreamAsync` hängt den Text **hinten** an die Systemnachrichten an – die globalen Anweisungen und der Agent-Prompt bleiben unverändert und werden nicht unterdrückt.
- **Gotchas:**
  - `TelegramIncomingMessage.Command` liefert für `/` einen **leeren** String (nicht `null`) – die Prüfung muss auf `IsNullOrEmpty` gehen, nicht auf `null`.
  - `NormalizeAllowedChatIds()` filtert nur Leerraum und Duplikate, **nicht** ungültige Zahlen; die Prüfung auf gültige `long` passiert erst beim Vergleich (`IsAllowed`).
  - `ChatViewModel` bekommt `IChatAttachmentStore` als **optionalen** letzten Parameter – so bleiben Test-Konstruktionen ohne Anhangsspeicher gültig, und MS.DI füllt ihn, wenn der Dienst registriert ist.
  - Die App muss `IModalToolApprovalPrompt` registrieren und **nicht** `IToolApprovalPrompt`; eine zweite Registrierung auf `IToolApprovalPrompt` würde den Router überschreiben.
  - `TelegramMarkupConverter.Convert` erzeugt `<code>`/`<b>` (kein `<pre>`), Zitatzeilen und Links; Split-Grenze ist `MaxMessageLength = 4096` an Zeilengrenzen mit geschlossenem Codeblock je Teil.

### [2026-11-09] TG-Discovery – Chat-ID ohne Allow-List ermitteln

**Status:** ✅ (Solution-Build 0 Fehler, 833 Tests grün, Lokalisierungs-Check grün)

- **Dateien (Core):** `src/Core/Models/TelegramChannelSettings.cs` (`IsReady` ohne Allow-List, neu `IsDiscoveryMode`) · `src/Core/Services/Telegram/TelegramBridge.cs` (Start ohne Allow-List erlaubt, Info-Log statt Fehler)
- **Dateien (App):** `src/App/ViewModels/TelegramViewModel.cs` (`IsDiscoveryMode`, `DiscoveryHint`) · `src/App/Views/TelegramView.axaml` (Hinweistext im Status-Kasten)
- **Dateien (i18n):** `de.json`/`en.json` – `Telegram.Error.NoAllowList` entfernt, `Telegram.AllowedChats.Hint` umformuliert, neu `Telegram.Hint.Discovery`
- **Dateien (Tests):** `tests/AvaloniaAgentWorkspace.Tests/TelegramSupportTests.cs` (`IsReadyNeedsTokenAndEnabled`, neu `EmptyAllowListTurnsOnDiscoveryMode`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 833/833 · `tools/Test-Localization.ps1` ✅ Exit 0
- **Entscheidungen:**
  - **Discovery-Modus statt Pflicht-Platzhalter:** eine leere Allow-List blockiert den Start nicht mehr, sondern schaltet den Kanal in einen Modus, in dem er ausschließlich die eigene Chat-ID zurückschickt.
  - **Sicherheit unverändert:** `IsAllowed` bleibt für alle fremden Chats `false`, Nachrichten werden nie an den Agenten weitergeleitet; die Absage ist nur Text.
  - **Verwaisten Key entfernt:** `Telegram.Error.NoAllowList` wurde gelöscht statt ungenutzt zu bleiben (i18n-Regel).
- **Gotchas:**
  - `IsDiscoveryMode` leitet sich aus `IsReady` ab – ohne Token oder bei `Enabled = false` ist es ebenfalls `false`, die UI zeigt den Hinweis dann korrekt nicht an.
  - Die Absage ist über `_rejectedChats` auf **eine** Nachricht pro Chat und Prozesslauf gedrosselt; bei wiederholten Versuchen kommt keine zweite Antwort.

### [2026-11-09] TG-Approval – Chat-Freigabe per Desktop-Dialog

**Status:** ✅ (Solution-Build 0 Fehler, 838 Tests grün, Lokalisierungs-Check grün)

- **Dateien (Core):** `src/Core/Models/TelegramAllowedChat.cs`, `TelegramChatApprovalRequest.cs` (neu) · `src/Core/Interfaces/ITelegramChatApprovalPrompt.cs` (neu) · `src/Core/Services/NullTelegramChatApprovalPrompt.cs` (neu) · `src/Core/Models/TelegramChannelSettings.cs` (`AllowedChatNames`, `AllowedChats`, `LabelFor`, `Approve`, `Revoke`, Aufräumen verwaister Namen) · `src/Core/Services/Telegram/TelegramBridge.cs` (`TryApproveUnknownChatAsync`, `_pendingChatApprovals`, `AllowedChatsChanged`) · `src/Core/Interfaces/ITelegramBridge.cs`, `src/Core/Models/TelegramIncomingMessage.cs`, `src/Core/Services/Telegram/TelegramUpdateParser.cs` (`ChatTitle`) · `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`
- **Dateien (App):** `src/App/Services/PleasantTelegramChatApprovalPrompt.cs` (neu) · `src/App/App.axaml.cs` (Registrierung) · `src/App/ViewModels/TelegramViewModel.cs` (`TelegramAllowedChatItem`, `AllowedChats`, `ReloadAllowedChats`, `RevokeChat`) · `src/App/Views/TelegramView.axaml` (Liste mit Entzugs-Button statt ID-Textfeld)
- **Dateien (i18n):** `de.json`/`en.json` – neu `Telegram.AllowedChats.Empty/.Revoke`, `Telegram.ChatApproval.Title/.Message/.Hint/.Approve/.Deny`, `Telegram.Text.Approved/.ApprovalDenied`; `Telegram.AllowedChats.Hint`, `Telegram.Hint.Discovery`, `Telegram.Text.NotAllowed` umformuliert
- **Dateien (Tests):** `tests/AvaloniaAgentWorkspace.Tests/TelegramSupportTests.cs` (`ApproveAddsChatAndRemembersName`, `LabelFallsBackToIdentifierWithoutName`, `RevokeRemovesChatAndItsName`, `RevokeRejectsBlankIdentifier`, `NormalizeAllowedChatIdsPrunesOrphanedNames`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 838/838 · `tools/Test-Localization.ps1` ✅ Exit 0
- **Entscheidungen:**
  - **Dialog statt Textantwort:** Core kennt nur `ITelegramChatApprovalPrompt` (mit `NullTelegramChatApprovalPrompt` als Default), die App liefert die PleasantUI-Umsetzung. Bleibt der Prompt nicht verfügbar (Fenster zu, kein Desktop), fällt die Brücke auf die alte Absage mit Chat-ID zurück – der Discovery-Modus bleibt damit auch headless nutzbar.
  - **Namen sind reine Anzeige:** `AllowedChatNames` ist ein `Dictionary<string,string>` und wird von `IsAllowed` **nicht** gelesen; `AllowedChatIds` bleibt die Sicherheitsgrenze, ein fehlender Name fällt auf die ID zurück (`LabelFor`).
  - **Entzug sofort wirksam:** `RevokeChat` ändert die Einstellungen und speichert direkt, ohne Umweg über den Save-Button; der `SaveAsync`-Pfad schreibt nur noch Token/Endpunkt und ruft `NormalizeAllowedChatIds()`.
  - **Drosselung:** `_pendingChatApprovals` verhindert parallele Dialoge pro Chat, `_rejectedChats` verhindert wiederholte Textabsagen.
- **Gotchas:**
  - PleasantUI-`ContentDialog` (5.3.1) hat **kein** `Title`-Property – die Überschrift ist ein `TextBlock` im `Content`-StackPanel; Buttons müssen **nach** dem Dialog erzeugt werden, weil sie `dialog.CloseAsync(result)` referenzieren.
  - `Dispatcher.UIThread.InvokeAsync(() => ShowAsync(...))` liefert bereits `Task<bool>` (der Dispatcher entpackt), ein zweites `await` würde auf `bool` laufen – genau der Compilerfehler CS1929.
  - Das Label des Entzugs-Buttons kommt als `RevokeLabel` aus dem Listeneintrag; eine `$parent[UserControl]`-Bindung auf das ViewModel wäre unnötig fragil.

### [2026-11-08] TG-Send-Direct – Telegram-Nachrichten auch aus dem Desktop-Chat

**Status:** ✅ (868 Tests grün, Build 0 Fehler, Lokalisierungs-Check grün)

**Problem:** Im Desktop-Chatfenster sagte der Agent auf „schick mir eine Telegram-Nachricht“ nur, es gäbe keinen Telegram-Chat-Kontext. `send_telegram_message` las den Chat ausschließlich aus `TelegramRunScope`, das nur die Bridge setzt.

**Lösung:** Die Kernel-Funktion nimmt ein optionales `recipient` (Anzeigename oder Chat-Id). Außerhalb eines Telegram-Laufs wird daraus ein erlaubter Chat aufgelöst; ist genau ein Chat freigegeben und kein Empfänger genannt, wird dieser genommen. Bei mehreren Chats ohne Angabe oder einem unbekannten Namen verweigert die Funktion den Versand **und nennt die freigegebenen Chat-Namen**, damit das Modell sofort mit gültigem Empfänger erneut senden kann. Innerhalb eines Laufs gewinnt weiterhin der laufende Chat, ein `recipient` kann eine Antwort also nicht in einen anderen Chat umleiten.

**Dateien:**
- `src/Telegram/TelegramPlugin.cs` – zweiter Parameter `recipient`, `ResolveRecipient`/`ParseChatId`, Bestätigung mit Chat-Namen (`Telegram.Plugin.SentTo`)
- `src/Core/Localization/Lang/de.json`, `en.json` – `Telegram.Plugin.NeedRecipient`, `Telegram.Plugin.UnknownRecipient`, `Telegram.Plugin.SentTo`, schärferer Text für `Telegram.Plugin.NoChat`
- `tests/…/TelegramPluginTests.cs` – 5 neue Tests (einziger freigegebener Chat, mehrere Chats ohne Angabe, Treffer per Name, unbekannter Empfänger, laufender Chat gewinnt)

**Entscheidungen:**
- **Allow-List bleibt die Grenze:** Der Empfänger wird gegen `AllowedChats` aufgelöst (Name case-insensitiv, Id ordinal) – ein vom Modell erfundener Chat wird abgelehnt, statt gesendet zu werden.
- **Kein stiller Default bei Mehrdeutigkeit:** Bei zwei oder mehr freigegebenen Chats ohne `recipient` sendet die Funktion nichts, sondern liefert `Telegram.Plugin.NeedRecipient` mit den Chat-Namen – der Agent kann den Aufruf selbst korrigieren.
- **Laufender Chat hat Vorrang:** Auch mit `recipient` schreibt ein Telegram-Lauf in den Chat, aus dem er kam.

**Gotchas:**
- Die Prüfreihenfolge ist Text → Empfänger → Token → Allow-List; ein leerer Text muss vor dem Empfänger geprüft werden, sonst ändert sich die Antwort für bestehende Aufrufer.
- `EchoLocalizationService.Get` hängt Argumente mit `:` an den Key – Tests prüfen daher `"Telegram.Plugin.UnknownRecipient:Fremder,Chris"` (die Auswahlliste wird mit `", "` verbunden).
- `chatId` als `long?` erzeugte CS8629 bei `chatId.Value`; eine lokale `long chatId` (Zuweisung in beiden Zweigen) hält die Nullable-Analyse sauber.

### [2026-11-11] TR-Shutdown – Auslöser „Beim Beenden"

**Status:** ✅ (877 Tests grün, Build 0 Fehler, Lokalisierung 524 Schlüssel geprüft)

**Problem:** Das Trigger-System kannte nur `Startup`, `Schedule`, `Interval`, `FileWatcher` und `Webhook`. Für Aufräum- oder Abschlussarbeiten („fasse die Sitzung zusammen", „schreib das Protokoll weg") fehlte das Gegenstück zum Start-Trigger.

**Lösung:** Neue Auslöseart `TriggerKind.Shutdown`. Sie wird **nicht** vom periodischen Loop ausgewertet, sondern genau einmal beim Herunterfahren:
- `ITriggerScheduler.RunShutdownTriggersAsync(ct)` führt alle aktivierten Shutdown-Trigger nacheinander mit `TriggerRunCause.Shutdown` aus.
- `App.OnShutdown` ruft sie **vor** `StopAsync()` auf, solange Einstellungen, Kernel und Zustellkanal noch leben.

**Dateien:**
- `src/Core/Models/TriggerKind.cs`, `src/Core/Models/TriggerRunRecord.cs`
- `src/Core/Interfaces/ITriggerScheduler.cs`, `src/Core/Services/TriggerScheduler.cs`
- `src/App/App.axaml.cs`, `src/App/ViewModels/TriggerItemViewModel.cs`, `src/App/ViewModels/TriggersViewModel.cs`, `src/App/Views/TriggersView.axaml`
- `src/Core/Localization/Lang/{de,en}.json`
- `tests/AvaloniaAgentWorkspace.Tests/TriggerSchedulerTests.cs`, `tests/AvaloniaAgentWorkspace.Tests/TriggerServiceTests.cs`

**Entscheidungen:**
- **`Shutdown` als letztes Enum-Element:** Die Zahlenwerte der bestehenden Arten bleiben stabil, damit alte Einstellungsdateien weiter passen. Der tolerante JSON-Konverter fällt bei unbekannten Werten weiterhin auf `Startup` zurück.
- **Zeitbudget statt unbegrenztem Warten:** Das Herunterfahren blockiert den Prozess, deshalb haben alle Läufe zusammen nur `DefaultShutdownTimeout = 20 s` (`CancellationTokenSource.CancelAfter`, im Konstruktor überschreibbar). Ein abgebrochener Lauf landet als `Failed` mit „The application shut down before the run finished." im Lauf-Protokoll, statt still zu verschwinden – und die restlichen Trigger werden nicht mehr gestartet.
- **Kein UI-Zusatzfeld:** Shutdown braucht weder Cron noch Pfad noch Port; nur die Sichtbarkeitsflags des Editors (`IsSchedule`/`IsInterval`/…) bleiben dadurch `false`, der Validator nutzt für diese Art den `default`-Zweig.
- **Reihenfolge in `OnShutdown`:** zuerst Telegram-Bridge (bestehende Reihenfolge unverändert), dann Shutdown-Trigger, dann `scheduler.StopAsync()`. Die Zustellung läuft über einen eigenen Telegram-Client (`TelegramTriggerDelivery`), nicht über die gestoppte Bridge.

**Gotchas:**
- `EvaluateOnce` hat jetzt einen expliziten `case TriggerKind.Shutdown: break;` – ohne diesen Zweig würde ein `default`-Fall künftig versehentlich mitfeuern.
- `TriggerRunOutcome` kennt kein `Cancelled`; der Timeout wird als `Failed` protokolliert.
- `KindIndex` klemmt auf `0..5` – der Index hängt direkt an der Enum-Reihenfolge, ein Einschub in der Mitte würde das Dropdown verschieben.
- `RunShutdownTriggersAsync` läuft synchron über `.GetAwaiter().GetResult()` im UI-Thread-Shutdown; deshalb darf die Methode intern auf keinen UI-Kontext zugreifen (alle `await`s mit `ConfigureAwait(false)`).

### [2026-11-11] TG-Typing-Proactive – „tippt …" vor proaktiven Telegram-Nachrichten

**Status:** ✅ (874 Tests grün, Build 0 Fehler)

**Problem:** Antwortet der Bot auf eine eingehende Nachricht, sieht der Empfänger die ganze Zeit den Tipp-Status. Schreibt das Modell dagegen **von sich aus** – über `send_telegram_message` aus dem Desktop-Fenster oder als Trigger-Ergebnis –, tauchte der Text ohne jede Vorwarnung auf.

**Ursache:** Der Tipp-Status wurde ausschließlich von `TelegramBridge` gesetzt: `RunTypingLoopAsync` startet nur im Antwortpfad auf eine eingehende Nachricht und ist an den dortigen API-Client gebunden. Die proaktiven Pfade (`TelegramPlugin.SendMessageAsync`, `TelegramTriggerDelivery.DeliverAsync`) erstellen einen eigenen, kurzlebigen Client und kannten den Status nicht.

**Lösung:** Neuer Helfer `TelegramTypingIndicator.ShowAsync(api, chatId, logger, ct)` schickt `sendChatAction "typing"` und wartet kurz, bevor der Text folgt.
- `TelegramPlugin` ruft ihn nur auf, wenn der Aufruf **nicht** aus einem Telegram-Lauf kommt (`answeringTheCurrentChat == false`) – dort läuft die Bridge-Schleife schon.
- `TelegramTriggerDelivery` ruft ihn immer auf.
- Der Status ist Kosmetik: eine abgelehnte oder fehlschlagende `sendChatAction` wird nur geloggt, die Nachricht geht trotzdem raus.

**Dateien:**
- `src/Telegram/TelegramTypingIndicator.cs` (neu)
- `src/Telegram/TelegramPlugin.cs`
- `src/Telegram/TelegramTriggerDelivery.cs`
- `tests/AvaloniaAgentWorkspace.Tests/TelegramTypingIndicatorTests.cs` (neu, 6 Tests)

**Entscheidungen:**
- **Kurze Wartezeit (`LeadTime = 750 ms`) statt sofortigem Senden:** Telegram verwirft einen Chat-Status, sobald eine Nachricht eintrifft – ohne Pause wäre der Status nie sichtbar.
- **Kein Statusdoppel im Telegram-Lauf:** Die Bridge-Schleife erneuert den Status alle `TypingInterval`; ein zusätzlicher Aufruf samt Wartezeit würde jede Plugin-Nachricht nur verzögern. Ein Test sichert diese Grenze (`SendMessageAsync_InsideATelegramRun_LeavesTheStatusToTheBridgesLoop`).
- **Fehler werden geschluckt:** Ein nicht gesetzter Status darf eine zugestellte Trigger-Meldung nicht verhindern.

### [2026-11-11] BUG-ChatScroll – Geöffnete Sitzung startet bei der neuesten Nachricht

**Status:** ✅ (868 Tests grün, Build 0 Fehler)

**Problem:** Nach dem Öffnen/Wechseln einer Sitzung stand die Liste ganz oben statt bei der letzten Nachricht – besonders bei langen Verläufen und wenn in der vorherigen Sitzung hochgescrollt wurde.

**Ursache:** `ChatView.OnMessageScrollChanged` setzte `_followTail = IsNearBottom()` bei **jedem** `ScrollChanged`. Beim Sessionswechsel wächst zuerst der `Extent` (neue Bubbles), während der `Offset` noch der alte ist → `IsNearBottom()` war `false`, also unterblieb der geplante `ScrollToEnd()`.

**Lösung:** `_followTail` fällt nur noch bei echtem Scrollen (`e.OffsetDelta.Y != 0`); ein wachsender `Extent` zieht bei gesetztem Flag aktiv nach. Zusätzlich hängt `ChatView` jetzt an `ChatViewModel.PropertyChanged`: bei `ActiveSession` wird `_followTail = true` gesetzt und zweistufig ans Ende gescrollt (`DispatcherPriority.Loaded`, dann `Background`), weil der erste Durchlauf noch den Extent der alten Sitzung sieht.

**Dateien:**
- `src/App/Views/ChatView.axaml.cs` – `OnViewModelChanged`, `ScrollToEndAfterSessionChange`, neue Logik in `OnMessageScrollChanged`

**Entscheidungen:**
- **Nutzer-Scroll als einziges Signal zum Lösen:** `ExtentDelta` sagt nichts über die Absicht des Nutzers, nur `OffsetDelta`.
- **Zweiter Scroll-Durchlauf ist Pflicht:** Ein einzelner `ScrollToEnd()` läuft gegen den alten Extent, weil das Layout der neuen Bubbles einen Render-Zyklus braucht.

### [2026-11-10] TR-Delivery – Trigger-Ergebnisse an einen Telegram-Chat zustellen

**Status:** ✅ (863 Tests grün, Build 0 Fehler, Lokalisierungs-Check grün)

- **Dateien:**
  - `src/Core/Interfaces/ITriggerDelivery.cs` (neuer Kanal-Vertrag)
  - `src/Core/Services/NullTriggerDelivery.cs` (Default: meldet Fehlschlag statt zu werfen)
  - `src/Core/Models/TriggerDeliveryTarget.cs` (neutrales Zielformat `channel:address`)
  - `src/Core/Models/AgentTrigger.cs` (Eigenschaft `DeliveryTarget`)
  - `src/Core/Models/TriggerValidator.cs` (Prüfung des Ziels)
  - `src/Core/Services/TriggerRunner.cs` (`DeliverResultAsync`)
  - `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (Registrierung)
  - `src/Telegram/TelegramTriggerDelivery.cs` + `TelegramModule.cs` (Modul ersetzt den Null-Default)
  - `src/App/ViewModels/TriggersViewModel.cs` + `src/App/Views/TriggersView.axaml` (Auswahlfeld)
  - `src/Core/Localization/Lang/{de,en}.json`
  - `tests/…/TriggerDeliveryTests.cs` (19 neue Tests)
- **Verifikation:** `dotnet test` ✅ 863/863 · `dotnet build` ✅ 0 Fehler · `tools/Test-Localization.ps1` ✅ Exit 0
- **Entscheidungen:**
  - **Core bleibt transportfrei.** Der Runner kennt nur `ITriggerDelivery` und einen neutralen Zielstring (`telegram:<chatId>`). Das Telegram-Modul hängt sich per `services.Replace(...)` an den Slot des `NullTriggerDelivery` – genau das Muster, das das Modul schon für den Chat-Kanal nutzt.
  - **Zustellung ist unabhängig vom Bestätigungsmodus.** *Still* heißt „keine Desktop-Benachrichtigung“, nicht „kein Bericht“. Eine abgelehnte Zustellung wird geloggt und macht den Lauf nicht kaputt.
  - **Allow-List bleibt das einzige Tor.** `TelegramTriggerDelivery` prüft `IsAllowed` erneut, damit die Zustellung kein Weg an der Freigabe vorbei ist. Es wird pro Bericht ein kurzlebiger Bot-API-Client erzeugt – der Bericht kommt auch an, wenn der Poller gerade nicht läuft.
  - **Auswahl im UI kommt aus den freigegebenen Chats**, nicht aus freiem Text; ein entzogener Chat fällt beim Laden auf „nur in der App“. Eintrag 0 ist der Null-Fall, dadurch ist die ComboBox-Index-Bindung stabil – gleiches Muster wie der Agent-Picker.
- **Gotchas:**
  - `ITriggerDelivery?` ist **optional** im Runner-Konstruktor, damit Tests und Hosts ohne Kanal weiter funktionieren; die DI liefert die Instanz trotzdem immer.
  - Das Feld ist nur sichtbar, wenn mindestens ein Chat freigegeben ist (`HasDeliveryTargets`) – sonst wäre ein Picker mit einem einzigen Eintrag nur Rauschen.
  - Die Chat-Liste wird beim `Refresh`-Kommando neu gelesen; `IAppSettingsService` hat kein Änderungs-Event, ein in den Einstellungen neu freigegebener Chat erscheint also erst nach Aktualisieren.

### [2026-11-10] TG-Model-Click – Modellwechsel per Knopf mit sichtbarer Rückmeldung

**Status:** ✅ (844 Tests grün, Build 0 Fehler, Lokalisierungs-Check grün)

- **Dateien:**
  - `src/Telegram/TelegramIncomingMessage.cs` (neue Eigenschaft `CallbackMessageId`)
  - `src/Telegram/TelegramUpdateParser.cs` (liest `callback_query.message.message_id`)
  - `src/Telegram/TelegramBridge.cs` (`ConfirmModelChoiceAsync`, `HandleModelCallbackAsync`, `ShowModelListAsync`)
  - `tests/…/TelegramSupportTests.cs` (`CallbackMessageId`-Tests)
- **Verifikation:** `dotnet test` ✅ 844/844 · `dotnet build` ✅ 0 Fehler · `tools/Test-Localization.ps1` ✅ Exit 0
- **Entscheidungen:**
  - **Rückmeldung dreifach.** Erst der Toast über `answerCallbackQuery` (sofort am Finger), dann wird die Modellliste **editiert** und die Tasten werden entfernt (kein zweiter Klick auf eine tote Liste), zuletzt eine normale Chat-Antwort `Telegram.Text.ModelSelected` mit dem neuen Modellnamen – die ist auch dann noch da, wenn der Toast verpasst wurde.
  - **Ziel-Nachricht kommt aus dem Callback.** `ConfirmModelChoiceAsync` nimmt `CallbackMessageId` aus dem Update; nur wenn Telegram keine mitliefert (Inline-Ergebnisse), greift der alte Pro-Chat-Merker `_modelListMessages`. Damit wird die *gedrückte* Liste umgeschrieben und nicht die zuletzt gesendete.
  - **Veraltete Auswahl.** Ist der Index nicht mehr in `_modelChoices` (Bot neu gestartet, Liste älter), antwortet der Bot mit `Telegram.Text.ModelStale` statt zu schweigen.
- **Gotchas:**
  - `callback_data` bleibt bei 64 Byte – weiterhin nur `mdl:{index}` / `mdl:reset`, nie die Modell-ID.
  - Das Entfernen der Tasten (`EditMessageTextAsync` mit leerer Buttonliste) klappt nur, solange die Nachricht editierbar ist; `TryEditAsync` schluckt Fehler, der Chat-Text kommt trotzdem.
  - Ohne `allowed_updates = ["message","callback_query"]` liefert `getUpdates` keine Knopf-Drücke – bleibt so gesetzt.

### [2026-11-10] BUG-AVLN5001 – `SystemDecorations` ist in Avalonia 12 veraltet

**Status:** ✅ (App-Build 0 Fehler, keine AVLN5001-Warnung mehr)

- **Dateien:** `src/App/Views/NotificationHostWindow.axaml`
- **Verifikation:** `dotnet build src/App/… -p:BaseOutputPath=artifacts/verifybuild/` ✅ 0 Fehler, AVLN5001 nicht mehr in der Ausgabe
- **Entscheidungen:** In Avalonia 12 heißt die Eigenschaft `WindowDecorations`; `SystemDecorations` bleibt nur als veralteter Alias. Das Host-Fenster ist unsichtbar, `None` bleibt inhaltlich unverändert.
- **Gotchas:** Läuft die App unter dem Debugger, schlägt der Solution-Build mit MSB3021/MSB3027 fehl (gesperrte DLLs in `src/App/bin`) – dann die App stoppen oder mit `-p:BaseOutputPath=…` in ein separates Verzeichnis bauen.

### [2026-11-10] TG-Projekt – Telegram als eigenes csproj + `/model` mit Modellauswahl

**Status:** ✅ (Solution-Build 0 Fehler, 843 Tests grün, Lokalisierungs-Check grün)

- **Dateien:**
  - **neu:** `src/Telegram/AvaloniaAgentWorkspace.Telegram.csproj` (net10.0, `ProjectReference` auf Core) · `src/Telegram/TelegramKernelPluginSource.cs` (`IKernelPluginSource`-Umsetzung) · `src/Core/Interfaces/IKernelPluginSource.cs` · `src/Core/Services/ToolApprovalChannel.cs` (Ersatz für `TelegramApprovalChannel`)
  - **verschoben:** alle 19 Telegram-Dateien von `src/Core/Telegram/` nach `src/Telegram/`, Namespace `AvaloniaAgentWorkspace.Telegram`; `TelegramChannelSettings` und `TelegramAllowedChat` bleiben in Core (`AvaloniaAgentWorkspace.Core.Settings`), weil `AppSettings` sie hält
  - **geändert:** `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (Telegram-Wissen entfernt, enumeriert nun `IKernelPluginSource`) · `src/Core/Services/ToolApprovalPromptRouter.cs` · `src/App/App.axaml.cs` (`AddTelegramModule()`), `src/App/AvaloniaAgentWorkspace.App.csproj`, `PleasantTelegramChatApprovalPrompt.cs`, `TelegramViewModel.cs` · `AvaloniaAgentWorkspace.slnx` (Ordner `/src/Telegram/`) · `tests/…/AvaloniaAgentWorkspace.Tests.csproj`
  - **`/model`:** `src/Telegram/TelegramCommandParser.cs` (`TelegramCommand.Model`, `model`/`models`) · `src/Telegram/TelegramBridge.cs` (`HandleModelCommandAsync`, `ShowModelListAsync`, `SelectModelAsync`, `HandleModelCallbackAsync`, `MatchModel`, `DescribeDefaultModel`, `ApplySessionOverrides`, optionaler `IModelCatalogService`) · `src/Telegram/TelegramBotApi.cs` (eine Taste pro Zeile) · `src/Telegram/TelegramModule.cs` (Katalog in die Bridge) · `de.json`/`en.json` (`Telegram.Text.Model*`, Hilfe erweitert) · `tests/…/TelegramSupportTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 843/843 · `tools/Test-Localization.ps1` ✅ Exit 0
- **Entscheidungen:**
  - **Eigenes Projekt statt Ordner.** Der Channel hängt jetzt nur noch über zwei Verträge an Core: `IKernelPluginSource` (Kernel-Funktion) und `ITelegramBridge` (Einstellungsseite). Core kennt den Kanal nicht mehr und muss beim Löschen des Projekts nicht angefasst werden.
  - **`ToolApprovalChannel` statt `TelegramApprovalChannel`.** Der Freigabekanal ist kanalneutral (eine `AsyncLocal`-Delegatesammlung), deshalb wandert er nach Core; die konkrete Frage stellt weiterhin der Kanal.
  - **Auswahl per Index, nicht per Modell-ID.** `callback_data` ist auf 64 Byte begrenzt – Modell-IDs wie `qwen/qwen2.5-7b-instruct-…` sprengen das. Die Bridge merkt sich pro Chat die Liste und schickt nur den Index (`mdl:3`).
  - **`/model` ohne Argument zeigt die Liste als Inline-Tasten**, `/model <nr|id|name>` wechselt direkt, `/model reset` fällt auf den Agenten-Standard zurück. Eine gewählte ID landet in `ChatSession.ModelOverride`, nicht im `AgentConfig` – andere Chats behalten ihr Modell.
  - **`ApplySessionOverrides`** klont den Agenten mit den Session-Overrides (Modell + Reasoning), damit beide Oberflächen (Desktop, Telegram) denselben Codepfad haben.
- **Gotchas:**
  - Der Telegram-Bot muss in BotFather die Befehle selbst kennen – `/model` muss dort als Command eingetragen werden, sonst zeigt Telegram keine Vorschläge (siehe Antwort im Chat).
  - Eine Tastenreihe pro Modell: mehrere Modellnamen in einer Zeile wurden auf dem Handy abgeschnitten.
  - Der Katalog wird erst beim Aufruf geladen; ist der Anbieter nicht erreichbar, antwortet der Bot mit `Telegram.Text.ModelFailed` statt zu schweigen.

### [2026-11-09] TG-Modul – Telegram als eigenes Modul + Agent-Nachrichten aus dem Kernel

**Status:** ✅ (Solution-Build 0 Fehler, 843 Tests grün, Lokalisierungs-Check grün)

- **Dateien:**
  - **verschoben** nach `src/Core/Telegram/` (19 Dateien per `git mv`, ein Namespace `AvaloniaAgentWorkspace.Core.Telegram`): Modelle `TelegramAllowedChat`, `TelegramBotResult`, `TelegramChannelSettings`, `TelegramChatApprovalRequest`, `TelegramIncomingMessage`, `TelegramInlineButton`; Verträge `ITelegramBotApi`, `ITelegramBridge`, `ITelegramChatApprovalPrompt`, `ITelegramOffsetStore`, `TelegramApprovalChannel`; Umsetzung `TelegramBotApi`, `TelegramBotApiFactory`, `TelegramBridge`, `TelegramCommandParser`, `TelegramMarkupConverter`, `TelegramOffsetStore`, `TelegramUpdateParser`, `NullTelegramChatApprovalPrompt`
  - **neu:** `TelegramRunScope.cs` (AsyncLocal-Chat-ID des laufenden Laufs), `TelegramPlugin.cs` (`[KernelFunction("send_telegram_message")]`), `TelegramModule.cs` (`AddTelegramModule()`)
  - `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (Telegram-Registrierungen raus, `AddTelegramModule()` rein, `TelegramPlugin` im Kernel-Factory registriert) · `src/Core/Telegram/TelegramBridge.cs` (`TelegramRunScope.Begin(message.ChatId)` neben dem Approval-Scope) · `AppSettings.cs`, `ToolApprovalPromptRouter.cs`, `App.axaml.cs`, `PleasantTelegramChatApprovalPrompt.cs`, `TelegramViewModel.cs` (usings) · `de.json`/`en.json` (`Telegram.Plugin.*`, Systemprompt-Hinweis) · `tests/…/TelegramPluginTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 843/843 (5 neue) · `tools/Test-Localization.ps1` ✅ Exit 0
- **Entscheidungen:**
  - **Modul = Ordner, nicht Projekt.** Alles Telegram-Spezifische liegt in `src/Core/Telegram` unter **einem** Namespace, verdrahtet über `AddTelegramModule()`. Ein eigenes csproj wurde verworfen: `AppSettings.Telegram`, die Sprachdienste und `ToolApprovalPromptRouter` leben in Core und würden einen Zyklus bzw. Umbau von `AppSettings` erzwingen.
  - **Kernel-Funktion ohne Chat-Parameter.** `send_telegram_message(text)` schreibt in den Chat, aus dem der Lauf kam. Ein vom Modell gelieferter Chat-Identifier würde die Allow-List als Sicherheitsgrenze aushebeln; der Chat kommt deshalb aus `TelegramRunScope` (AsyncLocal, gleiches Muster wie `TelegramApprovalChannel`). Außerhalb eines Telegram-Laufs antwortet die Funktion mit `Telegram.Plugin.NoChat`, statt einen Chat zu raten.
  - **Die Allow-List bleibt die Grenze.** Auch der Agent darf nicht in einen nicht freigegebenen Chat schreiben (`Telegram.Plugin.NotAllowed`, Log-Warnung, kein API-Aufruf).
  - Das Plugin wird im `ISemanticKernelService`-Factory registriert (`Func<TelegramPlugin>`), damit es erst beim ersten Senden aufgelöst wird und der Bridge nicht vor dem Laden der Settings entsteht.
  - Die Sprachdienste (`ISpeechRecognitionService`, `ISpeechAudioFileService`) bleiben in Core, weil sie provider-, nicht kanalspezifisch sind.
- **Gotchas:**
  - `AddTelegramModule()` steht **nach** der Kernel-Registrierung; das ist unkritisch, weil der Kernel-Singleton die `Func<TelegramPlugin>` erst bei seiner Erzeugung auflöst.
  - Verschieben ohne `git mv` hätte die Historie zerrissen; die Namespace-Umstellung lief bewusst per Edits (kein Bulk-Sed), damit jede Datei geprüft bleibt.
  - Beim Umzug müssen `TelegramChannelSettings` (`ToolApprovalMode`) und `AppSettings` (`TelegramChannelSettings`) die jeweils andere Richtung importieren – Core.Settings ↔ Core.Telegram sind bewusst zyklisch als Ordner, nicht als Projekte.

### [2026-11-09] TG-Typing – „schreibt …“ bleibt sichtbar, solange das Modell arbeitet

**Status:** ✅ (Solution-Build 0 Fehler, 838 Tests grün)

- **Dateien:** `src/Core/Services/Telegram/TelegramBridge.cs` (`AnswerAsync`: `typingScope`/`typingTask` + `finally`; neu `RunTypingLoopAsync`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 838/838
- **Ursache:** Der Indikator wurde vorher nur im Edit-Zweig erneuert, also erst **nach** dem ersten Streaming-Fragment. Während Reasoning, langer Werkzeugaufrufe oder eines offenen Freigabedialogs lief er nach fünf Sekunden ab und kam nicht wieder.
- **Entscheidungen:** Eigene Hintergrundschleife (`RunTypingLoopAsync`) mit `TypingInterval` (4 s, unter der 5-Sekunden-Ablaufzeit der Bot API), an den Lauf gekoppelt über `CreateLinkedTokenSource`; `finally` bricht sie ab und wartet sie ab, damit nach der Antwort kein weiterer „typing“-Ping mehr läuft.

### [2026-11-09] TG-Approval-Shake – Freigabenachricht erreicht das Modell nicht

**Status:** ✅ (Solution-Build 0 Fehler, 838 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/Core/Services/Telegram/TelegramBridge.cs` (`HandleMessageAsync`: `approvedNow`-Flag, früher `return` vor `AnswerAsync`) · `de.json`/`en.json` (`Telegram.Text.Approved` umformuliert)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 838/838 · `tools/Test-Localization.ps1` ✅ Exit 0
- **Entscheidungen:** Nach erfolgreicher Freigabe läuft `HandleMessageAsync` weiter, damit Befehle (`/start`, `/status`, …) wie gewohnt lokal beantwortet werden; nur der `AnswerAsync`-Pfad – also der Weg zum Modell – wird für genau diese eine Nachricht übersprungen. Die Freigabeantwort sagt dem Chat jetzt, dass er die Nachricht erneut senden soll.

### [2026-11-09] BUG-Thread – Cross-Thread-Exception in den Freigabedialogen

**Status:** ✅ (Solution-Build 0 Fehler, 838 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/App/Services/PleasantTelegramChatApprovalPrompt.cs` · `src/App/Services/PleasantToolApprovalPrompt.cs` · `src/Core/Services/Telegram/TelegramBridge.cs` (`IsPromptAvailable`, `RaiseAllowedChatsChanged`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 838/838 · `tools/Test-Localization.ps1` ✅ Exit 0
- **Ursache:** Beide Prompts prüften `IsAvailable` per `desktop.MainWindow is { IsVisible: true }`. `Visual.IsVisible` ist eine **StyledProperty**, und `AvaloniaObject.GetValue<T>(StyledProperty<T>)` ruft `VerifyAccess()` → `InvalidOperationException` „The calling thread cannot access this object because a different thread owns it.“ (Wortlaut identisch mit WPF, daher zunächst fehlgeleitet). Da `prompt.IsAvailable` in `TelegramBridge.TryApproveUnknownChatAsync` **vor** dem `try/catch` stand, stieg die Exception bis in `HandleMessageAsync` und wurde als `Telegram.Error.Generic` („Error: {0}“) in den Chat geschickt. Zweiter Pfad: der `CancellationToken.Register`-Callback schloss den Dialog direkt auf dem abbrechenden (Timer-)Thread.
- **Entscheidungen:** `IsAvailable` prüft nur noch `Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime` (thread-neutral); die Fenster-/Sichtbarkeitsprüfung wandert in `ShowAsync`, das garantiert auf dem UI-Thread läuft und bei fehlendem/unsichtbarem Fenster `false` bzw. `Deny` liefert – gleiches Verhalten wie vorher. `PleasantToolApprovalPrompt.AskAsync` marshallt den Dialogaufbau jetzt ebenfalls über `Dispatcher.UIThread` (bisher wurde er direkt am Aufrufer-Thread erzeugt). Abbrüche schließen den Dialog per `Dispatcher.UIThread.Post(..., DispatcherPriority.Send)`.
- **Gotchas:** Core-seitige Aufrufe von Host-Delegates (`IsAvailable`, `AllowedChatsChanged`) in `try/catch` kapseln – sonst reißt eine fremde UI-Exception den Polling-Loop mit. Details in `.github/skills/avalonia-agent-workspace/SKILL.md` (Gotchas → Threading).

### [2026-11-08] TZ.1–TZ.4 – Zeitpläne in natürlicher Sprache (Parser, Bausteine, Cron, Plugin)

**Status:** ✅ (App-Build 0 Fehler, 812 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/Core/Models/ScheduleInputMode.cs`, `ScheduleFrequency.cs`, `ScheduleParseResult.cs`, `ScheduleBuilder.cs`, `ScheduleDescription.cs`, `CronDescriber.cs` (alle neu) · `src/Core/Interfaces/IScheduleExpressionParser.cs` (neu) · `src/Core/Services/ScheduleExpressionParser.cs`, `ScheduleDescriptionFormatter.cs` (neu) · `src/Core/Plugins/BuiltIn/SchedulingPlugin.cs` (neu) · `src/Core/Plugins/Contracts/PluginPermission.cs`, `src/Core/Plugins/Security/PluginPermissions.cs`, `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/AvaloniaAgentWorkspace.Core.csproj` · `src/App/ViewModels/TriggersViewModel.Schedule.cs` (neu), `src/App/ViewModels/TriggersViewModel.cs`, `src/App/Views/TriggersView.axaml` · `src/Core/Localization/Lang/de.json` + `en.json` · `tests/.../ScheduleExpressionParserTests.cs` (neu, 41), `tests/.../SchedulingPluginTests.cs` (neu, 17), `tests/.../PluginPermissionServiceTests.cs`
- **Verifikation:** `dotnet build src/App/AvaloniaAgentWorkspace.App.csproj "-p:OutDir=…"` ✅ (0 Fehler; der Solution-Build scheitert nur an der laufenden App, die `bin/Debug/net10.0/AvaloniaAgentWorkspace.Core.dll` sperrt) · `dotnet test` ✅ 812/812 · `tools/Test-Localization.ps1` ✅
- **Neue Pakete (Begründung):** `NaturalCron` 1.1.0 + `NaturalCron.CronConverter` 1.0.2 – die Umwandlung „jeden Werktag um 9:00" → `0 9 * * 1-5` ist ein eigener Satz Parser-Regeln mit vielen Sonderfällen; selbst zu schreiben wäre deutlich fehleranfälliger als eine kleine, abhängigkeitsfreie Bibliothek. Sie wird **nur** als Eingabehilfe benutzt (kein Laufzeitpfad), `CronExpressionDescriptor` wurde dagegen **nicht** genommen: die Beschreibung ist ein eigener, schlüsselbasierter `CronDescriber`, weil sonst englische Sätze in der Oberfläche landen würden.
- **Entscheidungen:**
  - **Nur fünfstelliges Cron wird gespeichert.** `AgentTrigger.CronExpression` bleibt das einzige persistierte Format; „natürliche Sprache" und der Baustein-Editor sind reine Eingabehilfen, die darauf abbilden. `TriggerScheduler`/`TriggerValidator` blieben unangetastet.
  - **Drei Modi statt drei Dialoge:** Der Editor bietet *Bausteine* / *Natürlich* / *Cron* als Reiter; ein `CronDescriber` liefert für jeden gespeicherten Ausdruck eine lesbare Beschreibung, und `SyncScheduleEditorFromCron()` stellt beim Bearbeiten den passenden Modus wieder her.
  - **Beschreibung schlüsselbasiert:** `CronDescriber` gibt `ScheduleDescription(Key, Arguments, Days)` zurück, `ScheduleDescriptionFormatter` lokalisiert; für `Schedule.Describe.Weekly` werden die Tagnummern durch die lokalisierten Tagesnamen ersetzt (`{0}` = „Montag, Dienstag, …").
  - **Deutsche Eingaben vorab normalisiert:** `GermanNormalizer` (GeneratedRegex) ersetzt `jeden Werktag`, `Montag bis Freitag`, `wöchentlich` usw. durch NaturalCron-taugliche Formulierungen – erst die normalisierte und die kleingeschriebene Variante gehen an den Parser.
  - **Recht `Scheduling` statt `System`:** Das neue Plugin darf Zeitpläne anlegen, also bekam es eine eigene Fähigkeit (`PluginPermission.Scheduling = 8`), die der Nutzer einzeln freigibt – keine stille Mitbenutzung von `System`.
- **Gotchas:**
  - *„jede Woche"* wird von NaturalCron als `* * * * *` (jede Minute) übersetzt – solche Formulierungen sind bewusst nicht in den Beispielen, weil sie den Nutzer in die Irre führen würden.
  - NaturalCron v1 kennt **keine** nicht zusammenhängenden Wochentagslisten; „Montag und Donnerstag" fällt auf den Fehlerpfad (`Trigger.Natural.Error.Unknown` mit Beispielen) statt auf einen falschen Ausdruck.
  - Die Beispielsätze im Natürlich-Modus liegen als **Schlüsselliste** im ViewModel und werden erst zur Laufzeit lokalisiert; ein Sprachwechsel aktualisiert sie über `RefreshScheduleLocalizedText()`.
  - `PluginPermission`-Tests brachen durch den neuen Wert: `Parse("7")` ist jetzt `FileSystem|Network|System` und `All` = 15 – `PluginPermissionServiceTests` wurde entsprechend korrigiert.
  - Die Beispiel-Buttons im `ItemsControl` brauchen `x:CompileBindings="False"` + `$parent[ItemsControl]`-Pfad, sonst schlägt der kompilierte Binding-Ausdruck fehl.
  - `Schedule.Describe.*`/`Trigger.Natural.*` erscheinen im Lokalisierungs-Check als „never referenced" (dynamische Keys) – erwartet.

### [2026-11-08] TN.3 – Benachrichtigungszentrum (Verlauf, Seite, erneutes Anbieten)

**Status:** ✅ (Build grün, 752 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/Core/Interfaces/IOpenDecisionService.cs` (neu), `src/Core/Services/OpenDecisionService.cs` (neu), `src/Core/Models/NotificationHistoryEntry.cs`, `src/Core/Services/NotificationHistoryService.cs`, `src/Core/Services/UserDecisionService.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/ViewModels/NotificationsViewModel.cs` (neu), `src/App/ViewModels/NotificationItemViewModel.cs` (neu), `src/App/Views/NotificationsView.axaml` + `.axaml.cs` (neu), `src/App/ViewModels/MainViewModel.cs`, `src/App/Views/MainWindow.axaml` + `.axaml.cs`, `src/App/App.axaml.cs`, `src/Core/Localization/Lang/de.json` + `en.json`, `tests/.../NotificationCenterTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (752/752, 14 neue) · `tools/Test-Localization.ps1` ✅ (ExitCode 0)
- **Entscheidungen:**
  - **`OptionLabels` im Verlauf:** Der Verlauf speichert jetzt auch die Button-Texte. Ein erneut angebotener Toast darf nicht die nackten IDs (`yes`/`no`) zeigen; ältere Dateien fallen auf die IDs zurück.
  - **Kürzen schützt offene Entscheidungen:** `TrimToCapacity` wirft zuerst die ältesten *gelesenen* Einträge weg. Sonst könnte ein voller Verlauf eine unbeantwortete Frage stillschweigend löschen – genau die soll aber den Neustart überleben.
  - **Erneutes Anbieten aus Core, nicht aus der UI:** `IOpenDecisionService.ReofferAsync` liest den Verlauf und geht über `IHostNotificationService`. Damit ist das Verhalten ohne Avalonia testbar und läuft beim Start im Hintergrund.
  - **Verlauf-Ereignisse werden auf den UI-Thread marschiert:** Benachrichtigungen entstehen auch in Hintergrund-Threads (Trigger, Plugin); `OnHistoryChanged` prüft `CheckAccess()` und postet sonst.
  - **Eigenes Kommando pro Optionsknopf:** Verschachtelte `DataTemplates` mit `ItemsControl` verbieten `$parent[...]`-Bindings unter kompilierten Bindings – deshalb hat `NotificationOptionViewModel` ein eigenes `ChooseCommand`.
  - **Tray zeigt höchstens fünf Einträge plus „Benachrichtigungen öffnen":** Der Verlauf als Seite ist der vollständige Ort; ein 200-Zeilen-Untermenü wäre unbenutzbar.
- **Gotchas:**
  - Severity-Keys (`Notifications.Severity.*`) werden dynamisch zusammengesetzt und erscheinen deshalb im Lokalisierungs-Check als „never referenced" – erwartet.
  - `NotificationHistoryService` lud vorher mit `.Take(_capacity)`; beim Laden darf nicht mehr stumpf abgeschnitten werden, sonst gehen offene Entscheidungen beim Neustart verloren.

### [2026-11-08] Global-Prompt – Eigene Anweisungen für alle Agenten

**Status:** ✅ (Build grün, 738 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/Core/Settings/AppSettings.cs`, `src/Core/Models/SystemPromptComposer.cs` (neu), `src/Core/Services/SemanticKernelService.cs`, `src/App/ViewModels/SettingsViewModel.cs`, `src/App/Views/SettingsView.axaml`, `src/Core/Localization/Lang/de.json` + `en.json`, `tests/.../SystemPromptComposerTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (738/738) · `tools/Test-Localization.ps1` ✅ (ExitCode 0)
- **Entscheidungen:**
  - **Zwei Systemnachrichten statt einer zusammengeklebten:** Der globale Text und der Agent-Prompt bleiben getrennt. So ist im Verlauf erkennbar, was der Nutzer vorgegeben hat und was zum Agenten gehört; ein späterer Agent-Import überschreibt die Nutzer-Vorgabe nicht.
  - **Globale Vorgabe gewinnt immer, der Agent-Prompt nicht:** Bringt der Aufrufer bereits eine eigene Systemnachricht mit, tritt der Agent-Prompt zurück (er würde mit der expliziten Rahmung konkurrieren), der globale Text bleibt. Diese Regel liegt in `SystemPromptComposer.Compose` und ist damit testbar, ohne einen Kernel zu bauen.
  - **`ComposeSingle` für Pfade mit nur einer Systemnachricht:** Viele Provider akzeptieren genau eine Systemnachricht; die Hilfsmethode fügt die Blöcke mit einer Leerzeile zusammen.
  - **Speichern bei jeder Änderung** wie beim Datenverzeichnis – kein Extra-Speichern-Knopf. Der Text ist reine Absicht des Nutzers, ein halb getippter Satz schadet nicht.
  - **„Vorlage einfügen" statt starrer Voreinstellung:** Der Knopf setzt einen lokalisierten Beispieltext (Sprache, Knappheit, Fachbegriffe, Code) in das Feld. Er ist editierbar und wird danach wie eigener Text behandelt – die App prescht nicht mit einer unsichtbaren Vorgabe vor.
- **Gotchas:**
  - `BuildChatHistory` war `static`; für den Zugriff auf `_settings.Current.GlobalSystemPrompt` musste sie zur Instanzmethode werden (Aufrufer unverändert).
  - Die Blöcke werden **von hinten nach vorn** an Index 0 eingefügt (`for (var index = prompts.Count - 1; ...)`), sonst steht die Reihenfolge auf dem Kopf.
  - Leere Texte dürfen keine leere Systemnachricht erzeugen – einige Provider antworten darauf mit 400. `Compose` filtert deshalb per `IsNullOrWhiteSpace` und trimmt.

### [2026-11-08] TR.3 – Trigger-Verwaltung (UI)

**Status:** ✅ (Build grün, 738 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/App/ViewModels/TriggersViewModel.cs` (neu), `src/App/ViewModels/TriggerItemViewModel.cs` (neu), `src/App/Views/TriggersView.axaml` + `.axaml.cs` (neu), `src/App/Views/MainWindow.axaml`, `src/App/ViewModels/MainViewModel.cs`, `src/App/App.axaml.cs`, `src/Core/Localization/Lang/de.json` + `en.json`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (738/738) · `tools/Test-Localization.ps1` ✅
- **Entscheidungen:**
  - **Eigene Navigationsseite** (`Nav.Triggers`) statt Bereich in den Einstellungen: Trigger sind ein eigenständiger Arbeitsbereich mit Liste und Editor, kein Schalter.
  - **Änderungen sofort wirksam:** Das ViewModel schreibt über `ITriggerService` in die Einstellungen; der Scheduler liest bei jedem Tick neu. Kein Neustart, keine Ereignis-Kette.
  - **Agent-Auswahl über `SelectedIndex`**, nicht `SelectedItem` – ein Sprachwechsel darf die Auswahl nicht verlieren.
  - **„Jetzt ausführen" läuft durch denselben Weg wie ein regulärer Lauf**, inklusive Bestätigungsmodus. Ein Test-Knopf, der die Bestätigung überspringt, wäre eine Hintertür.
  - **Vorschau des nächsten Feuerns** kommt aus `CronExpression.GetNextOccurrence`, nicht aus einer zweiten eigenen Rechnung.
- **Gotchas:**
  - Validierungsmeldungen werden **dynamisch** zusammengesetzt (`Trigger.Validation.*`) – der Lokalisierungs-Check meldet diese Keys als „defined but never referenced". Das ist erwartet und kein Fehler.
  - `ComboBox` in Avalonia 12 verliert bei `SelectedItem`-Bindung plus Sprachwechsel die Auswahl; konsequent `SelectedIndex` verwenden.

### [2026-11-08] TR.2 – Trigger-Ausführung mit Bestätigung per Toast

**Status:** ✅ (Build grün, 738 Tests grün)

- **Dateien:** `src/Core/Services/TriggerRunner.cs` (neu), `src/Core/Interfaces/ITriggerService.cs`, `src/Core/Models/TriggerRunRecord.cs`, `src/Core/Services/TriggerRunLog.cs`, `src/Core/Localization/Lang/de.json` + `en.json`, `tests/.../TriggerServiceTests.cs`
- **Verifikation:** `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (738/738)
- **Entscheidungen:**
  - **Kein eigener Ausführungspfad:** `TriggerRunner` ruft `ISemanticKernelService.StreamAsync` mit einem `AgentConfig` auf. Damit gelten Rechte-Prüfung (3.9/3.10) und Freigabestufe (5.12) unverändert – Automatik ist kein Sonderweg an der Sicherheit vorbei.
  - **Trigger-Sitzung nur im Speicher** (`ConcurrentDictionary`, letzte 20 Nachrichten): Eine Hintergrund-Automatik darf nicht in die Chat-Historie schreiben, die die Chat-Seite besitzt.
  - **Drei Modi:** `Silent` (ohne Hinweis), `Notify` (führt aus, meldet das Ergebnis), `Confirm` (fragt vorher über `IUserDecisionService` mit *Ausführen* / *Überspringen*).
  - **Ablehnung und Timeout sind ein regulärer Ausgang** („übersprungen"), kein Fehler – protokolliert mit Start, Ende, Dauer und Ausgang.
  - **Überlappungsschutz** über ein `ConcurrentDictionary` laufender Trigger-IDs; ein zweiter Lauf desselben Triggers wird verworfen, nicht eingereiht.
- **Gotchas:**
  - Antworten werden als Stream konsumiert und zusammengesetzt; `SendAsync` wäre einfacher, verliert aber die Abbruchmeldung des Streams.
  - Fehler im Lauf müssen als Toast **und** als Lauf-Eintrag landen, sonst bleibt eine kaputte Automatik unsichtbar.

### [2026-11-08] TR.1 – Trigger-Modell + Scheduler (Core, UI-frei)

**Status:** ✅ (Build grün, 738 Tests grün)

- **Dateien:** `src/Core/Models/AgentTrigger.cs`, `CronExpression.cs`, `TriggerKind.cs`, `TriggerValidator.cs`, `TriggerValidationIssue.cs`, `TriggerRunRecord.cs` (alle neu), `src/Core/Interfaces/ITriggerScheduler.cs` + `ITriggerService.cs` + `ITriggerRunLog.cs` (neu), `src/Core/Services/TriggerScheduler.cs` + `TriggerService.cs` + `TriggerRunLog.cs` (neu), `src/Core/Settings/AppSettings.cs` (`Triggers`), `src/Core/AvaloniaAgentWorkspace.Core.csproj`, `tests/.../CronExpressionTests.cs`, `TriggerSchedulerTests.cs`, `TriggerServiceTests.cs`, `TriggerValidatorTests.cs` (neu)
- **Verifikation:** `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (738/738)
- **Entscheidungen:**
  - **Neues NuGet-Paket mit Begründung:** `NCrontab.Scheduler` 2.1.23 (zieht `NCrontab`), weil ein handgeschriebener Cron-Parser Listen, Bereiche, Schritte, Monats-/Wochentagsnamen und die „eines von zwei Tagesfeldern"-Regel selbst nachbauen müsste. `CronExpression` ist nur eine dünne, testbare Hülle um `CrontabSchedule`.
  - **Fünf Felder sind Pflicht:** NCrontab akzeptiert auch sechs Felder mit Sekunden; die App pinnt sich auf fünf, damit aus „jede Minute" nicht still „jede Sekunde" wird.
  - **Tick statt Timer pro Trigger:** Der Scheduler liest bei jedem Tick (Standard 20 s) die Einstellungen neu und feuert, was fällig ist. Damit wirkt eine Änderung ohne Ereignis-Verkabelung, und der Scheduler bleibt ohne Uhr-Abstraktion testbar.
  - **Start-Trigger genau einmal** pro Prozess (`_startupFired`-Set), nicht bei jedem Tick.
  - **Fehlkonfiguration wird sichtbar:** Ungültiger Cron-Ausdruck oder ein nicht bindbarer Webhook-Port werden als Lauf-Eintrag protokolliert, der Trigger wird **nicht** still deaktiviert.
  - **Datei-Trigger mit 2-Sekunden-Entprellung** – Editoren schreiben mehrfach, ein Lauf pro Speichervorgang genügt.
- **Gotchas:**
  - Der Scheduler läuft ohne UI-Thread; alles, was in die UI greift, muss über `Dispatcher.UIThread` gehen.
  - `FileSystemWatcher` und `HttpListener` müssen beim Ändern/Entfernen eines Triggers **entsorgt** werden, sonst bleibt der Port belegt und ein erneutes Aktivieren scheitert.

### [2026-11-08] TN.2 – Agent fragt per Toast (Entscheidung ohne Chat)

**Status:** ✅ (Build grün, 738 Tests grün)

- **Dateien:** `src/Core/Plugins/BuiltIn/NotifyPlugin.cs` (neu), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`, `src/Core/Services/UserDecisionService.cs` (neu), `src/Core/Interfaces/IUserDecisionService.cs` (neu), `src/Core/Services/TriggerRunner.cs`, `src/Core/Localization/Lang/de.json` + `en.json`, `tests/.../NotificationTests.cs`
- **Verifikation:** `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (738/738)
- **Entscheidungen:**
  - **Ein Dienst für beide Wege:** `UserDecisionService` bedient sowohl das `Notify`-Plugin als auch die Trigger-Bestätigung. Es gibt genau eine Stelle, die weiß, wie aus einer Frage eine Antwort wird.
  - **Serialisierung über `SemaphoreSlim(1,1)`:** Es ist immer nur eine Entscheidung offen; eine zweite Frage wartet, statt einen konkurrierenden Toast zu zeigen.
  - **Timeout (Standard 5 min) liefert einen Text, keine Ausnahme:** Das Modell bekommt „keine Antwort" und formuliert weiter – ein hängender Tool-Aufruf wäre für den Agenten nicht unterscheidbar von einem Absturz.
  - **Jede Entscheidung wird protokolliert** (Zeitpunkt, Frage, Optionen, Antwort, Quelle) – das ist die Datenquelle für TN.3.
  - **Leere Frage oder keine Optionen** ⇒ sofort „keine Antwort", ohne Toast.
- **Gotchas:**
  - Das Plugin braucht `ILocalizationService` auch in Core-Tests; der Fallback-Text darf nicht als Literal im Plugin stehen (i18n-Regel).
  - `ask_user` blockiert den Tool-Aufruf; die `CancellationToken` des Aufrufs muss bis in `WaitAsync` durchgereicht werden, sonst bleibt ein abgebrochener Chat an der Frage hängen.

### [2026-11-08] TN.1 – Benachrichtigungsdienst (Toasts ohne Chat)

**Status:** ✅ (Build grün, 738 Tests grün)

- **Dateien:** `src/Core/Interfaces/IHostNotificationService.cs`, `INotificationHistoryService.cs`, `IUserDecisionService.cs` (alle neu), `src/Core/Models/NotificationRequest.cs`, `NotificationResult.cs`, `NotificationSeverity.cs`, `NotificationHistoryEntry.cs` (neu), `src/Core/Services/NullHostNotificationService.cs`, `NotificationHistoryService.cs`, `UserDecisionService.cs` (neu), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/Services/AvaloniaHostNotificationService.cs` (neu), `src/App/Views/NotificationHostWindow.axaml` + `.axaml.cs` (neu), `src/App/App.axaml.cs`, `src/Core/Localization/Lang/de.json` + `en.json`, `tests/.../NotificationTests.cs`
- **Verifikation:** `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (738/738)
- **Entscheidungen:**
  - **Avalonias eigene Benachrichtigungen** (`WindowNotificationManager`), kein PleasantUI-`Snackbar` – der Toast muss auch dann erscheinen, wenn kein PleasantUI-Fenster offen ist.
  - **Eigenes, immer vorhandenes Host-Fenster** (`NotificationHostWindow`) als `TopLevel`: Der Manager hängt daran, nicht am Hauptfenster. Damit funktionieren Toasts im Tray-Betrieb ohne sichtbares Fenster.
  - **`NullHostNotificationService` + `TryAddSingleton`** als Fallback: Headless-Läufe und Tests scheitern nie an einer Benachrichtigung.
  - **`NotificationResult` statt Ausnahme:** Timeout oder Schließen ohne Klick ⇒ `None`. Anzeigefehler werden geloggt, nie geworfen.
  - **Thread-Marshalling im Dienst:** Aufrufe aus beliebigem Thread landen über `Dispatcher.UIThread` auf der UI.
- **Gotchas:**
  - `WindowNotificationManager` verliert seine Position, wenn das Host-Fenster zerstört wird; das Fenster bleibt deshalb am Leben und wird nur versteckt.
  - Ein `TopLevel` muss vor dem ersten Toast vollständig geladen sein, sonst wirft der Manager beim ersten `Show`.
  - Der Manager ist kein DI-Dienst von Avalonia – er wird in `App.axaml.cs` erzeugt und in `AvaloniaHostNotificationService` hineingereicht.

### [2026-11-08] 5.12 – Berechtigungsstufe für Tool-Aufrufe

**Status:** ✅ (Build grün, 661 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/Core/Models/ToolApprovalMode.cs` (neu), `src/Core/Models/ToolApprovalModeJsonConverter.cs` (neu), `src/Core/Models/ToolApprovalPolicy.cs` (neu), `src/Core/Models/ToolApprovalContext.cs` (neu), `src/Core/Models/ToolApprovalRequest.cs` (neu), `src/Core/Models/ToolApprovalChoice.cs` (neu), `src/Core/Models/ToolApprovalDecision.cs` (neu), `src/Core/Models/ToolApprovalOptions.cs` (neu), `src/Core/Interfaces/IToolApprovalService.cs` (neu), `src/Core/Interfaces/IToolApprovalPrompt.cs` (neu), `src/Core/Interfaces/ISemanticKernelService.cs`, `src/Core/Services/ToolApprovalService.cs` (neu), `src/Core/Services/ToolApprovalScope.cs` (neu), `src/Core/Services/ToolApprovalFunctionFilter.cs` (neu), `src/Core/Services/NullToolApprovalPrompt.cs` (neu), `src/Core/Services/SemanticKernelService.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/Models/ChatSession.cs`, `src/Core/Localization/Lang/de.json` + `en.json`, `src/App/ViewModels/ToolApprovalDialogViewModel.cs` (neu), `src/App/Views/ToolApprovalDialogView.axaml` + `.axaml.cs` (neu), `src/App/Services/PleasantToolApprovalPrompt.cs` (neu), `src/App/App.axaml.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `tests/.../ToolApprovalTests.cs` (neu), `tests/.../PromptVariableResolverTests.cs`, `tests/.../McpServerServiceTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (661/661) · `tools/Test-Localization.ps1` ✅ (290 referenzierte Keys, 2 Kataloge)
- **Entscheidungen:**
  - **Drei Stufen wie bei GitHub Copilot:** `Autopilot` (nie fragen), `Manual` (jeder Aufruf fragt), `AllowForSession` (einmal fragen, danach stillschweigend erlaubt). Die Stufe liegt an `ChatSession.ToolApprovalMode` und wird mit der Sitzung persistiert.
  - **Durchsetzung als Semantic-Kernel-Filter, nicht im Service:** `ToolApprovalFunctionFilter : IFunctionInvocationFilter` sitzt zentral vor jedem Funktionsaufruf. Damit gilt die Freigabe für *alle* Plugins (eingebaut, dynamisch, MCP, UTCP), ohne dass jeder Plugin-Autor davon wissen muss.
  - **Kontext per `AsyncLocal`:** Der Filter kennt keine Sitzung; `ToolApprovalScope.Begin(context)` setzt sie pro Aufruf. `null` bedeutet „Host ohne Chat-Sitzung ⇒ alles erlaubt" – so bleiben Hintergrund-Agenten, Tests und Trigger lauffähig.
  - **Ablehnung erzeugt ein Ergebnis, keinen Abbruch:** Semantic Kernel 1.82 hat im Filter keinen `Terminate`. Eine Ablehnung setzt `context.Result = new FunctionResult(context.Function, "The user denied this tool call.")` und ruft `next()` **nicht** auf – das Modell bekommt also eine normale Fehlerantwort und formuliert weiter.
  - **Freigaben nur im Speicher:** `ToolApprovalService` hält die Erlaubnisse pro Sitzungs-Id in einem `ConcurrentDictionary`. Sie überleben keinen Neustart – bewusst, denn eine dauerhafte „immer erlauben"-Liste wäre eine Sicherheitslücke ohne Widerruf.
  - **Dialog in App, Frage in Core:** `IToolApprovalPrompt` ist die Naht. Core registriert `NullToolApprovalPrompt` (lehnt immer ab), die App ersetzt sie durch `PleasantToolApprovalPrompt` und rendert `ToolApprovalDialogView` in einem PleasantUI-`ContentDialog`.
  - **Auswahl über `SelectedIndex`** (`ToolApprovalOptions.All` ist deckungsgleich mit den Enum-Werten) – dieselbe Regel wie bei der Reasoning-Stufe, damit ein Sprachwechsel die Auswahl nicht verliert.
- **Gotchas:**
  - Eine Instanz-Eigenschaft namens `ToolApprovalOptions` im ViewModel **verdeckt** die statische Klasse gleichen Namens und erzeugt CS1061/CS0446/CS1503. Die Eigenschaft heißt deshalb `ToolApprovalLevels`.
  - `FunctionInvocationContext` hat **keinen öffentlichen Konstruktor** – Filter-Tests müssen über einen echten `Kernel` laufen (`Kernel.CreateBuilder()`, Filter per DI als `IFunctionInvocationFilter` registrieren, `kernel.InvokeAsync(...)`).
  - `ToolApprovalScope.Begin` muss `ToolApprovalContext?` akzeptieren, sonst entstehen CS8604-Warnungen an den Aufrufstellen in `SemanticKernelService`.
  - Beide Kernel-Test-Fakes (`PromptVariableResolverTests`, `McpServerServiceTests`) mussten die neue `ToolApprovalContext?`-Signatur von `SendAsync`/`StreamAsync` mitbekommen.
  - Der Filter braucht `Microsoft.Extensions.DependencyInjection.AddSingleton` – fehlt das `using` in der Testdatei, meldet sich `IServiceCollection` ohne `AddSingleton`.

### [2026-11-08] MP.11 – Reasoning-Stufe pro Agent und pro Sitzung

**Status:** ✅ (Build grün, 645 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/Core/Models/ReasoningEffortLevel.cs` (neu), `src/Core/Models/ReasoningEffortLevelJsonConverter.cs` (neu), `src/Core/Models/ReasoningEffortPolicy.cs` (neu), `src/Core/Models/ReasoningEffortOptions.cs` (neu), `src/Core/Models/AgentConfig.cs`, `src/Core/Models/ChatSession.cs`, `src/Core/Services/SemanticKernelService.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/ViewModels/AgentItemViewModel.cs`, `src/App/ViewModels/AgentEditorViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/App/Views/AgentEditorView.axaml`, `src/Core/Localization/Lang/de.json` + `en.json`, `tests/.../ReasoningEffortOptionsTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (645/645) · `tools/Test-Localization.ps1` ✅ (289 referenzierte Keys, 2 Kataloge à 400 Keys)
- **Entscheidungen:**
  - **Zwei Ebenen statt einer:** `AgentConfig.ReasoningEffort` ist der Agent-Standard, `ChatSession.ReasoningEffortOverride` (`null` = kein Override) die Sitzungswahl. Wie beim Modell wird der Agent-Wert als "kein Override" gespeichert, damit eine spätere Änderung im Agent-Editor die laufende Sitzung noch erreicht.
  - **`Off` und `Default` senden beide nichts.** `ChatReasoningEffortLevel` kennt kein "aus"; `Off` ist deshalb nur die ***ausdrückliche*** Absage des Nutzers (sichtbar in UI und Log), kein erfundener Wire-Wert. `ReasoningEffortPolicy.ToWireValue` liefert `null` für beide.
  - **Provider-Prüfung ohne neues Feld:** `AgentConfig` hat keine Profil-Id, deshalb entscheidet `IModelProviderCatalog.ActiveProfile.Kind` über `ReasoningEffortPolicy.IsSupportedBy`. OpenRouter/OpenAI-kompatibel bekommen die Stufe, LM Studio und Ollama nicht (die steuern das Nachdenken in ihren eigenen Modelleinstellungen). Der gespeicherte Wert wird nie umgeschrieben – mit einem anderen Provider wirkt er wieder.
  - **Warnung statt Deaktivierung:** Erfüllt die Stufe keinen Empfänger, bleibt die Auswahl bedienbar und eine lokalisierte Zeile erklärt warum (`Reasoning.Unsupported` mit Stufe + Provider-Name, `Reasoning.ModelUnsupported` wenn der Katalog sagt, dass das Modell gar nicht denkt).
  - **Auswahl-Logik in Core, Anzeige in App:** Nur `src/Core` wird von den Tests referenziert, deshalb kennt `ReasoningEffortOptions` die Reihenfolge und die Caption-***Keys***; `ChatViewModel`/`AgentEditorViewModel` setzen die lokalisierten Texte ein.
  - **Binding über `SelectedIndex`, nicht `SelectedItem`:** Die Listenreihenfolge ist bewusst deckungsgleich mit den Enum-Werten (`Off`=1 … `High`=4), also gilt `Index == (int)Level` (0 = "Agent entscheidet" bzw. `Default`). Dadurch überlebt die Auswahl jeden Sprachwechsel, ohne dass Options-Objekte identisch sein müssen.
  - `ResolveRequestAgent` kopiert den Agent jetzt auch dann, wenn **nur** die Reasoning-Stufe übersteuert ist, und setzt `ReasoningEffort` immer auf der Kopie – der gespeicherte Agent bleibt unberührt.
- **Gotchas:**
  - `OpenAIPromptExecutionSettings.ReasoningEffort` ist `object?` und kennt nur Low/Medium/High; `SemanticKernelService.ApplyReasoningEffort` bricht deshalb für `Default`/`Off` ab und protokolliert sonst die gesendete Stufe.
  - Der JSON-Konverter liest tolerant: ein unbekannter Wert (z. B. `ExtraHigh` aus einer älteren/neueren Datei) wird zu `Default`, statt das Laden der Agenten oder Sessions zu sprengen.
  - `ChatViewModel` hat einen neuen Konstruktor-Parameter (`IModelProviderCatalog`); er wird über die Core-DI aufgelöst, es gibt keine manuelle Instanziierung im Code.
  - `AgentItemViewModel.ReasoningEffortIndex` ist der `int`-Brücke zum ComboBox und meldet sich per `[NotifyPropertyChangedFor]`, wenn sich die Stufe anders ändert.

### [2026-11-08] 3.10 – Eigene Plugin-Berechtigungen

**Status:** ✅ (Build grün, 620 Tests grün, Lokalisierungs-Check grün)

- **Dateien (Core):** `src/Core/Plugins/Contracts/PluginCustomPermission.cs` (neu), `.../IPluginCustomPermissions.cs` (neu), `.../PluginPermissionDeclaration.cs` (neu), `src/Core/Plugins/Security/PluginCustomPermissions.cs` (neu), `.../PluginPermissionToggle.cs` (neu), `.../PluginPermissionEditor.cs` (neu), `src/Core/Interfaces/IPluginPermissionDialogService.cs` (neu), `src/Core/Services/NullPluginPermissionDialogService.cs` (neu), `src/Core/Interfaces/IPluginPermissionService.cs`, `src/Core/Services/PluginPermissionService.cs`, `src/Core/Interfaces/INuGetPluginLoader.cs`, `src/Core/Services/NullNuGetPluginLoader.cs`, `src/Core/Plugins/Composition/ComposedPlugin.cs`, `src/Core/Plugins/Security/PluginPermissionDeniedException.cs`, `src/Core/Plugins/Marketplace/DynamicPluginLoader.cs`, `src/Core/Settings/AppSettings.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`
- **Dateien (App):** `src/App/Services/PleasantPluginPermissionDialogService.cs` (neu), `src/App/ViewModels/PluginPermissionDialogViewModel.cs` (neu), `src/App/Views/PluginPermissionDialogView.axaml` + `.axaml.cs` (neu), `src/App/ViewModels/InstalledPluginPermissionRowViewModel.cs` (neu), `src/App/ViewModels/InstalledPluginItemViewModel.cs`, `src/App/ViewModels/PluginManagerViewModel.cs`, `src/App/ViewModels/MarketplacePackageItemViewModel.cs`, `src/App/Views/PluginManagerView.axaml`, `src/App/App.axaml.cs`, `src/Core/Localization/Lang/de.json` + `en.json`
- **Tests:** `PluginCustomPermissionsTests.cs` (neu), `PluginPermissionServiceCustomTests.cs` (neu), `PluginPermissionEditorTests.cs` (neu), `DynamicPluginLoaderTests.cs` (4 neue Tests)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (620/620) · `tools/Test-Localization.ps1` ✅ (de/en je 388 Keys)
- **Entscheidungen:**
  - Der Vertrag ist **optional** (`IPluginCustomPermissions` neben `IAgentPlugin`): ein Paket ohne eigene Rechte bleibt unverändert, MEF liefert die Schnittstelle nur bei Bedarf.
  - Rechte-IDs sind `{pluginId}/{name}`. `PluginCustomPermissions.Validate` verwirft fremde IDs, entdoppelt mehrfach deklarierte und meldet sie als `InvalidCustomPermissionIds`; damit kann kein Paket ein Recht eines anderen überschreiben und der Nutzer sieht trotzdem, dass die Deklaration fehlerhaft war.
  - Die Fähigkeiten eines **komponierten** Pakets sind die Vereinigung der Enum-Flags und aller Custom-IDs seiner Beitragenden (`ComposedPlugin.Declaration`) – ein Paket mit mehreren Plugins bekommt eine gemeinsame Freigabe.
  - Die Freigabe wird in `AppSettings.PluginCustomPermissions` als `Dictionary<string, List<string>>` gespeichert; IDs werden normalisiert (trim + lower invariant). Beim Aktivieren prüft `PruneCustomApprovals` gegen die aktuelle Deklaration und räumt nicht mehr deklarierte IDs still ab, damit eine handbearbeitete Settings-Datei nie ein Recht vergibt.
  - `SetGranted(None)` löscht nur die Enum-Freigabe (die Custom-Rechte sind eine eigene Freigabe), `Revoke` löscht beides – sonst behielte ein entzogenes Paket seine eigenen Rechte.
  - Der Dialog ist zweigeteilt: `PluginPermissionEditor`/`PluginPermissionToggle` liegen UI-frei in Core (nur `INotifyPropertyChanged`) und sind vollständig testbar, weil das Test-Projekt nur Core referenziert. `PluginPermissionDialogViewModel` in `src/App` ist eine dünne Hülle für die `ObservableCollection`s und Commands.
  - PleasantUI-`ContentDialog` hat **keinen** `Title` und **keine** Button-Eigenschaften: die Überschrift steht im `Content` (eigene `UserControl`), die Schaltflächen *Alle entziehen* / *Abbrechen* / *Übernehmen* im `BottomPanelContent`.
  - `ShowAsync()` liefert nur `Task`; das Ergebnis kommt über ein `RequestClose`-Event des ViewModels, das die Auswahl festhält und `dialog.CloseAsync()` auslöst. Fehlt das Hauptfenster (headless/Tests), gibt der Dienst `null` zurück – der Aufrufer behält dann die bestehende Freigabe.
  - Änderungen werden **erst bei *Übernehmen*** persistiert, nicht pro Klick; *Abbrechen* stellt den vorherigen Stand wieder her. Das Inline-Panel im Plugin-Manager bleibt als Schnellzugriff und persistiert sofort.
  - Custom-Rechte tragen den Text des Pakets und werden ausdrücklich als „nicht übersetzt“ gekennzeichnet; destruktive Rechte sind hervorgehoben.
  - `IPluginPermissionDialogService` hat eine `Null`-Umsetzung + `TryAddSingleton`, damit Core-Hosts und Tests ohne UI immer einen Dienst auflösen können.
- **Gotchas:**
  - `PluginCustomPermission` ist ein `readonly record struct` – `FirstOrDefault(...)?.DisplayName` ist ein Compilerfehler (`CS0023`); die Anzeigenamen werden über eine explizite Schleife aufgelöst.
  - `PluginPermissionEditor` meldet `IsDirty` nur bei `IsChanged` des Schalters, nicht bei jedem `PropertyChanged` – sonst feuert es pro Klick doppelt (einmal für `IsGranted`, einmal für `IsChanged`).
  - `HasAnyGrant` bezieht sich auf die **bestehende** Freigabe (`InitiallyGranted`), nicht auf die offene Auswahl: nach *Alle entziehen* ist es bis zum Übernehmen weiterhin `true`. Tests dürfen das nicht als „Zustand nach Klick“ lesen.
  - `PermissionsChanged` feuert nur bei tatsächlicher Änderung (kein Event bei einem No-Op wie `Revoke` auf ein unbekanntes Paket).
  - Ein `ContentDialog` ohne `Window` lässt sich nicht anzeigen – `ShowAsync(window)` braucht ein echtes `TopLevel`.
  - Dialog-Texte liegen unter `Plugin.Permission.Dialog.*`, der Consent-Zusatz unter `Plugin.Permission.ConsentCustom` (mit `{0}` für die Namensliste).

### [2026-11-08] Chat-Scroll – Sprung-Buttons für die Nachrichtenliste

**Status:** ✅ (Build grün, 564 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/App/Views/ChatView.axaml`, `src/App/Views/ChatView.axaml.cs`, `src/Core/Localization/Lang/de.json` + `en.json`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (564/564) · `tools/Test-Localization.ps1` ✅ (de/en je 371 Keys) · App startet fehlerfrei
- **Entscheidungen:**
  - Die Buttons liegen als **Overlay** in derselben Grid-Zeile wie der `MessageScroller` (später im Baum = weiter oben im Z-Index), nicht in einem zusätzlichen Wrapper: kein Re-Indent des kompletten Nachrichtenblocks, keine Änderung an der Grid-Struktur.
  - Die Sichtbarkeit ist an die Scrollposition gekoppelt statt an die Nachrichtenzahl: oben-unten nur, wenn `Offset.Y > 0.5`, unten-unten nur, wenn der Abstand zum Ende größer als `FollowTailThreshold` (32 px) ist. Bei kurzen Verläufen erscheint also gar kein Button.
  - `ChatView` merkt sich mit `_followTail`, ob die Liste noch am Ende klebt. `ScrollToEnd()` scrollt nur noch dann nach, wenn das Flag gesetzt ist – vorher riss jede eintreffende Antwort den Nutzer aus dem Lesen älterer Nachrichten heraus. Das war die eigentliche Voraussetzung dafür, dass ein „nach unten“-Button überhaupt Sinn ergibt.
  - Scrollen an den Anfang setzt `_followTail = false`; ein Klick auf „nach unten“ setzt es wieder auf `true`.
  - Tooltips laufen über `{loc:Localize Chat.Scroll.Top}` / `.Bottom` und wechseln damit live die Sprache – kein VM-Property nötig, weil die Buttons reine Darstellungslogik im Code-Behind sind.
- **Gotchas:**
  - `Click`-Handler im Code-Behind brauchen `Avalonia.Interactivity.RoutedEventArgs` – `Avalonia.Controls` allein reicht nicht (`CS0246`).
  - `ScrollChangedEventArgs` feuert auch, wenn nur das `Viewport` wächst (Fenster vergrößern); die Berechnung ist deshalb rein distanzbasiert und nicht an `e.ExtentDelta` gebunden.
  - `MaterialIcons.ChevronUp`/`ChevronDown` lösen sich beim **XAML-Compile** auf – fehlt ein Icon-Name, schlägt der Build fehl statt zur Laufzeit zu rendern.

### [2026-11-08] Model-Metadata – Kontextfenster und Referenzpreise aus models.dev

**Status:** ✅ (Build grün, 576 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/Core/Models/ModelMetadata.cs` (neu), `src/Core/Interfaces/IModelMetadataSource.cs` (neu), `src/Core/Services/ModelsDevCatalogService.cs` (neu), `src/Core/Models/ModelCatalogEntry.cs`, `src/Core/Models/ModelCapabilities.cs`, `src/Core/Services/ModelCatalogService.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/ViewModels/ChatModelOption.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/App/Views/SettingsView.axaml`, `src/Core/Localization/Lang/de.json` + `en.json`, `tests/.../ModelCatalogServiceTests.cs`, `tests/.../ModelsDevCatalogServiceTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (576/576) · `tools/Test-Localization.ps1` ✅ (281 referenzierte Keys, 2 Kataloge)
- **Entscheidungen:**
  - Fähigkeiten werden **nicht mehr aus dem Modellnamen geraten**. `ModelCapabilities.Infer` ist gelöscht: eine Quelle (Provider-Antwort oder Snapshot) muss es melden, sonst bleibt der Eintrag `Unknown`. Das verhindert Icons für Fähigkeiten, die ein Modell gar nicht hat.
  - Der Snapshot liegt als `models-dev.json` neben der Settings-Datei (`AppSettingsPaths.ResolveDataDirectory`) und wird höchstens einmal pro Tag neu geladen; ein Fehlschlag lässt die alte Kopie stehen, damit die App offline vollständig funktioniert. `RefreshAsync` meldet nur, ob *irgendein* Snapshot nutzbar ist.
  - Reihenfolge der Wahrheit: was der Provider selbst meldet gewinnt, Lücken füllt der Snapshot, Rest bleibt unbekannt. `ModelMetadata.Merge` vereinigt Fähigkeiten und nimmt die größeren Limits, damit ein Modell, das mehrere Provider führen, einmal beschrieben wird.
  - `Find` läuft dreistufig: exakter Schlüssel, letztes Pfadsegment (lokale Server melden `llama-3.2-3b-instruct`, der Snapshot führt `meta-llama/llama-3.2-3b-instruct`), dann eine Token-Suche, bei der alle Suchtokens im Kandidaten vorkommen müssen und der kürzeste Treffer gewinnt.
  - Preise werden als **Referenz** pro 1 Mio. Tokens angezeigt (`FormatPrice`), nicht als Abrechnung – die tatsächliche Abrechnung eines Requests bleibt MP.10.
- **Gotchas:**
  - `FormatCount` rundet auf zwei Nachkommastellen unter 10 und eine ab 10: `8192` wird `"8.19K"`, `131072` wird `"131.1K"`. Wer hier feste Werte testet, muss diese Regel kennen.
  - `ModelPricing` speichert Beträge **pro Token**; die Anzeige multipliziert mit 1 000 000 und formatiert `"0.00"` ab 1, sonst `"0.####"`.
  - Der Snapshot darf die Modellliste **nie** kaputt machen: fehlt er oder ist die Datei defekt, liefert `Parse` eine leere Map und `Enrich` gibt die Provider-Liste unverändert zurück.
  - `ModelsDevCatalogService.Parse` akzeptiert zwei Formen (`{provider:{models:{…}}}` und flach) – tests decken beide ab, ein dritter Umbau der API darf nicht stillschweigend leer zurückgeben.

### [2026-11-08] 8.5 – Autostart mit minimiertem Start

**Status:** ✅ (Build grün, 564 Tests grün, beide Startpfade manuell geprüft)

- **Dateien:** `src/Core/Settings/AppSettings.cs` (`StartWithWindows`, `StartMinimized`), `src/Core/Interfaces/IAutostartService.cs` (neu), `src/Core/Services/NullAutostartService.cs` (neu), `src/Core/Services/AutostartCommand.cs` (neu), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/Services/WindowsAutostartService.cs` (neu), `src/App/App.axaml.cs`, `src/App/ViewModels/SettingsViewModel.cs`, `src/App/Views/SettingsView.axaml`, `src/Core/Localization/Lang/de.json` + `en.json`, `tests/AvaloniaAgentWorkspace.Tests/AutostartCommandTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (564/564) · manuell: `dotnet run --project src/App -- --minimized` läuft ohne Hauptfenster (`MainWindowTitle` leer, Prozess antwortet), Start ohne Argument zeigt das Fenster wieder.
- **Entscheidungen:**
  - Registrierung im **Benutzer-Zweig** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (Wertname `AvaloniaAgentWorkspace`): kein Admin-Recht, kein Installer, wirkt auch für portable Builds.
  - Der minimierte Start hängt **nicht** an der Sichtbarkeit des Fensters, sondern an der Zuweisung von `desktop.MainWindow`: Avalonia zeigt beim Start genau das Fenster, das dort steht. Bleibt die Eigenschaft leer, existiert nur das Tray-Icon; `ShowMainWindow` setzt sie beim ersten Aufruf nach (`desktop.MainWindow ??= _mainWindow`).
  - Die Kommandozeilen-Logik (`AutostartCommand`) liegt UI- und Registry-frei im Core, damit sie plattformunabhängig testbar ist; nur `WindowsAutostartService` spricht mit der Registry.
  - Selbstheilung: weicht der gespeicherte Schalter vom Registry-Eintrag ab (z. B. von einem Fremdtool entfernt), wird der Eintrag beim Aufbau der Einstellungsseite neu gesetzt – die Datei bleibt die Wahrheit.
  - `StartMinimized` ist standardmäßig `true`; auf Plattformen ohne Autostart meldet `NullAutostartService.IsSupported = false` und die Sektion wird ausgeblendet statt wirkungslos angeboten.
- **Gotchas:**
  - `Microsoft.Win32.Registry` ist auf `net10.0` verfügbar, aber Windows-only → jeder Zugriff braucht einen `OperatingSystem.IsWindows()`-Guard (`CA1416`), sonst bricht der Build.
  - `Environment.ProcessPath` zeigt unter Velopack in den versionierten Payload-Ordner. Der Pfad bleibt über Updates stabil genug, weil Velopack den `current`-Ordner weiterreicht; ein verschobener Build macht den Eintrag ungültig und wird durch die Selbstheilung beim nächsten Start der Einstellungsseite korrigiert.
  - Die Checkbox-Handler (`OnStartWithWindowsChanged`/`OnStartMinimizedChanged`) dürfen im Konstruktor **nicht** über die Properties ausgelöst werden: erst `_isApplyingAutostart` setzen, dann die generierten Properties zuweisen – sonst schreibt der Aufbau der Seite in die Registry und in die Settings-Datei.
  - Direkte Backing-Field-Zugriffe auf `[ObservableProperty]`-Felder erzeugen `MVVMTK0034`; der Guard-Flag-Ansatz über die generierten Properties vermeidet die Warnung.

### [2026-11-08] 2.7 – MCP-Server-Seite mit automatischer Werkzeug-Erkennung

**Status:** ✅ (Build grün, 554 Tests grün)

- **Dateien:** `src/Core/Interfaces/IMCPServerAdapter.cs` (`CreateKernelPlugin(string? pluginName)`), `src/Core/Services/LocalMcpAdapter.cs`, `src/Core/Interfaces/ISemanticKernelService.cs` (`RegisterKernelPlugin`), `src/Core/Services/SemanticKernelService.cs`, `src/Core/Settings/AppSettings.cs` (`McpServers`), `src/Core/Models/McpServerSnapshot.cs` (neu), `src/Core/Interfaces/IMcpServerService.cs` (neu), `src/Core/Services/McpServerService.cs` (neu), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/Localization/Lang/de.json` + `en.json`, `src/App/ViewModels/McpServerItemViewModel.cs` (neu), `src/App/ViewModels/McpServersViewModel.cs` (neu), `src/App/Views/McpServersView.axaml` + `.axaml.cs` (neu), `src/App/ViewModels/MainViewModel.cs`, `src/App/Views/MainWindow.axaml`, `src/App/App.axaml.cs`, `tests/AvaloniaAgentWorkspace.Tests/McpServerServiceTests.cs` (neu), `McpAdapterTests.cs`, `PromptVariableResolverTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (554/554) · `tools/Test-Localization.ps1` ✅
- **Entscheidungen:**
  - Nur die **Verbindungsdaten** werden persistiert (`AppSettings.McpServers`), nie die erkannten Werkzeuge: die sind Server-Wahrheit und werden bei jedem Start neu gelesen.
  - `McpServerService` hält pro Server genau einen **single-use** Adapter (`Func<IMCPServerAdapter>`-Factory). Jeder Verbindungsversuch baut einen frischen, weil der MCP-Client nach einem fehlgeschlagenen Handshake nicht wiederverwendbar ist.
  - Alle Zustandsänderungen laufen hinter einem `SemaphoreSlim`; `Servers` liefert Snapshots unter einem eigenen kurzen Lock, damit die UI nicht auf einen laufenden Handshake wartet.
  - Ein fehlgeschlagener Verbindungsaufbau wirft **nicht**, sondern landet als `McpConnectionState.Failed` + `Error` im Snapshot – die Karte zeigt den Fehler, die Seite bleibt bedienbar.
  - `ISemanticKernelService` intern auf `List<KernelPlugin>` umgestellt: Objekt-Plugins werden über `KernelPluginFactory.CreateFromObject` gewrappt, fertige Plugins (MCP) kommen über `RegisterKernelPlugin` direkt hinein. Gleichnamige Plugins werden vorher entfernt → ein Reconnect ersetzt das alte Werkzeug-Set.
  - Die Seite verbindet gespeicherte Server beim Aufbau selbst (`ConnectEnabledAsync`, fire-and-forget); ungültige Konfigurationen werden übersprungen und geloggt, statt den Start zu verhindern.
  - Argumentzeile wird mit einem kleinen Quote-bewussten Splitter zerlegt (Leerzeichen trennen, `'`/`"` gruppieren) statt einer Shell zu vertrauen.
- **Gotchas:**
  - `McpServerService` **seedet** beim Konstruktor alle gespeicherten Server als `Disconnected` – Tests dürfen deshalb nicht `Assert.Single(service.Servers)` nach einem Verbindungsaufbau erwarten, wenn die Settings mehrere Einträge enthalten (deaktivierte Server sind auch sichtbar).
  - `ArgumentException.ThrowIfNullOrWhiteSpace(null)` wirft `ArgumentNullException`; `Assert.ThrowsAsync<ArgumentException>` schlägt dort fehl, `Assert.ThrowsAnyAsync<ArgumentException>` ist richtig.
  - `Classes.error="{Binding ...}"` bindet nur ein Style-Class-Flag; die Farbe muss ein Selektor (`Button.error`) setzen, sonst bleibt die Meldung neutral – bewusst so gelassen, um kein Theme zu duplizieren.

### [2026-11-07] 5.11-Modellfähigkeiten – Capability-Icons in der Modellauswahl, Reasoning nur wo möglich

**Status:** ✅ (Build grün ohne neue Warnungen, 543 Tests grün, Lokalisierungs-Check grün)

- **Dateien:** `src/Core/Models/ModelCapabilities.cs` (neu), `src/Core/Models/ModelCatalogEntry.cs`, `src/Core/Services/ModelCatalogService.cs`, `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json`, `src/App/ViewModels/ChatModelOption.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/App/Views/SettingsView.axaml`, `tests/AvaloniaAgentWorkspace.Tests/ModelCatalogServiceTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler, 40 Warnungen – ausschließlich vorbestehende NU1902/NU1903 sowie PUILOC002/PUILOC102, die **jeden** `{loc:Localize}`-Key betreffen) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (543/543) · `tools/Test-Localization.ps1` ✅ (de/en je 322 Keys)
- **Entscheidungen:**
  - **Es gibt kein universelles Capability-Feld.** Ein OpenAI-kompatibles `GET /models` liefert nur `id`/`object`/`created`/`owned_by`. Deshalb ein toleranter, geschichteter Parser: OpenRouter (`architecture.input_modalities`, `supported_parameters`), LM Studio native (`type: "vlm"`), Ollama (`capabilities`), zuletzt Namens-Heuristik (`ModelCapabilities.Infer`).
  - `ModelCapabilities.IsReported` trennt „Provider sagt: keine Fähigkeit“ von „nichts geraten“ – ein gemeldetes leeres Set wird **nicht** durch die Heuristik überstimmt.
  - `ModelCapability` ist ein `[Flags]`-Enum (`Vision`, `Reasoning`, `ToolCalling`), damit sich Sets billig kombinieren und `Has(...)` prüfen lässt.
  - Bewusst **kein** Fan-out auf Ollamas `/api/show` (ein Request pro Modell): langsam, im Test nicht sinnvoll abbildbar, und die Heuristik deckt den Rest ab.
  - Das Reasoning-Gate sitzt im `ChatViewModel` beim **Anhängen** der Fragmente (`AcceptsReasoningOutput()`), nicht im Konstruktor von `ChatMessageItemViewModel` – so bleibt der Session-Restore-Pfad unberührt.
  - Icons: `ImageOutline` (Vision), `Brain` (Reasoning), `Wrench` (Tools) aus `PleasantUI.MaterialIcons`, 14 × 14, mit lokalisiertem `ToolTip.Tip`.
- **Gotchas:**
  - Die drei Capability-Icons hängen in `SettingsView` **einzeln** an `IsVisible`, im Chat zusätzlich hinter einem `HasCapabilities`-Sammelpanel – sonst bliebe pro Eintrag ein leerer 4-px-Abstand stehen.
  - `ModelCapabilities.Unknown` ist ein `static`-Property auf einem `record` → Gleichheit funktioniert, weil Records Wertgleichheit über die Parameter implementieren; im Test wird genau darauf geprüft.
  - Unbekannte Fähigkeiten zeigen Reasoning **immer** an (`?? true`) – ein stillschweigend versteckter Denk-Block wäre der schlechtere Fehler.
  - Die Namens-Heuristik läuft auf dem kleingeschriebenen Modell-String mit `StringComparison.Ordinal`; Marker wie `r1-`/`-r1` decken `deepseek-r1:7b` **und** `deepseek-r1-distill-qwen` ab.

### [2026-11-07] 5.7-Hotkey – Globaler Hotkey Alt+Space für das Chat-Overlay

**Status:** ✅ (Build grün ohne neue Warnungen, 538 Tests grün; Tastenkürzel nur manuell prüfbar)

- **Dateien:** `src/App/Services/GlobalHotkey.cs` (neu), `src/App/App.axaml.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler, 34 Warnungen – ausschließlich vorbestehende NU1902/NU1903) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (538/538)
- **Entscheidungen:**
  - `RegisterHotKey(IntPtr.Zero, …)` auf einem **eigenen Hintergrund-Thread** statt auf dem Hauptfenster: ein Hotkey gehört dem Thread, der ihn registriert, also müssen Registrierung und `GetMessage`-Schleife dort zusammen laufen. Mit `IntPtr.Zero` kommt `WM_HOTKEY` als **Thread-Nachricht** an – kein `HwndSource`, kein Subclassing, keine Abhängigkeit von Avalonia-Win32-Interna.
  - `MOD_NOREPEAT` (`0x4000`) unterdrückt die Wiederholungsflut, solange die Tastenkombination gehalten wird.
  - Der Rückruf wird über `Dispatcher.UIThread.Post` auf den UI-Thread marschiert; die Fensterlogik (`ToggleOverlay`) bleibt unverändert und thread-frei.
  - Fehlschlag ist **kein** Fehlerfall: schlägt `RegisterHotKey` fehl (z. B. weil eine andere Anwendung Alt+Space belegt), wird der Win32-Fehlercode geloggt, der Thread aufgeräumt und die App läuft ohne Hotkey weiter.
  - Kein Unit-Test: das Testprojekt referenziert nur `Core`, der Code ist App-lokal und plattformgebunden.
- **Gotchas:**
  - **`CS0542`:** die `MSG`-Struktur darf nicht `Message` heißen und gleichzeitig ein Feld `Message` haben – hier heißt sie `NativeMessage` mit Feld `Kind`.
  - `[SupportedOSPlatform("windows")]` an der Klasse löst **CA1416** an den Aufrufstellen in `App.axaml.cs` aus, weil das Feld `_globalHotkey` plattformneutral typisiert ist. Die Plattformprüfung (`OperatingSystem.IsWindows()`) steht deshalb an der Aufrufstelle, die Klasse selbst trägt nur einen `<remarks>`-Hinweis.
  - Das Unregister läuft am Ende **desselben** Threads in der Schleife (`GetMessage` endet durch `PostThreadMessage(WM_QUIT)`); aus einem anderen Thread wäre es wirkungslos.
  - `Alt+Space` ist unter Windows zusätzlich das Fenstermenü-Kürzel – eine globale Registrierung nimmt es allen anderen Anwendungen weg. Das ist bewusst so gewählt (Task-Vorgabe), aber bei Beschwerden der erste Verdächtige.

### [2026-11-07] 5.9-fix – Denk-Block faltet früh zu, Tipp-Animation in der Bubble

**Status:** ✅ (Build grün ohne neue Warnungen, 538 Tests grün)

- **Dateien:** `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (538/538)
- **Entscheidungen:**
  - Die Denk-Dauer wird nicht mehr erst im `finally` gestoppt, sondern beim **ersten** Nicht-Reasoning-Fragment: `reasoningStopwatch.Stop()` + `CompleteReasoning(...)`. Damit klappt der Block exakt dann zu, wenn die Antwort beginnt, und die Überschrift zeigt sofort die endgültige Dauer.
  - Das `finally` faltet nur noch nach, wenn **kein** Antworttext kam (`!answer.IsReasoningComplete`) – deckt Abbruch oder reine Denk-Antwort ab.
  - Neues `ChatMessageItemViewModel.IsStreaming` steuert die drei Punkte; gesetzt vor dem Streamen, im `finally` zurückgesetzt. Wiederhergestellte Nachrichten aus dem Store sind nie „streaming“.
  - Die Punkte wandern in das Antwort-Bubble-Template (`IsVisible="{Binding IsStreaming}"`), die frühere Variante unter der Liste (`IsVisible="{Binding IsBusy}"`) entfällt.
  - Reasoning-Text liegt in einem `ScrollViewer` mit `MaxHeight="180"` und deaktiviertem horizontalem Scrollen, damit lange Denk-Texte die Bubble nicht sprengen.
- **Gotchas:**
  - `IsBusy` bleibt global für die Command-Sperre zuständig – für die Anzeige pro Nachricht ist es unbrauchbar, weil es nicht sagt, *welche* Bubble gerade streamt.
  - `CompleteReasoning` muss idempotent bleiben: es wird jetzt aus zwei Pfaden (Fragment + `finally`) erreicht, der Guard `IsReasoningComplete` verhindert doppeltes Setzen der Dauer.

### [2026-11-07] Tray-Autonomie – Overlay lebt unabhängig vom Hauptfenster

**Status:** ✅ (Build grün ohne neue Warnungen, 538 Tests grün)

- **Dateien:** `src/App/App.axaml.cs`, `plan.md` (Task 5.7 auf den Hotkey reduziert)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (538/538)
- **Entscheidungen:**
  - `desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown` → der Prozess endet nur noch über Tray → „Beenden“ oder einen System-Shutdown, nicht mehr, wenn das letzte Fenster geschlossen wird.
  - `MainWindow.Closing` wird abgefangen und in „verstecken“ umgedeutet (`e.Cancel = true` + `Hide()`), solange kein echter Beenden-Wunsch vorliegt. Ein zerstörtes Avalonia-Fenster lässt sich nicht wieder anzeigen; nur so bleibt „Hauptfenster anzeigen“ aus dem Tray dauerhaft funktionsfähig.
  - Neues Feld `_isExiting` als Unterscheidung zwischen Nutzer-Schließen und echtem Beenden; gesetzt in `OnShutdownRequested`, das weiterhin `OnShutdown()` (Tray-Icon und Container freigeben) aufruft.
- **Gotchas:**
  - `ShutdownMode` gehört zu `Avalonia.Controls` – kein zusätzliches `using` nötig, da `App.axaml.cs` den Namespace bereits importiert.
  - Das Chat-Overlay bleibt bewusst auf derselben `ChatViewModel`-Instanz (ein gemeinsames Gespräch) – „unabhängig“ betrifft hier ausschließlich die Fenster-/Prozess-Lebensdauer, nicht den Chat-Zustand.

### [2026-11-07] 4.6 – Prompt-Optimierer als eingebaute Agent-Vorlage

**Status:** ✅ (Build grün, 538 Tests grün, Localization-Gate grün; Antwortqualität nur manuell prüfbar)

**Dateien:**
- `src/Core/Agents/BuiltInAgentCatalog.cs` – `PromptOptimizerId = "prompt-optimizer"` + vierter Eintrag in `All`
- `src/Core/Localization/Lang/de.json`, `en.json` – `AgentEditor.PromptOptimizerName|Description|Prompt`
- `tests/…/BuiltInAgentCatalogTests.cs` – neuer Id, Temperatur-Vergleich, `[InlineData]` für `Find`, und ein neuer Test, der **alle** Katalogschlüssel in **beiden** Katalogen prüft

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Fehler, 34 Warnungen (unverändert)
- `dotnet test AvaloniaAgentWorkspace.slnx` → 538/538 grün (vorher 535)
- `tools/Test-Localization.ps1` → „Localization check passed“, 319 Keys je Katalog

**Entscheidungen:**
- **Eingebaute Vorlage statt eigenem Fenster:** Der Katalog ist die einzige Quelle für Agent-Vorlagen („ein neuer Agent = ein Eintrag plus drei Schlüssel“). Der Editor zeigt den Optimierer damit automatisch unter **Vorlagen**, `Find("prompt-optimizer")` liefert ihn für spätere Aufrufer. Ein eigenes Optimierer-Fenster hätte eine zweite Prompt-Ausführung neben dem Chat gebraucht – dieselbe Fähigkeit doppelt, ohne Gewinn.
- **`Temperature` 0.3 – der niedrigste Wert im Katalog:** Umschreiben ist eine Analyse-Aufgabe; Kreativität äußert sich hier als erfundene Anforderung. Die übrigen Vorlagen liegen bei 0.5 bzw. 0.7.
- **Vier feste Antwortabschnitte im Prompt:** *Optimierter Prompt* (Codeblock, kopierfertig), *Änderungen*, *Annahmen*, *Wirkung*. Damit ist die Ausgabe maschinell weiterverwertbar und der Nutzer sieht, was ergänzt wurde, statt es zu erraten.
- **Leitplanken ausformuliert statt angedeutet:** nicht erfinden (Fakten, Quellen, API-Namen, Zahlen), Sprache und Ziel behalten, bei gutem Prompt fast nichts ändern, Überarbeitung verweigern, wenn der Prompt Sicherheitsregeln aushebeln oder außerhalb der Rolle steuern soll, und nichts ausführen. Das ist der eigentliche Inhalt des Tasks – der Prompt **ist** das Feature.
- **Rückfragen statt Raten:** fehlt Rolle, Zielgruppe, Format oder eine Randbedingung, stellt der Agent zuerst höchstens drei Fragen. Das ist die Grenze zwischen „verbessern“ und „umdichten“.

**Gotchas:**
- **Katalogschlüssel sind reine Strings:** weder Compiler noch Localization-Gate prüfen, ob `AgentEditor.SampleName` & Co. wirklich existieren (das Gate meldet sie im Gegenteil als „nie referenziert“). Der neue Test `All_LocalizationKeysResolveInEveryCatalog` schließt diese Lücke für alle Vorlagen.
- **`BuiltInAgentOption` liest die Texte erst beim Anlegen:** ein Tippfehler im Schlüssel zeigt sich daher nicht im Editor, sondern als fallback-Text im angelegten Agent – deshalb der Test auf beiden Katalogen.

### [2026-11-07] 5.9 – Reasoning-/Thinking-Anzeige live und ausklappbar

**Status:** ✅ (Build grün, 535 Tests grün, Localization-Gate grün; manueller Test mit einem Thinking-Modell offen)

**Dateien:**
- `src/Core/Services/ReasoningSinkScope.cs` – `AsyncLocal`-Senke, die den aktuellen Mitschnitt pro Stream trägt
- `src/Core/Services/ReasoningCapturingStream.cs` – lesender Durchreicher, der die SSE-Zeilen mitschneidet
- `src/Core/Services/ReasoningCaptureHandler.cs` – `DelegatingHandler`, der den Antwort-Body umwickelt
- `src/Core/Services/SemanticKernelService.cs` – `StreamAsync` als Channel (Erzeuger/Verbraucher), Handler im `HttpClient`
- `src/Core/Interfaces/ISemanticKernelService.cs` – neuer Rückgabetyp `IAsyncEnumerable<ChatStreamFragment>`
- `src/Core/Models/ChatMessageModel.cs` – neues Feld `Reasoning`
- `src/App/ViewModels/ChatMessageItemViewModel.cs` – Reasoning- und Streaming-Zustand, Dauer, Toggle
- `src/App/ViewModels/ChatViewModel.cs` – Fragment-Schleife, Dauer-Messung, Session-Wiederherstellung
- `src/App/Views/ChatView.axaml` – Denk-Block über der Antwort
- `src/Core/Localization/Lang/de.json`, `en.json` – `Chat.ReasoningInProgress|Finished|FinishedUnknown`
- `tests/…/ReasoningCapturingStreamTests.cs`, `tests/…/ChatMessageModelReasoningTests.cs` – neu; `PromptVariableResolverTests.cs` – Fake angepasst

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Fehler, 34 Warnungen (nur vorbestehende NU1902/NU1903 + PUILOC)
- `dotnet test AvaloniaAgentWorkspace.slnx` → 535/535 grün (vorher 521)
- `tools/Test-Localization.ps1` → „Localization check passed“, 316 Keys je Katalog

**Entscheidungen:**
- **Mitschnitt am HTTP-Body statt über Semantic Kernel:** Der OpenAI-Connector von SK 1.82 gibt Reasoning nicht weiter. Nachgeprüft: in `Microsoft.SemanticKernel.Connectors.OpenAI.dll` kommen `reasoning_content`, `ReasoningContent` und `StreamingReasoningContent` **je 0-mal** vor (nur `ReasoningEffort`/`Reasoning` als Optionen); die Abstractions-DLL *definiert* `StreamingReasoningContent`, der Connector erzeugt es aber nie. Ein Live-Aufruf gegen LM Studio zeigt dagegen 30 `reasoning_content`-Deltas bei 1 `content`-Delta. Also wird der SSE-Strom mitgeschnitten, den der Connector ohnehin liest.
- **`AsyncLocal`-Senke statt Dienst-Feld:** Zwei Streams können gleichzeitig laufen (Chat und Plugin-Test). Ein Feld auf dem Dienst würde die Denk-Fragmente des einen in die Blase des anderen schreiben; `ReasoningSinkScope.Current` fließt dagegen in den Erzeuger-Task und ist ohne aktive Senke schlicht `null` (kein Reasoning, kein Absturz).
- **Channel als Naht zwischen Erzeuger und Verbraucher:** `GetStreamingChatMessageContentsAsync` läuft in einem eigenen Task, der die Abstractions-Senke *vor* dem ersten `await` setzt; der Verbraucher liest nur noch. So bleiben Text- und Denk-Fragmente in Ankunftsreihenfolge, ohne dass beide Seiten voneinander wissen.
- **Text-Reihenfolge gewinnt:** `ChatStreamFragment` trägt entweder Antworttext oder Reasoning – nie beides. `ChatViewModel` hängt Denk-Fragmente an den Denk-Puffer, alles andere an den Text.
- **Dauer misst „Denken bis Antwort“:** gestoppt wird beim ersten Text-Fragment, nicht beim Stream-Ende – sonst zählt die Generierung der Antwort mit. Ohne Messung (z. B. aus einer alten Session) greift `Chat.ReasoningFinishedUnknown`.
- **Markdown höchstens 10×/s neu rendern:** `AppendContent` setzt `Content` bei jedem Fragment, `MarkdownContent` aber nur alle 100 ms und am Ende über `CommitStreamingContent()`. Das behebt den Nebenbefund (unsichtbarer wachsender Text), ohne für jedes Token Markdig laufen zu lassen.
- **Reasoning bleibt aus allen Ausgaben heraus:** `PlainText`, `CopyableMarkdown` und die Kopier-Befehle lesen ausschließlich `Content`; `Reasoning` wird separat persistiert (`WhenWritingNull` lässt es bei Modellen ohne Reasoning ganz weg).

**Gotchas:**
- **`Content-Length` beim Umwickeln weglassen:** Der neue `StreamContent` kopiert die Kopfzeilen des Originals, muss aber `Content-Length` überspringen – sonst kündigt der Client eine Länge an, die zum umwickelten Strom nicht mehr passt.
- **`ReadAsync(byte[],…)` nicht überschreiben:** die Basisklasse leitet auf die `Memory<byte>`-Überladung weiter; ein eigenes Override würde jede Zeile doppelt scannen und Reasoning doppelt emittieren.
- **Zeilen über 8 KiB werden verworfen, nicht halb geparst:** eine abgeschnittene Zeile würde nur als kaputtes JSON enden; `_lineOverflow` sorgt dafür, dass sie komplett übersprungen wird.
- **Eine werfende Senke darf den Stream nicht abbrechen:** `Emit` fängt jede Ausnahme – ein UI-Fehler darf die Antwort nie beenden.
- **Neue Tests brauchen `role` als Zahl:** `ChatSessionSerializer.Options` hat keinen `JsonStringEnumConverter`; `"role": "Assistant"` scheitert beim Deserialisieren, `"role": 2` funktioniert.

### [2026-11-07] Tray-Agenten-2 – Tray-Agent startet neue Session, Session-Liste eingeklappt

**Status:** ✅ (Build grün, 521 Tests grün; manueller Klick-Test offen)

**Dateien:**
- `src/App/ViewModels/ChatViewModel.cs` – neues `StartSessionForAgent(string?)`, `_isSessionListVisible` startet mit `false`
- `src/App/App.axaml.cs` – `OpenChatForAgent()` ruft `StartSessionForAgent()` statt `TrySelectAgent()`

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Fehler (nur vorbestehende NU1902/NU1903 + PUILOC-Warnungen)
- `dotnet test AvaloniaAgentWorkspace.slnx` → 521/521 grün

**Entscheidungen:**
- **Neue Session statt Wiederverwendung:** ein Klick im Tray-Menü bedeutet „frisch mit diesem Agent anfangen“, nicht „letzte Unterhaltung weiterführen“. `OpenChatForAgent()` nutzt dafür den neuen Pfad; `TrySelectAgent()` bleibt unverändert für Aufrufer, die nur den Agenten wechseln wollen.
- **Leere Session wird wiederverwendet:** hat die aktive Session noch keine Nachricht, wird sie übernommen statt eine zweite leere anzulegen – sonst füllt jeder Tray-Klick die Liste mit leeren Einträgen.
- **Liste startet eingeklappt, nicht nur beim Tray-Öffnen:** der Toggle-Button (`ToggleSessionListCommand`) bleibt der einzige Weg, sie zu öffnen; der Zustand wird bewusst nicht persistiert, damit die App immer kompakt startet.
- **Kein Eingriff in `ShowOverlay()`:** der reine Tray-Klick (ohne Agent) lässt die Liste, wie der Nutzer sie zuletzt gestellt hat.

**Gotchas:**
- **Agentwechsel mutiert die aktive Session:** `OnSelectedAgentChanged` schreibt `ActiveSession.AgentId` sofort und persistiert. Deshalb darf die Bedingung für „leer“ nur `Messages.Count` prüfen, nicht die Agent-ID – die ist nach dem Wechsel immer schon gleich.
- **`IsSessionListVisible` hat keinen Setter-Test:** es existieren keine `ChatViewModel`-Tests; die Änderung ist nur über Build + manuellen Test abgesichert.

### [2026-11-07] Tray-Agenten – Untermenü „Agenten“ im Tray-Menü

**Status:** ✅ (Build + 521 Tests grün; manueller Klick-Test offen)

**Dateien:**
- `src/App/App.axaml.cs` – `NativeMenuItem` mit eigenem `NativeMenu`, Aufbau aus `IAgentConfigStore`, `ShowOverlay()`, `OpenChatForAgent()`
- `src/App/ViewModels/ChatViewModel.cs` – `TrySelectAgent(string?)`
- `src/Core/Localization/Lang/de.json`, `en.json` – `Tray.Agents`, `Tray.Agents.Empty`

**Verifikation:** `dotnet build` ✅ · `dotnet test` 521/521 ✅ · Localization-Gate ✅ (313 Keys je Katalog, 232 referenzierte Keys)

**Entscheidungen:**
- Das Untermenü wird **nicht** einmalig aufgebaut, sondern bei jedem `AgentsChanged` neu erzeugt (auf dem UI-Thread via `Dispatcher.UIThread.Post`), damit Änderungen im Agent-Editor sofort sichtbar sind.
- Die Menütexte werden zusätzlich in `ApplyTrayTexts()` gesetzt, weil ein Sprachwechsel das Menü sonst in der alten Sprache stehen ließe.
- Ohne Agents erscheint ein einzelner deaktivierter Eintrag (`Tray.Agents.Empty`) statt eines leeren Menüs – ein leeres `NativeMenu` ist unter Windows nicht als solches erkennbar.
- Die Agent-Auswahl läuft über `ChatViewModel.TrySelectAgent`, das die **bestehende** `Agents`-Collection weiterverwendet (sonst bricht die ComboBox-Bindung) und bei unbekannter Id genau einmal `ReloadAgents()` nachschiebt.

**Gotchas:**
- `IAgentConfigStore.Load()` liest die Datei bei jedem Aufruf neu – deshalb keinen Cache im Tray halten, sondern im `AgentsChanged`-Handler neu laden.
- `_agentStore` muss in `OnShutdown()` abgemeldet werden, sonst hält das Event den Store am Leben.
- Der Nullable-Compiler verlangt `?.` auf `_agentsMenuItem`, weil das Feld erst in `CreateTrayIcon` gesetzt wird.

---

### [2026-11-07] PC.5–PC.7 – Session-Sidebar, Modellauswahl als Session-Override, Tests

**Status:** ✅ (manuelle Verifikation dokumentiert, siehe unten)

**Dateien:**
- `src/App/ViewModels/ChatViewModel.cs` – `SessionItems`, `ModelOptions`, `CanChangeModel`, `ModelPlaceholder`, `RebuildModelOptions()`, `ResolveRequestAgent()`
- `src/App/ViewModels/ChatModelOption.cs` – Eintrag der Modell-Combobox
- `src/App/ViewModels/ChatSessionItemViewModel.cs` – INPC-Hülle um `ChatSession` (Titel, Zeitpunkt, Umbenennen, Löschen)
- `src/App/Views/ChatView.axaml` – Sidebar (`PleasantBorder Width=240`), Header-Toggle, Modell-Combobox
- `src/Core/Localization/Lang/de.json`, `en.json` – 13 `Chat.Session.*`/`Chat.Model.*` Keys
- `tests/AvaloniaAgentWorkspace.Tests/ChatSessionStoreTests.cs` – 14 Fakten

**Verifikation:** `dotnet build` ✅ · `dotnet test` 521/521 ✅ · Localization-Gate ✅

**Entscheidungen:**
- Die Modellauswahl ist ein **Session-Override**: `OnSelectedModelOptionChanged` schreibt ausschließlich `session.ModelOverride`. `AgentConfig.Model` bleibt unangetastet; `ResolveRequestAgent()` kopiert die `AgentConfig` und setzt dort den Override ein, damit der Kernel-Aufruf unverändert bleibt (die Modelle sind nicht klonbar).
- Ein nicht mehr verfügbares Modell bleibt als eigener, als „nicht verfügbar“ markierter Eintrag in der Liste – ein stilles Verschwinden würde einen gespeicherten Override unsichtbar machen.
- Der erste Eintrag der Combobox ist immer „Agent-Standard“ (`ModelId == null`) und setzt den Override auf `null` zurück.
- Sessions brauchen eine Wrapper-VM: `ChatSession` ist ein POCO ohne INPC, die Sidebar muss aber Umbenennen/Aktivierung sofort anzeigen.
- Session-Titel werden automatisch aus der ersten Benutzernachricht abgeleitet (60 Zeichen + `…`) und **nie** überschrieben, sobald `HasCustomTitle` gesetzt ist.

**Gotchas:**
- PleasantUI erzeugt seine Farben zur Laufzeit (`PleasantTheme.GetColorsDictionary`) – in `PleasantUI.dll` existieren nur vier `*Brush`-Literale. Blasen dürfen deshalb **nur** über `HorizontalAlignment` + `MaxWidth` unterschieden werden; `BorderBrush`/`CornerRadius`-Literale sind verboten. Selektoren müssen klassenbasiert sein, und nur `Layoutable`/`Visual`-Member setzen.
- `PleasantUI.MaterialIcons`-Statics sind `Geometry` (für `PathIcon`), keine Glyph-Strings; Namespace ist `xmlns:puiicons="using:PleasantUI"`. **`Add` existiert nicht** – für „neu“ wird `Plus` verwendet.
- Ein `Grid`/`StackPanel` in der Bubble darf nicht auf `BorderBrush` zugreifen – die Blase ist ein `pui:PleasantBorder`, dessen Template die Farben liefert.
- `ChatSessionStoreTests` braucht wie `AgentConfigStoreTests` ein eigenes privates `FakeSettingsService`, damit das Datenverzeichnis auf ein Temp-Verzeichnis zeigt.

---

### [2026-11-07] PC.1–PC.4 – Chat-Bubbles, Kopier-Aktionen, Session-Persistenz

**Status:** ✅ (Build + Tests grün)

**Dateien:**
- `src/Core/Models/ChatSession.cs`, `ChatSessionDocument.cs`
- `src/Core/Services/ChatSessionSerializer.cs`, `JsonChatSessionStore.cs`
- `src/Core/Interfaces/IChatSessionStore.cs`, `IClipboardWriter.cs`
- `src/Core/Services/NullClipboardWriter.cs`, `src/Core/Markdown/MarkdownPlainTextConverter.cs`
- `src/App/Services/AvaloniaClipboardWriter.cs`
- `src/App/ViewModels/ChatMessageItemViewModel.cs`, `ChatViewModel.cs`
- `src/App/Views/ChatView.axaml` – Bubble-Styles, Hover-Aktionen
- `src/App/App.axaml.cs` – Registrierung des Clipboard-Writers

**Verifikation:** `dotnet build` ✅ · `dotnet test` ✅ · Localization-Gate ✅

**Entscheidungen:**
- Bubbles bleiben in `ChatView.axaml` (keine eigene View); der Benutzer-Bubble sitzt rechts (`HorizontalAlignment=Right` über die Klasse `.user`), alles andere links.
- Zwei Kopier-Aktionen pro Blase, nur bei `:pointerover` sichtbar: **Nachrichtentext** (über `MarkdownPlainTextConverter`, ohne Markdown-Zeichen, ohne Karten-JSON, ohne Tool-Logs) und **Markdown** (roher Quelltext inkl. Code-Blöcken, ebenfalls ohne Karten-JSON).
- Sessions werden als `chat-sessions.json` im Datenverzeichnis abgelegt (analog `agents.json`), inklusive `Version`, `ActiveSessionId` und `Sessions`.
- Der Store schreibt nur, wenn sich der serialisierte Inhalt tatsächlich geändert hat (Vergleich gegen den zuletzt geschriebenen JSON-String) und schreibt über `.tmp` + `File.Move(overwrite: true)`.
- Defekte Dateien führen zu einer leeren Dokumentstruktur statt zu einem Absturz; `ChatSessionSerializer.Normalize` repariert `null`-Member und vergibt fehlende Ids neu.

**Gotchas:**
- **Avalonia 12 hat kein `IClipboard.SetTextAsync`.** Die Methode ist eine Extension in `Avalonia.Input.Platform.ClipboardExtensions` – ohne `using Avalonia.Input.Platform;` schlägt der Build mit `CS1061` fehl. `IClipboard` selbst bietet nur `ClearAsync`, `SetDataAsync`, `FlushAsync`, `TryGetDataAsync`, `TryGetInProcessDataAsync`; das alte `IDataObject` wurde durch `DataTransfer`/`DataTransferItem` ersetzt.
- Schreiben muss auf dem UI-Thread passieren – `AvaloniaClipboardWriter` holt die Zwischenablage deshalb über `IApplicationLifetime.MainWindow.Clipboard`.
- `ChatMessageModel` wird unverändert als Nachrichtenformat wiederverwendet, damit der Kernel-Aufruf nicht angefasst werden muss.
- `MarkdownPlainTextConverter` muss Karten-JSON herausschneiden, sonst landet das rohe Adaptive-Card-JSON in der Zwischenablage.

---

### [2026-11-07] MP.5 – Modell-Katalog des aktiven Providers

**Status:** ✅

**Dateien:**
- `src/Core/Models/ModelCatalogEntry.cs` (neu: `Id`, `DisplayName`, `OwnedBy`, `Pricing`, `ContextLength`, `Caption`, `HasKnownCost`)
- `src/Core/Models/ModelPricing.cs` (neu: `PromptPerToken`, `CompletionPerToken`, `RequestPerToken`, `IsKnown`, `EstimateCost`)
- `src/Core/Models/ModelCatalogResult.cs` (neu: `IsSuccess`, `Models`, `Failure`, `Detail`, `Endpoint`, `IsEmpty`, `Success`/`Failed`)
- `src/Core/Interfaces/IModelCatalogService.cs` (neu: `GetModelsAsync()` + Overload mit Profil als Default-Implementierung)
- `src/Core/Services/ModelCatalogService.cs` (neu: HTTP + toleranter Parser, eigener/fremder `HttpClient`, Linked-Timeout)
- `src/Core/Models/ModelProviderDescriptor.cs` (`ModelProviderDefaults.BuildModelsUri` – eine Stelle für die `/models`-Route)
- `src/Core/Services/LlmConnectionProbe.cs` (nutzt jetzt `BuildModelsUri`, privates `TryBuildProbeUri` entfallen)
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (`IModelCatalogService` als Singleton)
- `tests/AvaloniaAgentWorkspace.Tests/ModelCatalogServiceTests.cs` (neu: 38 Tests)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 468/468 grün
- `powershell -File tools/Test-Localization.ps1` → „Localization check passed“

**Entscheidungen:**
- **Tolerant statt strikt:** akzeptiert `data[]` (LM Studio, Ollama `/v1`, OpenRouter), `models[]` (Ollama nativ `/api/tags`) und eine nackte Root-Liste; Id aus `id` → `name` → `model`. Duplikate werden case-insensitiv zusammengefasst, Ergebnis ordinal sortiert.
- **Fehler werden zurückgegeben, nicht geworfen:** Timeout, nicht erreichbar, 401/403/404/5xx und kaputtes JSON enden alle in `ModelCatalogResult`. Eine leere oder unlesbare Antwort ist `IsSuccess` + leere Liste – die App blockiert nie.
- **Route nur an einer Stelle:** `ModelProviderDefaults.BuildModelsUri` baut `/models` und ist idempotent (ein bereits vorhandenes `/models` bleibt unverändert). Probe und Katalog adressieren damit garantiert dieselbe Ressource.
- **Token-Preise mitgelesen, aber nicht erzwungen:** OpenRouter liefert `pricing.prompt`/`completion`/`request` als Dezimal-Strings **pro Token** plus `context_length`; LM Studio und Ollama liefern keine Preise → `Pricing` bleibt `null`. `null` = unbekannt und ausdrücklich **nicht** 0 (kostenlos).
- **Getter statt Rechnung im UI:** `ModelPricing.EstimateCost(promptTokens, completionTokens)` liefert `null`, wenn für eine Seite mit >0 Tokens kein Preis bekannt ist – so entstehen keine Schein-Nullkosten.

**Gotchas:**
- `/models` ist bei allen drei Providern OpenAI-kompatibel, aber die **Id-Felder unterscheiden sich**: bei LM Studio/OpenRouter ist es `id`, bei Ollama nativ `name`. Immer über `ModelCatalogEntry.Id` gehen.
- OpenRouter sendet Preise als **String** (`"0.000003"`), deshalb `decimal.TryParse` mit `CultureInfo.InvariantCulture`; einige kompatible Server senden Zahlen – beides wird akzeptiert.
- Kein `InternalsVisibleTo` in Core: der Parser ist `private` und wird ausschließlich über HTTP-Stubs getestet.
- Der Katalog nutzt denselben Platzhalter-Key wie die Probe; ein fehlender echter Key äußert sich daher als `Unauthorized` (401) und nicht als Client-Fehler.

### [2026-11-07] 6.5 – Plugin-Einstellungen pro Paket

**Status:** ✅

**Dateien:**
- `src/Core/Interfaces/IPluginSettingsService.cs` (neu: `GetSettings`, `Set`, `Remove`, `SettingsChanged`)
- `src/Core/Services/PluginSettingsService.cs` (neu: kopierte, case-insensitive Sicht auf `AppSettings.PluginSettings`)
- `src/Core/Settings/AppSettings.cs` (`PluginSettings`: `Dictionary<string, Dictionary<string, string>>`)
- `src/Core/Interfaces/IPluginPermissionService.cs` + `src/Core/Services/PluginPermissionService.cs` (`SetGranted` ersetzt die Freigaben eines Pakets durch genau die übergebene Menge)
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (DI-Registrierung)
- `src/App/ViewModels/PluginSettingEntryViewModel.cs` (neu: eine Schlüssel/Wert-Zeile, schreibt beim Verlassen des Feldes durch)
- `src/App/ViewModels/InstalledPluginItemViewModel.cs` (Panel-Zustand, Freigabe-Checkboxen, Hinzufügen/Entfernen, Geheimnis-Prüfung)
- `src/App/ViewModels/PluginManagerViewModel.cs` (`IPluginSettingsService` durchgereicht)
- `src/App/Views/PluginManagerView.axaml` (Einstellungs-Panel, 7. Grid-Zeile)
- `src/Core/Localization/Lang/de.json`, `en.json` (12 neue Keys je Katalog)
- `tests/AvaloniaAgentWorkspace.Tests/PluginSettingsServiceTests.cs` (neu: 17 Tests)
- `.github/skills/avalonia-agent-workspace/SKILL.md` (Wissen ergänzt)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 507/507 grün
- `powershell -File tools/Test-Localization.ps1` → „Localization check passed“ (296 Keys je Katalog)

**Entscheidungen:**
- **Kein Settings-Schema in Plugins:** Pakete deklarieren keine Konfigurationsfelder, deshalb speichert der Host eine **opake** Schlüssel/Wert-Liste pro Paket-ID. Der Dienst interpretiert weder Schlüssel noch Wert und funktioniert damit auch für Plugins, die er nicht kennt.
- **Geheimnisse werden abgelehnt:** Da die Werte im Klartext in `appsettings.user.json` landen, blockiert die UI Schlüssel mit `apikey`/`password`/`secret`/`token`-Muster und verweist auf die verschlüsselte Profilverwaltung (Phase MP) statt still zu speichern.
- **Granulare Freigaben statt Grant/Revoke-Buttons:** `SetGranted` macht die drei Checkboxen (Dateisystem/Netzwerk/System) zur einzigen Bedienfläche; die alten Kurzbefehle bleiben nur sichtbar, solange das Panel geschlossen ist (`ShowGrantShortcut`/`ShowRevokeShortcut`).
- **Case-insensitive Schlüssel:** ein nur anders geschriebener Schlüssel aktualisiert den bestehenden Eintrag, statt einen zweiten anzulegen; die Paket-ID wird normalisiert (klein geschrieben).
- **Schreibzeitpunkt:** `PluginSettingEntryViewModel.Value` schreibt beim Fokusverlust (`UpdateSourceTrigger=LostFocus`), damit nicht jeder Tastendruck eine Datei-Speicherung auslöst.

**Gotchas:**
- `InstalledPluginItemViewModel`s Konstruktor hat `IPluginSettingsService` bekommen – **beide** Aufrufstellen mussten angepasst werden (`PluginManagerViewModel`); instanziiert wird der Typ sonst nirgends.
- `TextBox.Watermark` ist in Avalonia 12 obsolet (`AVLN5001`) → `PlaceholderText` verwenden.
- Ein leerer Eintrag wird beim Entfernen des letzten Werts komplett aus `PluginSettings` gelöscht, sonst entstehen leere Hüllen in der Einstellungsdatei.
- Der Localization-Check meldet `PluginManager.Settings.Open`/`.Close`/`.Remove` als „nie referenziert“ – ein False Positive des Literal-Scanners (bedingte Ausdrücke/ctor-Zuweisungen); nur `INFO`, kein Handlungsbedarf.

### [2026-11-07] 8.5c-fix – Unsichtbare Kartentexte

**Status:** ✅

**Dateien:**
- `src/App/Controls/AdaptiveCardView.cs` (`BuildTextBlock` setzt `Foreground` nur noch, wenn `MapTextColor` einen Brush liefert)
- `.github/skills/avalonia-agent-workspace/SKILL.md` (Gotcha dokumentiert)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 490/490 grün

**Ursache:**
- `Foreground = MapTextColor(textBlock.Color)` im Objekt-Initializer schreibt bei `AdaptiveTextColor.Default` (= Normalfall) einen **lokalen** Wert `null`. Ein lokaler `null`-Wert verhindert die Vererbung von `TextElement.Foreground`, der Text wird dadurch zwar korrekt vermessen (Rahmen, Spalten und Buttons hatten die richtige Größe), aber nicht gezeichnet.
- Gegenprobe: `Controls.MarkdownView` erzeugt `TextBlock`s **ohne** gesetzten `Foreground` und rendert im selben Fenster korrekt – die Vererbung ist also intakt, nur der Karten-Renderer hat sie ausgehebelt.

**Gotcha:**
- Nie einen `null`-Brush an `Foreground`/`Background` zuweisen, wenn „Standard verwenden“ gemeint ist – Overrides immer an `if (brush is not null)` knüpfen.

### [2026-11-07] 5.8 – Adaptive Cards: NuGet-Renderer statt Eigenbau

**Status:** ✅

**Dateien:**
- `src/App/AvaloniaAgentWorkspace.App.csproj` (`Iciclecreek.AdaptiveCards.Rendering.Avalonia` 1.0.4 wieder aufgenommen, `Avalonia.Markup.Xaml.Loader` 12.1.5 ergänzt)
- `src/Core/AvaloniaAgentWorkspace.Core.csproj` (Renderer-Paket entfernt – Core bleibt Avalonia-frei)
- `src/App/Views/ChatView.axaml` (`ac:AdaptiveCardView` statt `controls:AdaptiveCardView` im Karten-`DataTemplate`)
- `src/App/Views/ChatView.axaml.cs` (Action-Handler auf `RoutedAdaptiveActionEventArgs` umgestellt)
- `src/App/Controls/AdaptiveCardView.cs`, `src/App/Controls/AdaptiveCardActionEventArgs.cs` (gelöscht)
- `plan.md`, `implemented.md`, `.github/skills/avalonia-agent-workspace/SKILL.md`

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 12 Warnungen (6× NU1902 + 6× NU1903, siehe Gotchas)
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 507/507 grün
- Headless-Probe (eigenes Temp-Projekt, Avalonia 12.1.5 + `Avalonia.Headless`): `view.Content = Avalonia.Controls.Grid`, `view.DesiredSize = 261, 135`, Texte `Hallo Karte`, `Status`, `OK` im visuellen Baum
- `Avalonia.Markup.Xaml.Loader.dll` im Output → `12.1.5.0`

**Ursache des alten Fehlschlags:**
- Der Renderer baut seine Controls zur Laufzeit über `AvaloniaRuntimeXamlLoader.Parse`. Sein Nuspec verlangt `Avalonia.Markup.Xaml.Loader` **mindestens** 11.1.1; da kein anderes Paket den Loader referenzierte, löste NuGet auf die *niedrigste* passende Version auf – 11.1.1 – während die App Avalonia 12.1.5 fährt.
- Der Loader kennt die Typen der neueren Avalonia-Assemblys nicht: `RenderCard(card)` warf `XamlTypeSystemException: Unable to resolve type Avalonia.Data.IBinding`, `AdaptiveCardView` fing die Ausnahme und ließ `Content` auf `null`.
- Mit expliziter Referenz auf `Avalonia.Markup.Xaml.Loader` 12.1.5 rendert dasselbe Paket vollständig. 12.1.5 erfüllt die Mindestanforderung 11.1.1, deshalb entsteht **keine** NU1608-Warnung.

**Entscheidungen:**
- **NuGet statt Eigenbau:** die Vorgabe aus 5.8 ist erfüllt – der Eigenbau ist gelöscht, nicht nur stillgelegt. Damit sind `TextBlock`, `RichTextBlock`, `FactSet`, `Table`, `ImageSet`, `ActionSet` und Eingabeelemente wieder Sache des Pakets.
- **Loader-Pin statt Paket-Bump:** die Reparatur ist eine Zeile in der csproj und betrifft nur den Runtime-XAML-Loader; die transparenteren 11.1.0-Reste (`Avalonia.Svg`, `AsyncImageLoader`, `Iciclecreek.Avalonia.Controls.Media`) werden nicht angehoben, solange sie nicht auffallen.
- **Kein Wrapper nötig:** `AdaptiveCardView` funktioniert direkt im `DataTemplate`; ein eigener `ContentControl` um `AdaptiveCardRenderer.RenderCard` wäre doppelter Code.
- **`HostConfig` bleibt Standard:** Theme-Angleichung ist ein eigener Kandidat, kein Teil von 5.8.

**Gotchas:**
- **Der alte „RENDER OK“ war wertlos:** die frühere Probe gab die Statuszeile unbedingt aus. Eine UI-Probe muss `Content`, `DesiredSize` und die tatsächlichen Texte prüfen – nie eine selbst erzeugte Erfolgsmeldung.
- **Transitive Mindestversionen gewinnen:** fehlt eine direkte Referenz, wählt NuGet die niedrigste erfüllende Version. Bei Laufzeit-XAML-Renderern ist das fast immer die falsche.
- **`RenderCard` nimmt genau ein Argument:** `RenderCard(card)`, kein `(card, hostConfig)`; das Ergebnis ist `RenderedAdaptiveCard.Control`.
- **Headless braucht den Dispatcher:** `view.Card = card` allein füllt `Content` nicht; erst `Dispatcher.UIThread.RunJobs()` führt den geposteten Render-Job aus. In der laufenden App erledigt das die Message-Loop.
- **NU1902/NU1903 und PUILOC bleiben bewusst stehen:** transitive `System.Security.Cryptography.Pkcs` 8.0.1 bzw. der PleasantUI-`.resx`-Analyzer; laut Nutzerentscheidung keine `NoWarn`, keine Paket-Bumps, nur dokumentiert.

### [2026-11-07] 8.5c – Adaptive Cards nativ rendern + Tipp-Animation

**Status:** ✅

**Dateien:**
- `src/App/Controls/AdaptiveCardView.cs` (neu: eigener Renderer für Avalonia 12 – `TextBlock`, `RichTextBlock`, `FactSet`, `Image`, `ImageSet`, `Container`, `ColumnSet`, `ActionSet`, `Card`-Aktionen, asynchrones Bildladen)
- `src/App/Controls/AdaptiveCardActionEventArgs.cs` (neu: `Action` + `Handled`)
- `src/App/AvaloniaAgentWorkspace.App.csproj` (`Iciclecreek.AdaptiveCards.Rendering.Avalonia` 1.0.4 entfernt)
- `src/App/Views/ChatView.axaml` (eigener `AdaptiveCardView` im Karten-`DataTemplate`, drei pulsierende `Ellipse.typingDot`-Styles, Indikator an `IsBusy`)
- `src/App/Views/ChatView.axaml.cs` (Action-Handler auf `AdaptiveCardActionEventArgs` umgestellt)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 490/490 grün
- `powershell -File tools/Test-Localization.ps1` → „Localization check passed“ (284 Keys je Katalog)

**Entscheidungen:**
- **Paket aufgegeben, Eigenbau:** `Iciclecreek.AdaptiveCards.Rendering.Avalonia` existiert in genau einer Version (1.0.4) und zielt auf Avalonia 11.1.1. Ein Headless-Probe auf Avalonia 12.1.5 zeigte: Karte wird geparst (`CARD_PARSED=True`, `CARD_IS_SET=True`), aber `Content` bleibt `null` – das Control rendert stillschweigend nichts. Es gibt keine Avalonia-12-Variante, also bleibt nur Eigenbau.
- **Render-Trennung bleibt:** `AdaptiveCards` (Objektmodell + Parsing) liegt weiter in **Core**, gerendert wird ausschließlich in **App** – Core bleibt Avalonia-frei.
- **`HostConfig` nicht nutzbar:** `AdaptiveCards.HostConfig` existiert in 3.1.0 nicht als öffentlicher Typ (`CS0246`), deshalb bringen die Mapper (`MapFontSize`, `MapTextColor`, …) die Theme-Farben selbst mit.
- **Animation rein deklarativ:** drei `Ellipse`-Styles mit phasenverschobenen Opacity-Keyframes (1,2 s, `INFINITE`, `SineEaseInOut`), Sichtbarkeit an `IsBusy` – kein Timer, kein Code-Behind, kein neuer i18n-Key (der Indikator hat keinen Text).
- **Action-Farben über den Namen:** das Paket exponiert keinen benannten Typ für `AdaptiveAction.Style`, deshalb wird `action.Style.ToString()` gegen `Positive`/`Destructive` verglichen.

**Gotchas:**
- **Enums sind `Adaptive`-präfixiert:** `AdaptiveTextSize`, `AdaptiveTextWeight`, `AdaptiveTextColor`, `AdaptiveContainerStyle`, `AdaptiveHorizontalAlignment`, `AdaptiveActionStyle` — die kurzen Namen (`TextSize`, …) ergeben `CS0246`.
- **`AdaptiveRichTextBlock` hat `Inlines`, kein `Paragraphs`** – die Absatzschleife muss zu einer einzigen `TextBlock` mit `Run`-Kindern werden.
- **`AdaptiveTextRun` kennt kein `Bold` und kein `Opacity`:** Fett läuft über `Weight` (`AdaptiveTextWeight.Bolder`), Subtle lässt sich am `Run` nicht abdunkeln (nur am `TextBlock`).
- **Kein `AdaptiveActionStyle`-Typ:** `using AdaptiveCards` hilft nicht, der Name existiert nicht (`CS0103`).
- **Statisch vs. Instanz:** `BuildContainer`/`BuildColumnSet` müssen Instanzmethoden sein, sobald `BuildElement` (Instanz, braucht `ActionInvoked`) gerufen wird – `CS0120` sonst.
- **UI-Bugs mit einer Headless-Probe beweisen, nicht durch XAML-Lesen:** die leere Karte war im Code nicht sichtbar; erst `DESIRED_SIZE=600, 0` + `LOGICAL_CHILDREN=0` haben den Renderer als Ursache belegt.
- **Paket-APIs aus der XML-Doku greppen, nicht per PowerShell-Reflection:** `Assembly.LoadFrom` + `GetTypes()` wirft auf der `net452`-DLL `ReflectionTypeLoadException`; `Select-String` auf `lib\netstandard2.0\AdaptiveCards.xml` liefert die Typen zuverlässig.

### [2026-11-07] 8.5b – Eingebaute Agenten-Vorlagen

**Status:** ✅

**Dateien:**
- `src/Core/Agents/BuiltInAgentDefinition.cs` (neu: `record (Id, NameKey, DescriptionKey, PromptKey, Temperature = 0.7)`)
- `src/Core/Agents/BuiltInAgentCatalog.cs` (neu: `All` mit `general`/`adaptive-card`/`markdown`, Konstanten für die IDs, `Find(id)`)
- `src/App/ViewModels/BuiltInAgentOption.cs` (neu: lokalisierter Name/Description je Definition, `Refresh()` bei Sprachwechsel)
- `src/App/ViewModels/AgentEditorViewModel.cs` (`BuiltInAgents`, `SelectedBuiltInAgent`, `HasSelectedBuiltInAgent`, `AddBuiltInAgentCommand`, `BuiltInLabel`/`AddBuiltInLabel`, Seeding aus dem Katalog, `CreateFromDefinition` ersetzt `CreateSampleAgent`/`CreateAdaptiveCardSampleAgent`)
- `src/App/Views/AgentEditorView.axaml` (ComboBox + „Hinzufügen“ statt Button „Karten-Beispiel“)
- `src/Core/Localization/Lang/de.json` / `en.json` (`AgentEditor.MarkdownSample*`, `BuiltInLabel`, `AddBuiltIn`; `CardSampleButton` entfernt)
- `tests/AvaloniaAgentWorkspace.Tests/BuiltInAgentCatalogTests.cs` (neu, 11 Tests)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 490/490 grün (479 + 11 neue)
- `powershell -File tools/Test-Localization.ps1` → „Localization check passed“ (284 Keys je Katalog)

**Entscheidungen:**
- **Katalog in Core, nur Schlüssel:** `BuiltInAgentDefinition` speichert `NameKey`/`DescriptionKey`/`PromptKey` und keinen sichtbaren Text – damit bleibt Core UI- und sprachfrei und die i18n-Regel gilt auch für Vorlagen.
- **Vorlage = Kopie, kein geteilter Agent:** „Hinzufügen“ materialisiert die Definition über `ILocalizationService` in einen normalen `AgentConfig`. Der Nutzer darf ihn frei ändern, ohne die Vorlage zu verlieren; ein späterer Katalog-Zuwachs wirkt nur auf neu angelegte Kopien.
- **Erststart speist sich aus dem Katalog:** die Seeding-Schleife ersetzt die zwei fest verdrahteten Beispiel-Agenten, sodass eine neue Vorlage nur Katalogzeile + drei Keys braucht. Bestehende `agents.json` bleiben unberührt – dort hilft der Picker.
- **Markdown-Vorlage als Testfall für 5.3:** der Prompt fordert Überschriften, Listen, Tabellen, Zitate und Codeblöcke mit Sprachangabe an, also genau die Elemente, die `MarkdownView` darstellt. Zusammen mit dem Karten-Agenten sind beide Render-Pfade ohne Modell-Tricks testbar.
- **Ein Bedienfeld statt zweier Buttons:** der bisherige Sonderbutton „Karten-Beispiel“ wäre mit jeder weiteren Vorlage gewachsen; die ComboBox skaliert und zeigt die Auswahl lokalisiert an.

**Gotchas:**
- **ComboBox braucht `Mode=TwoWay`:** ohne ihn bleibt `SelectedBuiltInAgent` beim ersten Öffnen `null` und `AddBuiltInAgentCommand` dauerhaft deaktiviert.
- **`CanExecute` an den Property-Wechsel koppeln:** `[NotifyCanExecuteChangedFor(nameof(AddBuiltInAgentCommand))]` am Feld ist Pflicht, sonst bleibt der Button grau, obwohl eine Vorlage gewählt ist.
- **Katalogschlüssel sind für `Test-Localization.ps1` unsichtbar:** dort stehen reine String-Literale, nicht `_localization["…"]`; ein Tippfehler im Key fällt erst zur Laufzeit auf (INFO „defined but never referenced“ ist daher normal).
- **`Temperature` ist `double` in der Definition, `decimal?` im ViewModel:** die Umwandlung passiert in `AgentItemViewModel.FromModel`; das Katalogfeld bewusst `double`, weil `AgentConfig` es so hält.

### [2026-11-07] 8.5 – Adaptive Cards / Dynamic UI from Agent

**Status:** ✅

**Dateien:**
- `src/Core/Cards/AdaptiveCardDocument.cs` (neu: `record (string Markdown, IReadOnlyList<AdaptiveCard> Cards)` + `Empty`)
- `src/Core/Cards/AdaptiveCardParser.cs` (neu: `Parse` über `AdaptiveCard.FromJson`, `Extract` trennt Fences vom Markdown)
- `src/Core/AvaloniaAgentWorkspace.Core.csproj` (`AdaptiveCards` 3.1.0)
- `src/App/AvaloniaAgentWorkspace.App.csproj` (`Iciclecreek.AdaptiveCards.Rendering.Avalonia` 1.0.4)
- `src/App/ViewModels/ChatMessageItemViewModel.cs` (`MarkdownContent`, `HasCards`, `Cards`, `ApplyAdaptiveCards()`)
- `src/App/ViewModels/ChatViewModel.cs` (ein Aufruf `answer.ApplyAdaptiveCards()` nach dem Stream)
- `src/App/Views/ChatView.axaml` / `ChatView.axaml.cs` (`AdaptiveCardView` im `ItemsControl`, `Action`-Handler öffnet `Action.OpenUrl`)
- `src/App/ViewModels/AgentEditorViewModel.cs` (`NewAdaptiveCardSampleCommand`, `CardSampleLabel`, Seeding des zweiten Beispiel-Agents)
- `src/App/Views/AgentEditorView.axaml` (Button „Karten-Beispiel“)
- `src/Core/Localization/Lang/de.json` / `en.json` (4 neue Keys `AgentEditor.CardSample*`)
- `tests/AvaloniaAgentWorkspace.Tests/AdaptiveCardParserTests.cs` (neu, 4 Tests)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 479/479 grün (475 + 4 neue)
- `powershell -File tools/Test-Localization.ps1` → „Localization check passed“ (280 Keys je Katalog)

**Entscheidungen:**
- **NuGet statt Eigenbau (Vorgabe des Auftrags):** `AdaptiveCards` 3.1.0 (offizielles Paket, `netstandard2.0`) übernimmt Objektmodell und Deserialisierung, `Iciclecreek.AdaptiveCards.Rendering.Avalonia` 1.0.4 overnimmt das Rendern. Der zuvor geschriebene eigene Karten-Parser wurde restlos gelöscht – im Repo bleibt nur die Fence-Extraktion als Klebstoff.
- **Paketwahl begründet:** `Iciclecreek.AdaptiveCards.Rendering.Avalonia` ist der **einzige** Avalonia-Renderer auf nuget.org (MIT, `tomlm/Iciclecreek.AdaptiveCards.Rendering.Avalonia`); Schemata 1.0–1.5 inkl. `Table`, `ActionSet` und Eingabeelementen. Ein Eigenbau würde genau das nachbauen, was hier als Paket vorliegt.
- **Trennung von Parsen und Rendern:** `AdaptiveCards` liegt in **Core** (UI-frei, testbar), der Renderer in **App** – Core darf keine Avalonia-Abhängigkeit bekommen.
- **Eigener Namespace `Core.Cards`:** der vorherige Ordner `Core.AdaptiveCards` verdeckte den Bibliotheks-Namespace `AdaptiveCards` und erzeugte `CS0234` in jeder Datei, die beides braucht.
- **`MarkdownContent` getrennt von `Content`:** `Content` bleibt der rohe Stream (Modell-Historie, `ToModel()`), `MarkdownContent` ist der Text ohne Karten-Blöcke. Nur so verschwindet der JSON-Block aus der Markdown-Ansicht, ohne die Konversationshistorie zu verändern.
- **Extraktion einmal nach dem Stream, nicht pro Token:** `ApplyAdaptiveCards()` wird in `ChatViewModel.SendAsync` nach dem `await foreach` aufgerufen. Ein `OnContentChanged`-Hook würde den kompletten Text pro Fragment neu parsen (O(n²)) und die Karte wiederholt neu aufbauen.
- **Aktionen öffnen nur URLs:** der Handler behandelt `AdaptiveOpenUrlAction` per `Process.Start(UseShellExecute = true)` und setzt `e.Handled = true`; `Submit`/`Execute` bleiben absichtlich unbehandelt, weil es im Chat keinen Karten-Datenfluss zurück zum Agenten gibt.
- **Zweiter Beispiel-Agent statt Umbau des ersten:** der „Lokale Assistent“ bleibt unverändert; `Karten-Assistent` kommt beim Erststart dazu und ist über den neuen Button jederzeit nachlegbar (bestehende `agents.json` bleiben unangetastet).

**Gotchas:**
- **Der Renderer zielt auf Avalonia 11.1.1, die App läuft auf 12.1.5.** Vor der Übernahme in einem temporären Headless-Projekt (Avalonia 12.1.5 + `Avalonia.Headless`) verifiziert: `AdaptiveCardView` lässt sich instanziieren und rendern (`RENDER OK`), Assembly-Bindung also kompatibel. Restrisiko: SVG-/Medien-Pfade (`Avalonia.Svg` 11.1.0, `AsyncImageLoader`, `Iciclecreek.Avalonia.Controls.Media`) wurden nicht ausgeführt und könnten erst bei Karten mit `Image`/SVG auffallen.
- **Echter Namespace ≠ Paketname:** `Iciclecreek.AdaptiveCards.Rendering.Avalonia` exponentiert `AdaptiveCards.Rendering.Avalonia` – `using Iciclecreek.*` scheitert mit `CS0234`.
- **`AdaptiveCard.FromJson` wirft mehr als `JsonException`:** der Parser fängt deshalb `Exception` und liefert `null`; eine kaputte Karte darf keine ganze Antwort zerstören.
- **Default-`HostConfig` ist hell:** auf einem dunklen PleasantUI-Theme können Karten-Texte schlecht lesbar sein. Kein Blocker (die Karte bringt eigene Flächen/Farben mit), aber Kandidat für eine themebasierte `HostConfig`.
- **Beispiel-Prompt verbietet Eingabefelder:** `Action.Submit` ohne Rückkanal wäre eine Sackgasse; der Prompt erlaubt nur `OpenUrl`, `Submit` und `ShowCard` als Aktionen und verlangt höchstens zwei Sätze Begleittext.
- **XAML-Event-Handler im `DataTemplate`:** `Action="OnAdaptiveCardAction"` in der Vorlage wird gegen die `x:Class` der View aufgelöst – funktioniert, solange die Vorlage in derselben Datei steht.

### [2026-11-07] MP.9 – Lokale Provider automatisch erkennen

**Status:** ✅

**Dateien:**
- `src/Core/Models/LocalProviderSuggestion.cs` (neu: `Kind`, `DisplayNameKey`, `Endpoint`, `ModelCount`, `SuggestedModel`)
- `src/Core/Interfaces/ILocalProviderDiscoveryService.cs` (neu: `Candidates` + `DiscoverAsync`, dokumentiert als „wirft nie“)
- `src/Core/Services/LocalProviderDiscoveryService.cs` (neu: prüft alle `IsLocal`-Deskriptoren parallel über `IModelCatalogService`, gemeinsame Deadline `DefaultDiscoveryTimeout = 2 s`)
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (Registrierung des Singletons)
- `src/App/ViewModels/LocalProviderOption.cs` (neu: Listen-Item mit lokalisiertem `Summary`, `Refresh()` für den Sprachwechsel)
- `src/App/ViewModels/SettingsViewModel.cs` (`DiscoveredProviders`, `DiscoverLocalProvidersCommand`, `ApplyDiscoveredProviderCommand`, Status-Keys, Start-Suche aus dem Konstruktor)
- `src/App/Views/SettingsView.axaml` (Abschnitt „Lokale Anbieter“: Suchen/Übernehmen, unbestimmter `ProgressBar`, Treffer-ComboBox, Status)
- `src/Core/Localization/Lang/de.json` / `en.json` (9 neue Keys `Settings.Discovery.*`)
- `tests/AvaloniaAgentWorkspace.Tests/LocalProviderDiscoveryServiceTests.cs` (neu: 7 Tests)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 475/475 grün (468 + 7 neue)
- `powershell -File tools/Test-Localization.ps1` → „Localization check passed“ (276 Keys je Katalog)

**Entscheidungen:**
- **Neuer Core-Dienst statt Erweiterung von `ILlmAvailabilityService`/`ILlmConnectionProbe`:** beide arbeiten ausschließlich am **aktiven** Profil; für „welche lokalen Endpunkte sind überhaupt da?“ braucht es einen eigenen Vertrag.
- **Der Modell-Katalog ist die Sonde:** `GetModelsAsync(profile, ct)` ist exakt die Anfrage, die die Settings-Seite später selbst stellt – sie antwortet ohne Modell-Ladevorgang, kostet keine Tokens und liefert die Modell-Ids als Nebeneffekt. Deshalb keine zweite HTTP-Logik.
- **Nur `IsLocal`-Deskriptoren werden geprüft:** die Kandidatenliste kommt aus `ModelProviderDefaults.All.Where(d => d.IsLocal)`, damit ein künftiger lokaler Anbieter ohne Änderung an der Discovery auftaucht – und ein Cloud-Anbieter nie ohne Key kontaktiert wird.
- **Antwort ohne Modelle ist ein Treffer:** ein laufendes LM Studio ohne heruntergeladenes Modell ist erreichbar und wird angeboten (`ModelCount = 0`, `SuggestedModel = null`).
- **Gemeinsame Deadline (2 s):** alle Kandidaten laufen in `Task.WhenAll`; ein abgelehnter Port antwortet sofort, nur ein hängender Server wird von der Deadline gekappt. Der Katalog-Timeout (10 s) wäre für die UI zu lang.
- **Start-Suche im Konstruktor:** `DiscoverLocalProvidersCommand.Execute(null)` am Ende des VM-Konstruktors – die Seite ist sofort bedienbar, die Treffer erscheinen nachträglich. Kein Blockieren des Starts, wenn kein Dienst läuft.
- **Reihenfolge beim Übernehmen:** erst `SelectedProvider` (sein Handler ruft `SetActive` + `ApplyProfileToFields` + `LoadModelsCommand`), **dann** `LlmEndpoint` und `LlmModel` – umgekehrt würde `ApplyProfileToFields` die eben gesetzten Werte überschreiben.

**Gotchas:**
- **`DiscoverAsync` darf nie werfen:** jede Ausnahme einer Sonde wird pro Kandidat gefangen und als „nicht erreichbar“ gewertet; nur die Abbruch-Deadline beendet die Anfrage. Ein kaputter lokaler Server kann die Settings-Seite damit nicht lahmlegen.
- **Discovery startet beim Erzeugen des ViewModels**, also vor dem ersten Rendern: die Collections `DiscoveredProviders`/`SelectedDiscoveredProvider` müssen beim Start leer sein dürfen (`SelectedDiscoveredProvider = null` → `HasSelectedDiscoveredProvider` bleibt `false`, der Übernehmen-Button ist deaktiviert).
- **`LocalProviderOption` merkt sich die Lokalisierung**, nicht den fertigen Text – `Refresh()` wird in `OnCultureChanged` über alle Treffer aufgerufen, sonst bliebe die Trefferliste nach einem Sprachwechsel in der alten Sprache stehen.
- **Die Status-Keys `Settings.Discovery.Searching/Found/None` werden nur als Konstanten übergeben**; der Localization-Check meldet sie deshalb als „defined but never referenced“ (INFO, kein Fehler) – genau wie `Settings.Models.*` und `Settings.Connection.*`.

### [2026-11-07] MP.6 – Settings-UI für Provider

**Status:** ✅

**Dateien:**
- `src/App/ViewModels/ProviderOption.cs` (neu: Listen-Item mit `Id`, `Profile`, `Name`, `RefreshName` – lokalisiert wie `CultureOption`/`AccentOption`)
- `src/App/ViewModels/SettingsViewModel.cs` (Provider-Auswahl, Endpoint/Modell-Schreibpfad auf das Profil, API-Key nur im Speicher, `LoadModelsCommand`, `TestConnectionCommand` über `ILlmConnectionProbe`, Status-Keys für Sprachwechsel)
- `src/App/Views/SettingsView.axaml` (Provider-Bereich: ComboBox, Endpoint, Modell + Katalog-Dropdown + Laden, API-Key mit Status/Hinweis, Verbindungstest mit inline Status)
- `src/Core/Localization/Lang/de.json` / `en.json` (23 neue Keys: `Settings.Provider`, `Settings.Models.*`, `Settings.ApiKey.*`, `Settings.Connection.*`, `Providers.*.Name`; `Settings.ConnectionOk`/`ConnectionFailed` entfernt)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 468/468 grün
- `powershell -File tools/Test-Localization.ps1` → „Localization check passed“ (267 Keys je Katalog)

**Entscheidungen:**
- **Provider-Wechsel aktiviert sofort:** `OnSelectedProviderChanged` ruft `_providers.SetActive(id)` und lädt danach die Modellliste – kein „Übernehmen“-Schritt, weil `SetActive`/`Save` ohnehin `Changed` feuern und den Kernel verwerfen.
- **`ISemanticKernelService` aus dem SettingsViewModel entfernt:** der frühere `TestConnectionAsync` fragte den Kernel; jetzt prüft `ILlmConnectionProbe.ProbeAsync(profile)` das **ausgewählte** Profil, also auch einen Anbieter, der noch nicht aktiv ist. Ein manuelles `ResetKernel()` ist überflüssig, weil der Katalog es beim Speichern auslöst.
- **API-Key ohne Persistenz:** `OnApiKeyChanged` schreibt nur in `profile.ApiKey` und ruft `_providers.NotifyChanged()` – kein `Save(profile)`, kein `_settings.Save()`. Der Key wirkt sofort im Kernel, überlebt aber keinen Neustart (MP.4 bleibt übersprungen).
- **Modell-Dropdown ist optional:** das Freitextfeld bleibt führend (`Settings.LlmModelHint` erklärt den Provider-Standard); die Auswahl schreibt nur `LlmModel`. Ein fehlgeschlagener Katalogabruf blockiert die Seite nicht, sondern zeigt `Settings.Models.Failed` mit lokalisiertem Grund.
- **Fehlergründe lokalisiert:** `LlmConnectionFailureKind` → `Settings.Connection.Reason.{NotReachable|Timeout|Unauthorized|NotFound|Unexpected}`; dieselbe Zuordnung nutzt der Modell-Katalog.
- **Statuszeilen überleben den Sprachwechsel:** die VM merkt sich Key + Argumente (`_connectionStatusKey`, `_modelListStatusKey`, `_apiKeyStatusKey`) und rendert sie im `CultureChanged`-Handler neu – analog zu `_updateStatusKey`.
- **Keine ViewModel-Tests:** `tests/` referenziert nur Core; die Akzeptanzkriterien für MP.6 fordern keine Tests, und ViewModel-Tests würden einen Avalonia-Headless-Stack in die Testprojekt-Referenzen ziehen. Die Logik ist daher bewusst so geschnitten, dass sie in Core-Tests (Probe, Katalog) abgedeckt bleibt.

**Gotchas:**
- **`ProgressRing` aus PleasantUI hat kein `IsActive`** → `AVLN2000` beim Build. Im Projekt ist überall `ProgressBar IsIndeterminate="True"` das Muster für Beschäftigung; so auch hier.
- **`Providers.*.Name` fehlten in beiden Katalogen**, obwohl `ModelProviderDescriptor.DisplayNameKey` genau darauf zeigt – `ProviderOption.RefreshName` fällt bei fehlendem Key auf `DisplayNameOrKind` zurück, was den Fehler verdeckt (die UI zeigt dann den Enum-Namen statt „LM Studio“).
- **Re-Entrancy beim Befüllen:** `ApplyProfileToFields` setzt die Felder unter `_isApplyingProfile`; ohne diese Sperre würde jeder Provider-Wechsel Endpoint/Modell/Key des **neuen** Profils sofort wieder in dieses zurückschreiben (und beim Key unnötig `NotifyChanged` auslösen).
- **`_selectedProvider` im Konstruktor über das Backing-Feld setzen**, nicht über die Property – sonst feuert `OnSelectedProviderChanged` während der Initialisierung und greift auf noch nicht befüllte Collections zu.
- **`LlmConnectionFailureKind` liegt in `Core.Models`**, nicht in `Core.Interfaces` – fehlendes `using` äußert sich als CS0246.

### [2026-11-07] MP.4 – API-Key-Verschlüsselung (übersprungen)

**Status:** ⏭ zurückgestellt (Entscheidung des Nutzers, nicht umgesetzt)

**Nicht geänderte Dateien:** keine – der Task wurde vor der Implementierung gestrichen.

**Verifikation:** entfällt (Build/Test unverändert grün: 0 Fehler, 0 Warnungen; 430/430 Tests).

**Vorbestehender Zustand, der dadurch bestehen bleibt:**
- `ModelProviderProfile.ApiKey` ist `[JsonIgnore]` → der Key landet **nicht** in `appsettings.user.json` (durch `Roundtrip_DoesNotWritePlainTextApiKey` abgesichert).
- `ModelProviderProfile.ApiKeyProtected` existiert als Aufhängepunkt, wird aber von niemandem geschrieben oder gelesen.
- **Folge für den Nutzer:** ein echter API-Key (OpenRouter, Cloud-Endpunkte) muss nach jedem App-Start neu eingetragen werden. Lokale Provider (LM Studio/Ollama) sind davon nicht betroffen, weil sie den Platzhalter-Key nutzen.

**Entscheidungen:**
- Kein Klartext-Fallback einführen, um „Persistenz“ vorzutäuschen – lieber gar kein Key auf Platte als Klartext.
- `ApiKeyProtected` bleibt im Modell, damit ein späterer Task die Verschlüsselung ohne Schema-Bruch nachrüsten kann.
- MP.6 wurde in `plan.md` von der Abhängigkeit auf MP.4 gelöst und im Akzeptanzkriterium auf „Key nur zur Laufzeit“ umformuliert.

**Gotchas:**
- Wer MP.6 baut, darf dem Nutzer keine Key-Persistenz versprechen; die UI sollte den fehlenden Key nach einem Neustart sichtbar machen (z. B. „Key nicht gesetzt“), statt still mit Platzhalter zu arbeiten.

### [2026-11-07] MP.1–MP.3 – Modell-Provider als Profile

**Status:** ✅

**Dateien:**
- `src/Core/Models/ModelProviderKind.cs` (neu: `LmStudio`, `Ollama`, `OpenRouter`, `OpenAiCompatible`)
- `src/Core/Models/ModelProviderKindJsonConverter.cs` (neu: unbekanntes/fehlendes Kind → `LmStudio`, schreibt den Namen)
- `src/Core/Models/ModelProviderDescriptor.cs` + `ModelProviderDefaults` (neu: Default-Endpoint, Platzhalter-Modell, Standard-Header je Kind)
- `src/Core/Models/ModelProviderProfile.cs` (neu: `Id`, `Kind`, `DisplayName`, `Endpoint`, `Model`, `ApiKey`, `Headers`; `IsUsable`, `TryGetEndpointUri`, `EffectiveModel`, `EffectiveApiKey`, `GetEffectiveHeaders`, `Fingerprint`, `Clone`, `CopyFrom`)
- `src/Core/Interfaces/IModelProviderCatalog.cs` + `ModelProviderChangedEventArgs.cs` (neu: `Profiles`, `ActiveProfile`, `Kinds`, `Find`, `Resolve`, `SetActive`, `Save`, `NotifyChanged`, `Changed`)
- `src/Core/Services/ModelProviderCatalog.cs` (neu: einzige Quelle für den aktiven Provider)
- `src/Core/Settings/AppSettings.cs` (`ProviderProfiles`, `ActiveProviderId`, `EnsureProviderProfiles()` inkl. Migration und Reparatur, Legacy-Tripel nur noch als Lese-Eingabe)
- `src/Core/Services/SemanticKernelService.cs` (Kernel aus dem Profil, Fingerprint-Cache, dedizierter `HttpClient` für Provider-Header, `ResetKernel`, `Changed`-Abo)
- `src/Core/Services/LlmConnectionProbe.cs` + `src/Core/Interfaces/ILlmConnectionProbe.cs` (probt das aktive oder ein übergebenes Profil)
- `src/Core/Interfaces/ISemanticKernelService.cs` (`ResetKernel`)
- `src/Core/Interfaces/IAppSettingsService.cs`, `src/Core/Services/AppSettingsService.cs` (Doku/Anpassung an Profile)
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (`IModelProviderCatalog` als Singleton, an Kernel-Service und Probe durchgereicht)
- `src/App/ViewModels/SettingsViewModel.cs` (liest/schreibt den Endpoint über das aktive Profil, `ResetKernel` nach Änderung)
- `tests/AvaloniaAgentWorkspace.Tests/ModelProviderProfileTests.cs` (neu: 17 Tests)
- `tests/AvaloniaAgentWorkspace.Tests/ModelProviderCatalogTests.cs` (neu: 7 Tests)
- `tests/AvaloniaAgentWorkspace.Tests/LlmConnectionProbeTests.cs` (auf Profile umgestellt, OpenRouter-Header-Test)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Fehler, 0 Warnungen
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 430/430 grün

**Entscheidungen:**
- **Ein Connector für alle Provider:** LM Studio, Ollama und OpenRouter sind OpenAI-kompatibel, deshalb reicht `AddOpenAIChatCompletion` – keine zusätzliche Paketabhängigkeit.
- **Provider-Header über einen eigenen `HttpClient`:** Der OpenAI-Connector bietet keinen Header-Hook; `DefaultRequestHeaders` ist nach dem ersten Request eingefroren, deshalb wird der Client pro Fingerprint neu gebaut.
- **Fingerprint statt „Settings geändert“-Flag:** `SemanticKernelService` cached den Kernel und vergleicht `ModelProviderProfile.Fingerprint` (Endpoint, Modell, Key, Header, Kind). Damit wirkt ein Profilwechsel sofort, ohne dass jede Schreiboperation explizit benachrichtigen muss; `ResetKernel` bleibt als direkter Weg für die UI.
- **Legacy-Tripel wird nur gelesen:** `EnsureProviderProfiles()` migriert `LlmEndpoint`/`LlmModel`/`LlmApiKey` einmalig in ein Profil und setzt die Felder danach auf `null`, damit neuere Dateien kein Duplikat mehr enthalten; kaputte Profile (leere/doppelte `Id`, unbekanntes `ActiveProviderId`) werden repariert statt zu werfen.
- **`Save` klont beim Anlegen:** Ein neues Profil wird als `Clone()` abgelegt, ein bestehendes per `CopyFrom` aktualisiert – so kann die UI an ihrem Entwurf weiterarbeiten, ohne die Einstellungen von außen zu verändern.
- **Azure OpenAI bewusst ausgelassen:** eigener Connector plus Deployment-/`ApiVersion`-Semantik → separater Task bei Bedarf.

**Gotchas:**
- `ModelProviderKindJsonConverter` muss bei `null`/unbekannten Werten `LmStudio` liefern, sonst scheitert das Laden einer handgeschriebenen `appsettings.user.json` an der ganzen Datei.
- Tests dürfen nicht mehr `settings.LlmEndpoint = …` setzen: nach `EnsureProviderProfiles()` ist das Feld ein Migrations-Eingang und wird ignoriert – stattdessen `settings.ResolveActiveProvider().Endpoint = …`.

### [2026-11-07] 7.5 – Auto-Update-Check in der App

**Status:** ✅

**Dateien:**
- `src/Core/Updates/UpdateCheckResult.cs` (neu: `UpdateCheckStatus` + Ergebnis-Record mit Fabrikmethoden)
- `src/Core/Updates/UpdateApplyResult.cs` (neu: `UpdateApplyStatus` + Ergebnis-Record)
- `src/Core/Updates/UpdateStateChangedEventArgs.cs` (neu)
- `src/Core/Updates/UpdateVersion.cs` (neu: liest die Informational Version, schneidet `+metadata` ab)
- `src/Core/Interfaces/IUpdateInstaller.cs` (neu: Port zum Paketierer)
- `src/Core/Interfaces/IUpdateService.cs` (neu: Fassade für die UI)
- `src/Core/Services/NullUpdateInstaller.cs` (neu: No-op-Fallback, meldet `Unsupported`)
- `src/Core/Services/UpdateService.cs` (neu: serialisiert Prüfen/Installieren, fängt Fehler ab, publiziert `StateChanged`)
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (`TryAddSingleton<IUpdateInstaller>` + `AddSingleton<IUpdateService>`)
- `src/App/Services/VelopackUpdateInstaller.cs` (neu: `UpdateManager` über `SimpleWebSource`, `Lazy` wegen lokalem Installationszustand)
- `src/App/ViewModels/UpdateDialogViewModel.cs` (neu: lokalisierte Labels, Statuszeile, `Install`/`Later`)
- `src/App/Views/UpdateDialogWindow.axaml` + `.axaml.cs` (neu: schwebender Dialog, DI-Konstruktor setzt `DataContext` vor `InitializeComponent()`)
- `src/App/App.axaml.cs` (Registrierung von `UpdateFeedSettings`/`IUpdateInstaller`/Dialog, Startprüfung `CheckForUpdatesAsync`)
- `src/App/ViewModels/SettingsViewModel.cs` + `src/App/Views/SettingsView.axaml` (Abschnitt „Updates“ mit Version, Knopf und Statuszeile)
- `src/Core/Localization/Lang/de.json` / `en.json` (`Settings.Updates.*`, `Update.Dialog.*`)
- `tests/AvaloniaAgentWorkspace.Tests/UpdateServiceTests.cs` (neu: 6 Tests)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Warnungen, 0 Fehler
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release --no-build` → 398/398 grün (392 + 6 neue)
- `tools/Test-Localization.ps1` → 191 referenzierte Schlüssel, Parität de/en, Check bestanden

**Entscheidungen:**
- **Port in Core, Velopack nur in `src/App`:** Die Testprojekt-Referenz zeigt ausschließlich auf Core, also muss die prüfbare Logik dort liegen; `VelopackUpdateInstaller` ist der einzige Ort mit `using Velopack`.
- **`TryAddSingleton<IUpdateInstaller>` + `AddSingleton<IUpdateService>`:** gleiches Muster wie bei `IFilePickerService` – die Core-Registrierung bleibt für nicht installierte Hosts lauffähig, die App überschreibt sie (letzte Registrierung gewinnt).
- **`Lazy<UpdateManager?>` im Adapter:** Der Konstruktor des `UpdateManager` liest den lokalen Installationszustand; das darf nicht beim DI-Aufbau passieren, sondern erst beim ersten Zugriff.
- **Statuszeile als Schlüssel + Argumente:** Damit kann `CultureChanged` die bereits angezeigte Meldung neu rendern, statt sie zu verlieren.
- **Kein `IsBusy` im Service:** Der Service serialisiert über ein `SemaphoreSlim`; die Beschäftigt-Anzeige ist Sache der ViewModels.

**Gotchas:**
- **`dotnet run` ist kein Velopack-Build:** `IsInstalled` ist `false` bzw. `NotInstalledException` fliegt – das wird zu `Unsupported` degradiert, es gibt also weder Absturz noch Dialog im Entwicklungsbetrieb.
- **`UpdateFeedSettings` muss zu den `vpk pack`-Argumenten passen:** Weichen `PackId`, `Channel` oder `FeedUrl` von der Release-Pipeline ab, findet der Check nie ein Update.
- **`ApplyUpdatesAndRestart` beendet den Prozess sofort:** Danach läuft kein Code mehr, die Rückgabe `Started` ist rein dokumentarisch.
- **Dialog braucht einen sichtbaren Owner:** `ShowDialog` scheitert ohne sichtbares Hauptfenster, deshalb `Show()` als Fallback.
- **Lokalisierungs-Gate erkennt nur Literale:** Schlüssel, die über eine Variable an `Get(...)` gehen (z. B. `Settings.Updates.Available`), erscheinen als „defined but never referenced“ – dasselbe Verhalten wie bei den bestehenden `Settings.ConnectionOk/Failed`.

### [2026-11-07] 5.7 – Tray-Icon + Chat-Overlay

**Status:** ✅

**Dateien:**
- `src/App/Views/ChatOverlayWindow.axaml` (neu: kompaktes, schwebendes Fenster `620x680`, `ShowInTaskbar="False"`, `Topmost="True"`, Inhalt = `<views:ChatView />`)
- `src/App/Views/ChatOverlayWindow.axaml.cs` (neu: DI-Konstruktor setzt `DataContext` vor `InitializeComponent()`, Positionierung unten rechts, `Esc` blendet aus, Titel folgt der Kultur)
- `src/App/App.axaml.cs` (TrayIcon-Aufbau, Klick-Handler, Overlay-Lifecycle, Aufräumen in `ShutdownRequested`)
- `src/Core/Localization/Lang/de.json` / `en.json` (`Tray.ToolTip`, `Tray.OpenOverlay`, `Tray.ShowMainWindow`, `Tray.Exit`, `ChatOverlay.Title`)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Warnungen, 0 Fehler
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release --no-build` → 392/392 grün
- `tools/Test-Localization.ps1` → 183 referenzierte Schlüssel, Parität de/en, keine Lücken
- Start-Smoke-Test: `src/App/bin/Release/net9.0/AvaloniaAgentWorkspace.App.exe` läuft 8 s ohne Ausnahme an (TrayIcon-Aufbau und `AssetLoader.Open` des Icons sind damit zur Laufzeit belegt), danach beendet
- **Nicht automatisiert geprüft:** Klick auf das Tray-Icon und Bedienung des Overlays – nur manuell am Desktop nachvollziehbar

**Entscheidungen:**
- **Tray-Icon in Code statt XAML:** `TrayIcon` ist kein Control der visuellen Baumstruktur; die Registrierung über das attached Property `TrayIcon.SetIcons(this, new TrayIcons { … })` braucht ohnehin Code-Behind.
- **Overlay als eigenes Fenster mit zweiter `ChatView`-Instanz:** Beide Views binden an dasselbe Singleton-`ChatViewModel`, es gibt also nur einen Gesprächsverlauf und eine Streaming-Anzeige – ohne Umbau des ViewModels.
- **`ChatOverlayWindow` transient registriert:** Schließt der Nutzer das Overlay mit dem ✕, wird beim nächsten Tray-Klick eine frische Instanz erzeugt; `Esc` blendet dagegen nur aus (`Hide`), damit der Zustand erhalten bleibt.
- **Schließen des Hauptfensters beendet weiterhin die App:** Ein „Minimieren in den Tray“ wäre eine Verhaltensänderung der bestehenden Fensterlogik und ist bewusst nicht Teil dieses Tasks.
- **Positionierung nur beim ersten Öffnen (`_positioned`):** Danach behält das Fenster die vom Nutzer gewählte Position.

**Gotchas:**
- **`TrayIcon`-API in Avalonia 12:** Typen liegen in `Avalonia.Controls` (`TrayIcon`, `TrayIcons`, `NativeMenuItem`, `NativeMenuItemSeparator`, `WindowIcon`); die Referenz-Assemblies unter `ref/net8.0` geben sie über Reflection nicht preis – die XML-Doku unter `lib/net8.0` und ein String-Heap-Scan der DLL sind die verlässliche Quelle.
- **Icon-Uri braucht den Assembly-Namen:** `avares://AvaloniaAgentWorkspace.App/Assets/app.ico` (Projektname `AvaloniaAgentWorkspace.App`, kein `AssemblyName`-Override).
- **Natives Menü kennt keine Bindings:** `ToolTipText` und die `Header` der `NativeMenuItem`s müssen bei `CultureChanged` aktiv neu gesetzt werden (`Dispatcher.UIThread.Post`), sonst bleibt der Tray-Text in der alten Sprache.
- **`TrayIcon.Dispose()` in `ShutdownRequested`:** Das Icon gehört nicht zum Fenster-Lebenszyklus und bleibt sonst als Geister-Symbol in der Taskleiste zurück.
- **Pixel-Rechnung für die Ecke:** `Bounds` sind DIPs, `Screens.*` liefert Pixel – Multiplikation mit `screen.Scaling` ist Pflicht, sonst sitzt das Overlay bei Skalierung 125 %/150 % außerhalb.

### [2026-11-07] 7.4 – Release-Pipeline (Tag → Velopack-Paket → GitHub Release + Feed)

**Status:** ✅

**Dateien:**
- `.github/workflows/release.yml` (neu: Tag-Trigger `v*` plus `workflow_dispatch` mit Versions-Input; Version wird aus dem Tag abgeleitet und validiert)
- `src/Core/Updates/UpdateFeedSettings.cs` (XML-Doc: `FeedUrl` muss zum publizierenden Host passen)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Warnungen, 0 Fehler
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release --no-build` → 392/392 grün
- Workflow-YAML mit einem Parser validiert (`npx js-yaml`), Aufbau: Checkout → .NET 9/10 → `vpk` installieren → Version auflösen → Restore → Build → Paketieren → Release
- **Nicht ausgeführt:** es gibt kein GitHub-Remote (`origin` = `git.furesoft.de`), GitHub Actions läuft dort nicht. Die lokal verifizierte Kette ist der Paketierungsschritt (`tools/Pack-Release.ps1`, siehe 7.3), der im Workflow unverändert aufgerufen wird.

**Entscheidungen:**
- **`ubuntu-latest` statt `windows-latest`:** `vpk` ist ein reines .NET-Tool und `vpk pack --runtime win-x64` erzeugt die Windows-Pakete plattformübergreifend (nur MSI-Installer brauchen Windows, siehe 7.6). Damit läuft der Release-Job auf dem einzigen Runner, der zur Verfügung steht.
- **`vpk upload github --merge` statt eigener Upload-Schritte:** Der Feed `releases.win.json` muss laut Velopack-Doku **alle** remote vorhandenen Pakete spiegeln. `--merge` hängt die neuen Assets an das bestehende Release an, statt es zu ersetzen – sonst verlieren ältere Installationen ihren Update-Pfad.
- **`vpk download github` vor dem Packen:** lädt das zuletzt veröffentlichte Paket nach `artifacts/releases`, damit `vpk pack` Delta-Pakete berechnen kann und der neu erzeugte Feed die Vorgänger-Einträge enthält. Beim ersten Release schlägt der Schritt fehl → `continue-on-error: true` mit Warnung.
- **`--publish` + `--pre`:** Veröffentlichen statt Draft; Versionen mit `-`-Suffix (z. B. `0.1.0-56` aus GitVersion) werden automatisch als Pre-Release markiert, damit stabile Clients sie nicht angeboten bekommen.
- **Kein `--targetCommitish`:** Bei einem Tag-Push existiert das Tag bereits; bei `workflow_dispatch` legt GitHub es auf dem Default-Branch an – das ist jeweils das gewünschte Ziel.
- **Version aus dem Tag, nicht aus GitVersion:** Das Tag ist die verbindliche Release-Version; das Skript erhält sie über `-PackVersion`.

**Gotchas:**
- **Feed-URL und Upload-Ziel müssen zusammenpassen:** `UpdateFeedSettings.DefaultFeedUrl` zeigt weiterhin auf `git.furesoft.de` (kanonisches Repo). Wird das Projekt als GitHub-Mirror veröffentlicht, muss die Konstante auf `https://github.com/{owner}/{repo}/releases/latest/download` geändert werden, sonst findet die App (Task 7.5) keinen Feed.
- **Signing bleibt offen:** Ohne Zertifikat warnt `vpk` weiter; Azure Artifact Signing (ab Velopack 1.3 ohne `signtool.exe`, auch unter Linux) ist der automatisierbare Weg für 7.6.

### [2026-11-07] 7.3 – Velopack-Packaging

**Status:** ✅

**Dateien:**
- `src/App/AvaloniaAgentWorkspace.App.csproj` (neues Paket `Velopack` 1.2.161)
- `src/App/Program.cs` (`VelopackApp.Build().Run()` als **erste** Anweisung in `Main`)
- `src/Core/Updates/UpdateFeedSettings.cs` (neu: `PackId`, `Channel`, `FeedUrl` samt Defaults – muss mit dem Pack-Skript übereinstimmen)
- `tools/Pack-Release.ps1` (neu: Publish für `win-x64` + `vpk pack`, Version aus `src/App/obj/gitversion.json`, Aufräumen des Publish-Ordners, Artefakt-Auflistung)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Warnungen, 0 Fehler
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release --no-build` → 392/392 grün
- `./tools/Pack-Release.ps1` → `AvaloniaAgentWorkspace-win-Setup.exe`, `AvaloniaAgentWorkspace-0.1.0-56-full.nupkg`, `releases.win.json` und `assets.win.json` erzeugt; `vpk` bestätigt `Verified VelopackApp.Run() in 'System.Void ...Program::Main(System.String)'`

**Entscheidungen:**
- **`Velopack` als App-Paket, nicht Core**: Der Install-/Update-Hook gehört zum Einstiegspunkt; Core bleibt UI- und Packaging-frei.
- **Version aus GitVersion (`FullSemVer`)**: Fortlaufende Prerelease-Nummern (`0.1.0-56`) sorgen dafür, dass jeder Commit eine neuere Paketversion ergibt – ohne manuelles Bumpen. `-PackVersion` überschreibt das bei Bedarf.
- **Self-contained als Default** (`-FrameworkDependent` schaltet um): Der Setup-Installer installiert ohne zusätzliche .NET-Voraussetzung; kleinere Pakete sind per Switch möglich.
- **Update-Feed-Konfiguration als Code-Konstante** statt Settings-Datei: `UpdateFeedSettings` liefert die Werte, die der in 7.5 folgende `UpdateManager` braucht – eine Einstellungs-UI wäre erst mit 6.5 sinnvoll.

**Gotchas:**
- **`VelopackApp.Build().Run()` muss vor jeder Avalonia-Initialisierung laufen** – sonst bricht der Installer-Hook (`--veloapp-install` etc.) und `vpk pack` meldet die App als nicht Velopack-fähig.
- **`vpk pack` ohne `--runtime` warnt und nimmt x86 an** – das ist irreführend, weil das Publish-Ziel `win-x64` ist; das Skript gibt `--runtime` deshalb explizit mit.
- **Version muss aus dem *Build*-Output gelesen werden** (`src/App/obj/gitversion.json`), nicht aus Git; ohne vorherigen Build existiert die Datei nicht.
- **Es bleiben `vpk`-Warnungen zu fehlenden Signing-Parametern** – gewollt, Code-Signing ist Task 7.6.
- **`artifacts/` ist bereits gitignored**, die Pakete gehören nicht ins Repository.

### [2026-11-07] 7.2 – CI-Pipeline und Localization-Gate

**Status:** ✅

**Dateien:**
- `.github/workflows/ci.yml` (neu: `ubuntu-latest`, `fetch-depth: 0`, .NET 9 + 10 SDK, Restore → Build mit `-warnaserror` → Test mit TRX → Localization-Check → GitVersion-Ausgabe → Publish → Artefakt-Upload; `run:`-Schritte in Bash-Syntax, `$SOLUTION`/`$CONFIGURATION` als Shell-Variablen)
- `tools/Test-Localization.ps1` (neu: prüft Katalog-Parität, Duplikate, leere Werte und – der eigentliche Mehrwert – jeden aus XAML/C# **referenzierten** Schlüssel gegen alle Kataloge)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Warnungen, 0 Fehler
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release --no-build` → 392/392 grün
- `powershell -File tools/Test-Localization.ps1` → `Localization check passed.` (178 referenzierte Schlüssel, 2 Kataloge, 31 `INFO:`-Zeilen für dynamisch gebildete Schlüssel)
- `dotnet publish src/App/... -c Release --no-build -o artifacts/publish` → Ausgabe erzeugt

**Entscheidungen:**
- **`ubuntu-latest` statt `windows-latest`:** Auf dem kanonischen Host existiert nur dieses Runner-Label; ein Job mit `windows-latest` bleibt mit „Kein passender Runner online“ in der Warteschlange. Die CI startet die UI nie, braucht also kein Windows.
- **Zwei SDKs (`9.0.x` + `10.0.x`)**: Das `.slnx`-Format verlangt das .NET-10-SDK, die Projekte zielen aber auf `net9.0` und die Tests brauchen die 9.0-Runtime.
- **`-warnaserror` im Build**: Setzt die Projektregel „warnungsfrei“ technisch durch.
- **Lokalisierungs-Gate als Skript, nicht als Test**: `LocalizationTests` deckt Parität und leere Werte ab; neu ist die Prüfung *referenzierter* Schlüssel – das kann kein Unit-Test sehen.

**Gotchas:**
- **Das Remote ist `git.furesoft.de` und fährt Forgejo Actions** – die Workflows laufen dort, aber ausschließlich auf `ubuntu-latest`. Ein `windows-latest`-Job wird nie zugewiesen („Kein passender Runner online mit Label: windows-latest“), und Linux ist Bash: `$env:SOLUTION` aus der Windows-Fassung ist ungültig, korrekt ist `"$SOLUTION"`.
- **`shell: pwsh` nur für das Localization-Gate:** Das Skript ist PowerShell und braucht `pwsh` im Runner-Image; die rein informative GitVersion-Ausgabe läuft deshalb in Bash (`sed`), um die Abhängigkeit klein zu halten.
- **`fetch-depth: 0` ist Pflicht**: Ohne vollständige Historie und Tags meldet GitVersion `VersionSourceSemVer=0.0.0`.
- **`$error` ist in PowerShell schreibgeschützt** – als Schleifenvariable unbrauchbar.
- **`$PSScriptRoot` ist in Parameter-Defaults leer** (PS 5.1) – der Repo-Pfad wird deshalb *nach* dem `param`-Block aufgelöst.
- **Indexer-Muster nicht pauschal matchen**: `["…"]` trifft auch fremde Dictionaries (z. B. den Sprach-Alias `"vb.net"` im `SyntaxHighlighter`); das Muster ist auf `_localization["Key"]` eingeschränkt.
- **`ConvertFrom-Json` verwirft doppelte Schlüssel still** – Duplikate werden deshalb per Regex auf dem Rohtext erkannt.

### [2026-11-07] 7.1 – Versionierung aus der Git-Historie (GitVersion)

**Status:** ✅

**Dateien:**
- `GitVersion.yml` (neu: `workflow: GitHubFlow/v1`, `tag-prefix`, Conventional-Commit-Inkremente, Branch-Strategien für `main`, `feature`, `pull-request`, `unknown`)
- `Directory.Build.props` (neu: `GitVersion.MsBuild` 6.8.2 als `PrivateAssets="all"` für **alle** Projekte, `IncludeSourceRevisionInInformationalVersion=false`, `Deterministic=true`)
- `tests/AvaloniaAgentWorkspace.Tests/AssemblyVersionTests.cs` (neu, 4 Tests)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` ✅ (0 Warnungen)
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release --no-build` ✅ 392/392 (388 + 4 neue)
- Alle drei Assemblies tragen identisch `0.1.0.0` / `0.1.0-54+Branch.main.Sha.71f980a…` (geprüft über `obj/gitversion.json` je Projekt).
- Die Tests sichern: Informationsversion ist gültiges SemVer, ist **nicht** der SDK-Default `1.0.0` (sonst wäre eine kaputte Konfiguration unbemerkt), `AssemblyVersion` stimmt mit dem Major.Minor.Patch der Informationsversion überein und Core- und Test-Assembly teilen dieselbe Version.

**Entscheidungen:**
- **GitVersion 6 statt manueller Versionierung:** Version entsteht aus Commits + Tags, damit ab Task 7.3/7.4 (`vpk pack`, Release-Workflow) keine Versionsnummer im Repo gepflegt werden muss.
- **`workflow: GitHubFlow/v1`:** ein langlebiger Branch (`main`) + kurzlebige Feature-/PR-Branches passen exakt zu diesem Repo.
- **Kein `mode` mehr:** GitVersion 6 hat den `mode`-Begriff abgeschafft; ehemaliges `ContinuousDeployment` ergibt sich hier daraus, dass `main` ein **leeres** Pre-Release-Label hat und die Commit-Anzahl in die Pre-Release-Nummer fließt (`0.1.0-<n>`) → jeder Build ist eindeutig und streng aufsteigend, aber ohne Label-Rauschen.
- **`Directory.Build.props` statt drei csproj-Änderungen:** eine Stelle für alle Projekte, damit Core, App und Tests zwangsläufig dieselbe Version tragen (per Test abgesichert).
- **Conventional Commits steuern das Inkrement:** `BREAKING CHANGE`/`!` → Major, `feat:` → Minor, `fix:`/`perf:`/`refactor:` → Patch. Wirkt ab dem ersten echten Tag (Version-Source); bis dahin bleibt die Basis 0.1.0.
- **Kein `next-version`** – siehe Gotcha.

**Gotchas:**
- **`next-version` ist in GitVersion 6.8.2 defekt:** jeder Wert (`0.1.0`, `'1.2.3'`) bricht den Build mit `Failed to parse <wert> into a Semantic Version` in der Strict-Format-Stufe (`MSB3073` beim Aufruf von `gitversion.dll`) – unabhängig von Anführungszeichen. Ohne den Schlüssel greift die eingebaute Basis 0.1.0. Basisversion daher über **Tags** steuern, nicht über `next-version`.
- **Variablen-Änderung erfordert keinen Clean:** Inkrement/Strategie-Änderungen greifen beim nächsten Build; die Cache-Datei liegt unter `.git/gitversion_cache/` (außerhalb des Worktrees, kein `.gitignore`-Eintrag nötig).
- **Nichtssagende Version ohne Tag:** Solange kein Tag existiert, ist `VersionSourceSemVer` = `0.0.0` und `VersionSourceIncrement` = `None` → Commit-Message-Inkremente bleiben folgenlos. Erst der erste Tag (7.4) aktiviert sie.
- **CI braucht die volle Historie:** `actions/checkout` mit flachem Klon liefert keine Commits/Tags → im Workflow (7.2) `fetch-depth: 0` setzen, sonst weicht die CI-Version von der lokalen ab.
- **Fehlerbild untypisch:** GitVersion schreibt `INFO`/`WARN`-Zeilen mitten in die Build-Ausgabe; ein Konfigurationsfehler erscheint als `MSB3073` („Der Befehl … wurde mit dem Code 1 beendet"), nicht als Compilerfehler.
- **Fremder Datei-Lock:** Ein verwaister `testhost`-Prozess hält `…Tests.dll` → `MSB3026/MSB3027` (Retry-Warnungen). Vor dem Messen eines „warnungsfreien" Builds `Get-Process testhost | Stop-Process -Force`.

---

### [2026-11-07] 5.3 – Markdown-Darstellung mit Syntax-Highlighting

**Status:** ✅

**Dateien:**
- `src/Core/Markdown/{MarkdownBlock,MarkdownInline,MarkdownParser}.cs` (neu: UI-freies Block-/Inline-Modell + Markdig-Mapping)
- `src/Core/Markdown/{SyntaxTokenKind,SyntaxHighlightSpan,SyntaxHighlighter}.cs` (neu: ColorCode-basiertes Highlighting)
- `src/App/Controls/MarkdownView.cs` (neu: Code-only-Control, baut den visuellen Baum aus dem Modell)
- `src/App/Views/ChatView.axaml` (`controls:MarkdownView` für Assistenten-Antworten, `SelectableTextBlock` nur noch für Nutzer-Nachrichten)
- `src/App/ViewModels/ChatMessageItemViewModel.cs` (`IsAssistant`)
- `src/Core/AvaloniaAgentWorkspace.Core.csproj` (`Markdig` 1.6.0, `ColorCode.Core` 2.0.15)
- `tests/AvaloniaAgentWorkspace.Tests/{MarkdownParserTests,SyntaxHighlighterTests}.cs` (neu, 26 Tests)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` ✅ (0 Warnungen)
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release --no-build` ✅ 388/388
- Neue Tests decken Überschriften, Absätze mit Inline-Formatierung (strong/emphasis/strikethrough/code/link), harten Zeilenumbruch, Fenced- und eingerückte Codeblöcke, Listen (verschachtelt und nummeriert), Zitate, Trennlinien, Tabellen (Ausrichtungen, Zeilen-Auffüllung) sowie die Highlighting-Garantie (Span-Texte ergeben exakt das Original) ab.

**Entscheidungen:**
- **Markdig 1.6.0 statt eigenem Parser** (Vorgabe des Nutzers): Der handgeschriebene Parser (~700 Zeilen) wurde gelöscht; `MarkdownParser` ist jetzt eine dünne Mapping-Schicht von Markdig-AST auf `MarkdownBlock`/`MarkdownInline`. Die öffentliche API blieb gleich, dadurch blieb der Renderer frei von Markdig-Typen.
- **ColorCode.Core 2.0.15** für Syntax-Highlighting statt eigener Tokenizer – liefert Scope-basierte Spans für ~20 Sprachen; Alias-Tabelle (`cs`, `js`, `ts`, `xaml`, …) mappt Markdown-Sprachlabels auf ColorCode-IDs.
- UI-freies Modell in Core, Rendering ausschließlich in `MarkdownView` (kein Logic im Code-Behind, keine XAML-Datei nötig, da der Baum im Code entsteht).
- Codeblöcke bleiben theme-neutral: nur 1px-Rahmen, kein Hintergrund – es gibt keine verifizierten Theme-Brush-Keys im Projekt.

**Gotchas:**
- Im Namespace `AvaloniaAgentWorkspace.Core.Markdown` löst `Markdown.Parse` auf den **Namespace** auf → immer `Markdig.Markdown.Parse(...)` schreiben.
- Der Typ heißt `AutolinkInline` (kleines `l`), nicht `AutoLinkInline`.
- `ScopeName`-Member sind `static readonly`-Felder, keine `const` → nicht als `case`-Muster verwendbar; deshalb Dictionary mit Indexer-Initialisierung.
- `InlineCollection` (`TextBlock.Inlines`, `Span.Inlines`) ist nullable → Helfer mit `InlineCollection?`-Parameter und Null-Guard, sonst CS8604/CS8602.
- Ein `Control`-Rückgabetyp verhindert `TextAlignment`/`FontWeight` → `BuildTextBlock` liefert bewusst `SelectableTextBlock`.
- Token-Farben sind Mid-Tone-Hex-Literale (Lesbarkeit auf hell und dunkel), da keine verifizierten Theme-Brushes existieren; `FontFamily="Consolas,Menlo,monospace"` ist das etablierte Muster (vgl. `PromptBuilderView`).

---

### [2026-11-07] 6.8 – Chat bleibt gesperrt, solange der konfigurierte Dienst nicht antwortet

**Status:** ✅

**Dateien:**
- `src/Core/Models/LlmConnectionResult.cs` (neu: `LlmConnectionFailureKind`, Ergebnis inkl. geprüftem Endpunkt)
- `src/Core/Interfaces/ILlmConnectionProbe.cs` (neu: Vertrag, wirft bei nicht erreichbarem Endpunkt nicht)
- `src/Core/Services/LlmConnectionProbe.cs` (neu: `GET {endpoint}/models`, 6 s Deadline, Klassifikation)
- `src/Core/Models/LlmAvailabilityChangedEventArgs.cs`, `src/Core/Interfaces/ILlmAvailabilityService.cs`, `src/Core/Services/LlmAvailabilityService.cs` (neu: Zustand + Ereignis)
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (Registrierung als Singleton)
- `src/App/App.axaml.cs` (Start der Prüfung, ohne den Start zu blockieren)
- `src/App/ViewModels/ChatViewModel.cs` (Bannerzustand, `CanSend` gesperrt, `RetryConnectionCommand`)
- `src/App/Views/ChatView.axaml` (Banner mit Wiederholen-Button, Eingabe deaktiviert)
- `src/Core/Localization/Lang/{de,en}.json` (`Chat.ServiceUnavailable.*`, `Chat.RetryConnection`)
- `tests/AvaloniaAgentWorkspace.Tests/LlmConnectionProbeTests.cs`, `LlmAvailabilityServiceTests.cs` (neu: 22 Tests)

**Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx -c Release` fehler- und warnungsfrei; `dotnet test … -c Release --no-build` 362/362 grün.

**Entscheidungen:**
- Geprüft wird `GET {endpoint}/models` statt eines Chat-Pings: antwortet ohne Tokenkosten und ohne Modell-Ladezeit. `ISemanticKernelService.TestConnectionAsync` bleibt der teure Volltest in den Einstellungen.
- Der Chat wird nur gesperrt, wenn eine Prüfung **fehlgeschlagen** ist (`IsAvailable` ist bis zum ersten Ergebnis `true`) – ein unbekannter Zustand darf ein funktionierendes Setup nicht aussperren.
- Die Prüfung läuft nicht im ViewModel-Konstruktor (Projektregel: kein Netzwerk im ctor), sondern wird in `OnFrameworkInitializationCompleted` gestartet und über `ILlmAvailabilityService.AvailabilityChanged` in die UI gespiegelt.
- `LlmConnectionResult` trägt den geprüften Endpunkt selbst, damit die Meldung ihn nennen kann, ohne dass `ChatViewModel` zusätzlich `IAppSettingsService` benötigt.

**Gotchas:**
- `IsChecking` wird **vor** dem Auslösen von `AvailabilityChanged` zurückgesetzt; sonst bliebe der Wiederholen-Button nach dem ersten Lauf dauerhaft deaktiviert.
- Parallele Prüfungen (Start + Wiederholen) werden über `SemaphoreSlim` serialisiert; der Zustand liegt hinter einem `Lock`.
- Der eigene `HttpClient` läuft mit `Timeout.InfiniteTimeSpan` – die Deadline kommt ausschließlich aus dem verlinkten `CancellationTokenSource`, sonst überlagern sich zwei Timeouts.
- Abbruch durch den Aufrufer (App-Shutdown) wird geschluckt und lässt den Zustand unverändert; nur die Probe-Deadline erzeugt `Timeout`.
- `src/App` nutzt explizite Usings – neue Dateien dort brauchen `System`, `System.Linq`, `System.Threading.Tasks` selbst.

> **Hinweis zu `plan.md`:** Die Diagnose-Logik aus **MP.7** (401/403/404/Timeout/Nicht-erreichbar unterscheidbar, lokalisiert, getestet) ist damit vorhanden. MP.7 bleibt offen, weil seine Abhängigkeiten MP.3/MP.6 fehlen; der Task schrumpft auf die Einbindung in die Provider-Settings-UI.

---

### [2026-11-07] 6.7 – Marketplace: Suche per Enter und Begrenzung auf das Ökosystem

**Status:** ✅

**Dateien:**
- `src/Core/Plugins/Marketplace/PluginPackageRelevance.cs` (neu: Tags/Id/Beschreibung prüfen, Suchbegriffe auflösen)
- `src/Core/Plugins/Marketplace/DynamicPluginLoader.cs` (`SearchAsync` filtert, `CollectMatchesAsync` blättert nach, `Map` liest `metadata.Tags`)
- `src/Core/Models/NuGetPluginPackage.cs` (`Tags`)
- `src/Core/Interfaces/INuGetPluginLoader.cs` (Doku der Suchsemantik)
- `src/App/Views/PluginMarketplaceView.axaml` (`KeyBinding Gesture="Enter"`)
- `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json` (`Marketplace.Description`, `.SearchHint`, `.Empty`, `.NoResults`)
- `tests/AvaloniaAgentWorkspace.Tests/PluginPackageRelevanceTests.cs` (neu, 21 Tests)

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Warnungen, 0 Fehler
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release --no-build` → 340/340 grün (319 + 21 neue)

**Entscheidungen:**
- **Filter im Loader, nicht im ViewModel.** `INuGetPluginLoader.SearchAsync` liefert nur noch Ökosystem-Pakete; damit gilt die Einschränkung für jeden Aufrufer und die View bleibt frei von Filterlogik.
- **Normalisierter Vergleich statt Tag-Liste.** `PluginPackageRelevance.Normalize` behält nur ASCII-Buchstaben/-Ziffern und kleinschreibt, sodass `semantic-kernel`, `SemanticKernel` und `semantic_kernel` auf denselben Marker `semantickernel` fallen; ebenso `agentic-framework` → `agenticframework`. Eine Aufzählung aller Schreibweisen wäre nicht wartbar.
- **Relevanzkriterien:** ein Tag enthält `semantickernel` oder `agenticframework` · die Paket-Id enthält einen der Marker · die Beschreibung enthält `semantickernel`. Bewusst **nicht** die Beschreibung für `agenticframework` – das würde beliebige Pakete einsammeln, die den Begriff nur erwähnen.
- **Leere Suche sucht die Marker selbst** (`BrowsingQueries` = `semantickernel`, `agentic-framework`) statt die beliebtesten Pakete des gesamten Feeds zu zeigen.
- **Nachblättern statt einer Seite:** Der Filter verwirft Treffer, deshalb liest `CollectMatchesAsync` bis zu 4 Seiten à mindestens 20 Treffer je Suchbegriff und bricht ab, sobald `take` erreicht ist oder eine Seite leer bleibt.
- **Enter löst den vorhandenen `SearchCommand` aus** (`TextBox.KeyBindings`), kein zweiter Pfad und keine Code-Behind-Logik; dasselbe Muster nutzt `ChatView`.

**Gotchas:**
- `IPackageSearchMetadata.Tags` **existiert** in `NuGet.Protocol` 7.9.0 (liefert einen leerzeichengetrennten String) – die XML-Doku listet die Eigenschaft nicht, der Release-Build beweist sie.
- Die Tags werden auf Leerzeichen, Komma **und** Semikolon getrennt, weil Feeds unterschiedlich joinen; `SplitTags` entfernt leere Einträge, sonst entstehen Tags, die nie matchen.
- Dedupliziert wird über `HashSet<string>(StringComparer.OrdinalIgnoreCase)` auf der Paket-Id: zwei Suchbegriffe (leere Suche) liefern sonst dasselbe Paket zweimal.
- Ein `KeyBinding` auf einem `TextBox` funktioniert nur, solange der Befehl auch im DataContext liegt – mit `x:DataType`/kompilierten Bindings muss der Befehl bindbar sein (`SearchCommand` ist generiert).
- `sk` **ist kein** Marker: `sk-plugin` fällt korrekt heraus. Wer Kurzformen will, muss den Tag exakt führen.

### [2026-11-07] 6.4 – Plugins zur Laufzeit aktivieren, deaktivieren und deinstallieren

**Status:** ✅

**Dateien:**
- `src/App/ViewModels/InstalledPluginItemViewModel.cs`
- `src/App/ViewModels/PluginManagerViewModel.cs`
- `src/App/Views/PluginManagerView.axaml`
- `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json`

**Verifikation:**
- `dotnet build AvaloniaAgentWorkspace.slnx -c Release` → 0 Warnungen, 0 Fehler
- `dotnet test AvaloniaAgentWorkspace.slnx -c Release` → 319/319 grün (inkl. `LocalizationTests`-Parität de/en)

**Entscheidungen:**
- Der Loader ist die einzige Wahrheitsquelle: `InstalledPluginItemViewModel` liest den Aktiv-Zustand aus `INuGetPluginLoader.LoadedPlugins` (`IsLoaded()`), statt ihn separat zu führen.
- Item-VMs abonnieren `LoadedPluginsChanged` **nicht** selbst — die Seite abonniert einmalig und ruft `RefreshState()` auf jedem Eintrag; damit entsteht kein Leak beim Neuaufbau der Liste.
- Der „Aktivieren“-Befehl ruft `LoadAsync` direkt auf (installiert und aktiviert), der „Deaktivieren“-Befehl `UnloadAsync`. Fehlt die Freigabe, meldet sich `PluginPermissionDeniedException` und die Zeile zeigt einen Hinweis statt eines Consent-Panels.
- Deinstallation erfordert eine Inline-Bestätigung (kein Dialog-Service im Projekt): `RequestUninstall` → `ShowUninstallConfirm` → `ConfirmUninstall`/`CancelUninstall`.
- `UninstallAsync` lädt zuerst und löscht dann vom Datenträger; die erteilten Berechtigungen bleiben erhalten.
- Der Aktiv-Zustand wird in der Kopfzeile des Eintrags als `ActivationText` (Aktiv/Inaktiv) angezeigt, Aktionen sind bei laufender Operation über `CanToggle`/`CanUninstall` gesperrt.

**Gotchas:**
- `PluginPermissionDeniedException` erbt von `InvalidOperationException` — der spezifische `catch` muss vor `catch (Exception)` stehen.
- Nach `UninstallAsync` muss die Liste neu aufgebaut und die registrierten Plugins neu geladen werden; das erledigt `PackageRemoved` → `ReloadInstalledPackages()` + `ReloadRegisteredPlugins()` + erneutes Inspizieren.
- Nach `LoadAsync`/`UnloadAsync` feuert `LoadedPluginsChanged`; ohne `RefreshActivationState()` bliebe die Zeile auf dem alten Aktiv-Text stehen.
- Fehlertexte dürfen nicht als Literal im Code stehen: `PluginManager.ActivationNeedsApproval`, `PluginManager.ActionFailed`, `PluginManager.UninstallFailed` liegen in beiden Katalogen.

### [2026-11-07] 6.2 – Install-Button im Marketplace (One-Click-Install)

**Status:** ✅

- **Dateien:**
  - App: `src/App/ViewModels/MarketplacePackageItemViewModel.cs` (Install-Status, Consent, Commands), `src/App/ViewModels/PluginMarketplaceViewModel.cs` (`IPluginPermissionService` injiziert, an die Items durchgereicht), `src/App/Views/PluginMarketplaceView.axaml` (Install-Button je Treffer, Consent-Panel, Fehlertext)
  - Katalog: `src/Core/Localization/Lang/{de,en}.json` (7 neue `Marketplace.*`-Schlüssel)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Warnungen / 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` → **319/319 grün** · manuell: Sichtprüfung des Klicks „Installieren“ offen (braucht echtes NuGet-Paket)
- **Entscheidungen:**
  - **Erst laden, dann fragen.** Der Button ruft direkt `INuGetPluginLoader.LoadAsync(id, version)` – dieser Pfad installiert **und** aktiviert. Die Rechte werden nicht vorab separat gelesen (`GetRequiredPermissionsAsync` würde ein zweites Komponieren bedeuten); stattdessen liefert eine `PluginPermissionDeniedException` die geforderten Rechte bereits mit.
  - **Inline-Consent statt Dialog.** Es gibt keinen Dialog-Service in der App (gleiche Lücke wie bei 3.9). Die Nachfrage erscheint deshalb im Treffer selbst: Text mit den benötigten Rechten plus „Freigeben und installieren“ / „Abbrechen“.
  - **Freigabe dann Wiederholung:** Zustimmen ruft `IPluginPermissionService.Grant(id, required)` und danach erneut `LoadAsync`; das Paket ist zu diesem Zeitpunkt schon entpackt, der zweite Aufruf aktiviert es ohne erneuten Download.
  - **Zustand je Treffer statt globalem Busy-Flag:** Jeder Treffer hat eigenes `IsInstalling`/`IsActive`, damit parallele Installationen und die übrige Suche nicht blockieren. `IsActive` wird beim Aufbau aus `INuGetPluginLoader.LoadedPlugins` gelesen – ein bereits aktives Paket zeigt „Aktiv“ statt eines Buttons.
  - **Rechte-Namen wiederverwendet:** Die Anzeige nutzt `PluginPermissions.Split` und die vorhandenen Schlüssel `PluginManager.Permission.*`; keine doppelten Übersetzungen für dieselben Flags.
- **Gotchas:**
  - `LoadAsync` wirft `InvalidOperationException`/„already loaded“, wenn das Paket bereits geladen ist – der `IsActive`-Vorabcheck (case-insensitive Vergleich auf `PackageId`) verhindert den Aufruf, `CanInstall` bleibt dabei `false`.
  - `PluginPermissionDeniedException` erbt von `InvalidOperationException`: der `catch` muss **vor** dem allgemeinen `catch (Exception)` stehen, sonst landet die Einwilligung im Fehlertext.
  - Der Consent-Text beschreibt `denied.Required` (nicht `Missing`), damit der Nutzer sieht, was das Paket **insgesamt** verlangt; `Grant` deckt genau diese Menge ab.
  - `IsInstalling`/`IsActive` sind keine `[ObservableProperty]`-Felder, sondern Properties mit `RefreshInstallState()`-Benachrichtigung – so werden `InstallLabel`, `CanInstall`, `ShowConsent` und beide `CanExecute`-Zustände in einem Zug aktuell.

### [2026-11-07] 6.1 – Plugin-Marketplace mit NuGet-Suche

**Status:** ✅

- **Dateien:**
  - App: `src/App/ViewModels/PluginMarketplaceViewModel.cs` (neu), `src/App/ViewModels/MarketplacePackageItemViewModel.cs` (neu), `src/App/Views/PluginMarketplaceView.axaml` + `.axaml.cs` (neu), `src/App/ViewModels/MainViewModel.cs`, `src/App/Views/MainWindow.axaml`, `src/App/App.axaml.cs`
  - Entfernt: `src/App/ViewModels/PlaceholderViewModel.cs`, `src/App/Views/PlaceholderView.axaml`, `src/App/Views/PlaceholderView.axaml.cs`
  - Katalog: `src/Core/Localization/Lang/{de,en}.json` (14 neue `Marketplace.*`-Schlüssel, `Placeholder.Body` entfernt)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Warnungen / 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` → **319/319 grün** · manuell: Sichtprüfung der Marketplace-Seite offen
- **Entscheidungen:**
  - **Kein Netzwerkaufruf im Konstruktor.** Der Marketplace startet offline und zeigt eine Einladung zur Suche; eine leer abgeschickte Suche listet die beliebtesten Pakete (Seitengröße 25).
  - **Neueste Suche gewinnt.** Jede Suche tauscht ihr `CancellationTokenSource` per `Interlocked.Exchange` und bricht die vorherige ab, ohne sie zu entsorgen; `IsBusy` räumt nur die jeweils aktuelle Suche ab. Kein `Task.Delay`/Polling, kein Flackern bei schnellem Tippen.
  - **Item-ViewModel statt Model-Bindung:** `MarketplacePackageItemViewModel` hält Formatierung (Downloads mit `CurrentCulture`, Veröffentlichungsdatum als `d`, „von {Authors}“) und rechnet bei `CultureChanged` neu – die View bleibt bindungsfrei von Formatlogik.
  - **`PlaceholderViewModel`/`PlaceholderView` gelöscht**, nachdem der letzte Nutzer (Marketplace) ersetzt war; der `ILocalizationService`-Parameter in `MainViewModel` fiel damit weg.
- **Gotchas:**
  - `CancellationTokenSource.Dispose()` nach `Cancel()` weglassen: ein noch laufendes `await` kann sonst auf einem entsorgten Token laufen (`ObjectDisposedException`).
  - Drei Zustände brauchen drei Flags – `ShowEmptyState` / `ShowNoResults` / `HasResults`; nur `!HasResults` zeigt nach einer erfolglosen Suche weiter den Suchhinweis. Beide Zusatzflags um `!HasError` einschränken, damit kein Hinweis neben der Fehlermeldung steht.
  - `PleasantSystemRedBrush`/`PleasantSystemOrangeBrush` existieren nicht verifiziert → Fehler fett ohne `Foreground`, Prerelease-Badge mit Hex-Literal `#33808080`. Ein falscher Ressourcenname fällt erst zur Laufzeit auf.
  - `LocalizationTests` prüft de/en-Parität: neue Schlüssel **immer** in beiden Katalogen; `Marketplace.ResultCount`/`SearchFailed`/`Version`/`Authors` benutzen `{0}`-Platzhalter über `Get(key, args)`.

### [2026-11-07] 3.9 – Plugin-Berechtigungen & Einwilligung vor der Aktivierung

**Status:** ✅

- **Dateien:**
  - Core-Verträge: `src/Core/Plugins/Contracts/PluginPermission.cs`, `IPluginPermissions.cs`
  - Core-Sicherheit: `src/Core/Plugins/Security/{PluginPermissions,PluginPermissionDeniedException}.cs`, `src/Core/Interfaces/IPluginPermissionService.cs`, `src/Core/Services/PluginPermissionService.cs`
  - Ladepfad: `src/Core/Plugins/Marketplace/DynamicPluginLoader.cs`, `src/Core/Plugins/Composition/ComposedPlugin.cs`, `src/Core/Interfaces/INuGetPluginLoader.cs`, `src/Core/Services/NullNuGetPluginLoader.cs`, `src/Core/Models/LoadedNuGetPlugin.cs`
  - Settings/DI: `src/Core/Settings/AppSettings.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`
  - App: `src/App/ViewModels/InstalledPluginItemViewModel.cs` (neu), `PluginManagerViewModel.cs`, `Views/PluginManagerView.axaml`
  - Katalog: `src/Core/Localization/Lang/{de,en}.json`
  - Tests: `tests/AvaloniaAgentWorkspace.Tests/{DynamicPluginLoaderTests,PluginPermissionServiceTests,NullNuGetPluginLoaderTests}.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Warnungen / 0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` → **319/319 grün** · manuell: Sichtprüfung der Seite Plugin-Verwaltung offen
- **Entscheidungen:**
  - **Einwilligungsmodell, keine OS-Sandbox.** `PluginPermission` (`[Flags]`: `None`/`FileSystem`/`Network`/`System`/`All`) dokumentiert das ausdrücklich: Plugins laufen im App-Prozess, die Freigabe ist Zustimmung, keine Abschottung. Eine echte Sandbox wäre ein eigener Prozess je Plugin – bewusst nicht Teil dieses Tasks.
  - **Opt-in statt Opt-out, aber nicht blockierend für harmlose Pakete:** Ein Paket, das nichts deklariert (oder `IPluginPermissions` nicht implementiert), braucht keine Freigabe.
  - **Sperre zwischen Komponieren und Registrieren:** `DynamicPluginLoader.LoadAsync` prüft die Freigabe direkt nach `Compose` und **vor** Kernel-/UI-Registrierung; bei Ablehnung `composition.Dispose()` und `PluginPermissionDeniedException` (mit `Required`/`Granted`/`Missing`) – ein nicht freigegebenes Plugin hinterlässt so weder Kernel-Funktionen noch Navigationsseiten.
  - **Rechte-Aggregation fail-safe:** `ComposedPlugin` bildet die Union aller Beiträge; wirft ein Beitrag beim Lesen, gilt `PluginPermission.All` – im Zweifel mehr Rechte anzeigen als zu wenig.
  - **Persistenz nur für Freigaben:** `AppSettings.PluginPermissions` hält ausschließlich erteilte Rechte (Schlüssel kleingeschrieben). `Grant(id, None)` schreibt nichts und feuert kein Ereignis.
  - **UI-Ersatz für einen Dialog:** Es gibt (noch) keinen Dialog-Service in der App-Schicht, deshalb listet die Plugin-Verwaltung installierte Pakete mit „Rechte prüfen/Freigeben/Widerrufen“. Die Anforderung „Nutzer sieht Rechte vor dem Aktivieren“ ist damit erfüllt; ein modaler Dialog beim Aktivieren bleibt Marketplace (6.1/6.2).
- **Gotchas:**
  - `Enum.IsDefined` kennt nur **benannte** Member → `"FileSystem, Network"` (kombinierter Flags-Wert) wird abgelehnt. Validierung stattdessen über die Bits: `(parsed & ~PluginPermission.All) == PluginPermission.None`.
  - Die statische Hilfe `PluginPermissions` heißt fast wie das Enum `PluginPermission` → in Bereichen, in denen beide vorkommen, das Enum voll qualifizieren.
  - `AppSettings` serialisiert `Dictionary<string,string>`; `OrdinalIgnoreCase` überlebt System.Text.Json nicht → Paket-IDs vor dem Speichern/Lesen selbst normalisieren (`Trim().ToLowerInvariant()`).
  - Ein korrupter gespeicherter Wert darf nicht als Freigabe gelten: `Parse` fällt auf `None` zurück.
  - Rechte **vor** der Aktivierung anzeigen heißt: `GetRequiredPermissionsAsync` komponiert, liest und entsorgt (`finally { composition.Dispose(); }`) – und liefert bei bereits geladenem Paket die aktive Komposition, statt neu zu laden.

### [2026-11-07] 3.8 – Plugin entladen (`Unload()` inkl. Kernel-Abmeldung)

**Status:** ✅

**Dateien**
- `src/Core/Interfaces/ISemanticKernelService.cs` — neuer Vertrag `UnregisterPlugin(string pluginName)`
- `src/Core/Services/SemanticKernelService.cs` — `UnregisterPlugin` entfernt aus `_plugins` **und** aus dem gebauten Kernel; `RegisterPlugin` räumt einen gleichnamigen Kernel-Eintrag vorher weg; Helfer `RemoveKernelPlugin`
- `src/Core/Models/LoadedNuGetPlugin.cs` — `PluginNames` (alle Kernel-Namen) statt eines einzelnen settbaren `PluginName`; `PluginName` bleibt als berechnete Eigenschaft; neu `UiPluginIds`
- `src/Core/Plugins/Marketplace/DynamicPluginLoader.cs` — `UnloadAsync` (Abmelden, Seiten entfernen, Komposition entsorgen), `UninstallAsync` (erst entladen, dann **alle** installierten Versionen löschen), Helfer `TakeLoaded`, Klassen-Doku aktualisiert
- `tests/AvaloniaAgentWorkspace.Tests/DynamicPluginLoaderTests.cs` — 8 neue Tests, `FakePackageManager` um `installedPackages` und `UninstalledVersions` erweitert, `UiContributor` als UI-Testdouble
- `tests/AvaloniaAgentWorkspace.Tests/PromptVariableResolverTests.cs` — `FakeKernelService` implementiert `UnregisterPlugin`

**Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → erfolgreich, 0 Warnungen · `dotnet test` → **278/278 grün** · manuell: offen (braucht ein installiertes Plugin-Paket)

**Entscheidungen**
- **`UnregisterPlugin` gehört in den Kernel-Service, nicht in den Loader.** Der Kernel ist die einzige Stelle, die weiß, welche Namen registriert sind; der Loader kennt nur die Namen, die er beim Laden vergeben hat.
- **`PluginNames` statt `PluginName`.** Ein Paket kann mehrere `IAgentPlugin`-Exports enthalten und bekommt für jeden einen eigenen Kernel-Namen; ohne die vollständige Liste bliebe beim Entladen etwas im Kernel zurück. `PluginName` bleibt als berechnete Eigenschaft (erster Eintrag) erhalten, damit Anzeige und bestehende Tests unverändert funktionieren.
- **`UiPluginIds` wird beim Laden mitgeschrieben.** `IPluginUiRegistry.Unregister` schlüsselt auf `IUiPlugin.Id`, nicht auf die Paket-Id — ohne die gesammelten Ids ließen sich die Navigationsseiten nicht wieder entfernen.
- **`UninstallAsync` löscht alle Versionen.** `IPluginPackageManager.UninstallAsync` kennt nur `(packageId, version)`; ein Paket kann aber mehrfach installiert sein, also wird über `GetInstalledPackages()` iteriert.
- **`UninstallAsync` entlädt zuerst.** Solange eine `ComposedPlugin`-Instanz lebt, hält ihr collectible ALC die Dateien gesperrt; Löschen vor dem Entladen würde unter Windows scheitern.
- **Entladen löscht keine Dateien.** `UnloadAsync` ist der „Deaktivieren“-Pfad, `UninstallAsync` der „Entfernen“-Pfad; ein Test sichert ab, dass `Unload` den Paketmanager nicht anfasst.
- **Der Duplikat-Fehler in `RegisterPlugin` ist mitbehoben.** Bisher rief es `kernel.Plugins.AddFromObject(plugin, name)` ohne vorheriges Entfernen; ein Neuladen nach dem Entladen wäre mit `ArgumentException` gescheitert.

**Gotchas**
- **`KernelPluginCollection` hat kein `Remove(string)`.** Entfernt wird per Instanz: `TryGetPlugin(name, out var existing)` und dann `Remove(existing)`. Beides ist in SK 1.82.0 vorhanden (per Reflection gegen die Assembly verifiziert).
- **Entsorgt wird außerhalb von `_sync`.** `composition.Dispose()` fährt MEF-Container und ALC herunter; das darf keinen parallelen Ladevorgang blockieren — dieselbe Regel wie in `DisposeAsync`.
- **`UnloadAsync` ist absichtlich nicht `async`.** Es gibt nichts zu awaiten; `Task.FromResult` vermeidet CS1998.
- **`TakeLoaded` gibt `null` statt zu werfen.** Ein zweites Entladen desselben Pakets ist kein Fehler, sondern meldet `false`; Zustand und Komposition werden in **einem** Schritt aus beiden Sammlungen entfernt, damit sie nicht auseinanderlaufen.
- **Die gesammelten `PluginNames`/`UiPluginIds` müssen vor dem Registrieren feststehen.** Sie werden aus der Komposition gelesen, bevor die Beiträge registriert werden — nach einem Registrierungsfehler ist die Komposition bereits entsorgt.

**Folgetasks:** 6.4 (Enable/Disable/Uninstall in der UI), 3.9 (Rechteanzeige vor Aktivierung)

### [2026-11-07] 3.7 – UI-Beiträge einbinden (`IUiPlugin` → Navigation + View-Auflösung)

**Status:** ✅

**Dateien**
- `src/Core/Plugins/Ui/IPluginUiRegistry.cs`, `PluginUiRegistry.cs`, `PluginPage.cs` — Entkopplung zwischen Loader und Shell: der Loader registriert Beiträge, die Shell baut daraus Navigationseinträge
- `src/Core/Plugins/Marketplace/DynamicPluginLoader.cs` — `LoadAsync` registriert die `IUiPlugin`-Beiträge der Komposition, `DisposeAsync` leert die Registry
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` — `IPluginUiRegistry` als Singleton
- `src/App/ViewModels/MainViewModel.cs` — `PluginPages`-Snapshot + `PluginPagesChanged`
- `src/App/Views/MainWindow.axaml.cs` — baut `NavigationViewItem`s aus den Seiten, `Dispatcher.UIThread.Post` für Hintergrund-Ladevorgänge
- `src/App/PluginViewFactory.cs` — löst View per `ViewLocator.ResolveViewType` auf und setzt `DataContext`
- `src/App/PluginIconResolver.cs` — `IconKey` → `MaterialIcons`-Geometrie (Reflection, Fallback `PuzzleOutline`)
- `tests/AvaloniaAgentWorkspace.Tests/PluginUiRegistryTests.cs` — 12 neue Tests
- `tests/AvaloniaAgentWorkspace.Tests/DynamicPluginLoaderTests.cs` — `CreateLoader` um die Registry erweitert

**Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → erfolgreich, 0 Warnungen · `dotnet test` → **270/270 grün** · manuell: offen (braucht ein installiertes UI-Plugin)

**Entscheidungen**
- **Registry statt direkter Kopplung.** `DynamicPluginLoader` (Core) kennt kein Avalonia; er publiziert `PluginPage`s, die Shell abonniert `PagesChanged`. Damit bleibt Core UI-frei (Architekturentscheidung aus Phase 3).
- **ViewModel-Typ statt Instanz im Beitrag.** `PluginPage` trägt `ViewModelType` und eine optionale `ViewModelFactory`; die Shell entscheidet, wann sie instanziiert — ein Plugin allokiert keine Seiten, die niemand öffnet.
- **`PluginViewFactory` umgeht den `ViewLocator` bewusst.** Plugin-ViewModels erben nicht von `ViewModelBase` der App, deshalb löst `ViewLocator` sie per `ResolveViewType` innerhalb der Plugin-Assembly auf, statt über den DataTemplate-Match.
- **Navigationseinträge werden inkrementell gehalten** (`Dictionary<string, NavigationViewItem>`): ein erneutes Laden aktualisiert Titel, statt Einträge zu duplizieren; verschwundene Plugins fliegen raus.
- **Icon per Reflection.** `MaterialIcons` ist eine statische Klasse mit hunderten Geometrien; die Zuordnung erfolgt über den Mitgliedsnamen (`IconKey`) mit Fallback auf `PuzzleOutline`.
- **Kaputtes Plugin bricht die Shell nicht.** `PluginViewFactory.TryCreate` fängt jede Ausnahme und liefert `null`; der Eintrag erscheint dann einfach nicht.

**Gotchas**
- **Einträge gehören dem UI-Thread.** Ein Ladepfad endet im Hintergrund; `PagesChanged` feuert dort. Ohne `Dispatcher.UIThread.Post` wirft das Hinzufügen zum `Items`-Collection.
- **`NavigationView.Items` ist keine `ObservableCollection` für diesen Zweck.** Die Einträge werden im Code-behind verwaltet, nicht per Binding — deshalb kein `ItemsSource`.
- **`NavigationViewItem.Icon` erwartet eine `Geometry`**, obwohl die XML-Doku nur von „icon geometry value“ spricht; der Typ ist `Avalonia.Media.Geometry`.
- **Test-Fake braucht die Registry.** `DynamicPluginLoader` hat einen zusätzlichen Konstruktorparameter; `CreateLoader` in den Tests muss ihn mitgeben, sonst bricht der Build mit CS7036.

**Folgetasks:** 3.8 (`Unload()` — Registry-Einträge müssen beim Entladen mit verschwinden), 3.9 (Rechteanzeige vor Aktivierung)

### [2026-11-07] 3.6 – Agent-Fähigkeiten registrieren (`IAgentPlugin` → SK-Kernel)

**Status:** ✅

**Dateien**
- `src/Core/Plugins/Marketplace/DynamicPluginLoader.cs` — `LoadAsync` installiert das Paket, komponiert es und registriert die `[KernelFunction]`s; Kompositionen werden bis zum Entladen gehalten
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` — `INuGetPluginLoader` per Factory registriert (Loader braucht Paketmanager, Komposition, Kernel und Logger)
- `src/Core/AvaloniaAgentWorkspace.Core.csproj` — `InternalsVisibleTo("AvaloniaAgentWorkspace.Tests")` für direkte `ComposedPlugin`-Konstruktion in Tests
- `tests/AvaloniaAgentWorkspace.Tests/DynamicPluginLoaderTests.cs` — 9 neue Tests (Registrierung, Zustand, doppeltes Laden, Namenskollisionen, fehlende Funktionen, echte Komposition, Dispose)

**Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → erfolgreich, 0 Warnungen · `dotnet test` → **258/258 grün**

**Entscheidungen**
- **`LoadAsync` ruft `IPluginPackageManager.InstallAsync` auf, statt einen Pfad zu erwarten.** Der Vertrag von `INuGetPluginLoader` verlangt Installieren auf Platte; das Zustandsmodell `LoadedNuGetPlugin` braucht `InstallDirectory` und `AssemblyPath`.
- **`ComposedPlugin` bleibt im Feld `_compositions` erhalten.** Komposition und Zustand sind getrennte Sammlungen: `_loaded` ist das, was die UI zeigt, `_compositions` hält Container **und** collectible ALC bis zum Entladen am Leben. Ohne diese Referenz würde der GC das ALC einsammeln und MEF-Instanzen wären tot.
- **`IReadOnlyList<LoadedNuGetPlugin>`-Snapshot statt Live-Liste.** `lock (_sync) { return [.. _loaded]; }` verhindert, dass die UI eine Liste liest, während sie verändert wird.
- **Eindeutige Plugin-Namen per Suffix, nicht per Ausnahme.** Zwei Plugins mit demselben `Id` in verschiedenen Paketen würden sich im Kernel überschreiben; `CreatePluginName` hängt `_2`, `_3` … an, weil `[KernelFunction]`-Namen nur Buchstaben, Ziffern und Unterstriche erlauben (`ToName` ersetzt alles andere).
- **Fehlende `[KernelFunction]`s im *einzelnen* Plugin überspringen, im *gesamten* Paket nicht.** Ein reines UI-Plugin, das zusätzlich `IAgentPlugin` implementiert, darf das Laden nicht verhindern; findet sich im ganzen Paket nichts Registrierbares, ist das ein Fehler (`InvalidOperationException`), weil `FunctionNames` sonst leer bliebe.
- **`catch`-Filter `KernelException or ArgumentException`.** `KernelPluginFactory.CreateFromObject` wirft `ArgumentException` (nicht `KernelException`), wenn die Instanz keine `[KernelFunction]`-Methoden hat — erst der Testlauf hat das gezeigt.
- **Kein `UnregisterPlugin` in diesem Task.** `SemanticKernelService` kann Plugins nur ersetzen; Abmelden gehört zu 3.8 (`Unload`). <br>⚠️ *Überholt durch 3.8:* `UnregisterPlugin` existiert inzwischen und wird von `DynamicPluginLoader.UnloadAsync` genutzt.

**Gotchas**
- **Alles nach `Compose` muss in einem `try/catch` mit `composition.Dispose()` stehen.** Sonst bleibt bei einem Registrierungsfehler ein geladenes ALC samt MEF-Container zurück und die Abhängigkeiten des Plugins bleiben gesperrt — der Test `LoadAsync_PluginWithoutKernelFunction_ThrowsAndReleasesComposition` sichert das ab.
- **`AssemblyPath` kommt aus `ComposedPlugin.AssemblyPaths[0]`, nicht aus dem Paketmodell.** Ein Paket kann mehrere Assemblies enthalten; nur die erste ist der Anker für die Anzeige. Ist die Liste leer, fällt der Loader auf `functions.GetType().Assembly.Location` zurück.
- **`internal ComposedPlugin`-Konstruktor erfordert `InternalsVisibleTo`.** Tests komponieren direkt, um Plugin-Formen abzudecken, die keine kompilierte Test-Assembly ausdrücken kann (fehlende Kernel-Funktionen, doppelte Ids).
- **Die echte Komposition braucht ein existierendes Verzeichnis.** `PluginCompositionService` wirft `DirectoryNotFoundException`, wenn `InstallDirectory` fehlt — der Test-Fake muss deshalb `AppContext.BaseDirectory` überschreiben können.
- **`DisposeAsync` ist absichtlich nicht `async`.** Es gibt nichts zu awaiten; es werden nur Container und ALC entsorgt (`ValueTask.CompletedTask`).

### [2026-11-07] 3.5 – MEF-Komposition in collectiblem `AssemblyLoadContext`

**Status:** ✅

**Dateien**
- `src/Core/AvaloniaAgentWorkspace.Core.csproj` — neues Paket `System.ComponentModel.Composition` 10.0.14
- `src/Core/Plugins/Composition/HostSharedAssemblies.cs` — Allow-List der Assemblies, die das Host-Assembly teilt
- `src/Core/Plugins/Composition/PluginLoadContext.cs` — collectible ALC mit Probe-Map pro Plugin-Verzeichnis
- `src/Core/Plugins/Composition/ComposedPlugin.cs` — komponiertes Plugin, `Dispose()` entlädt Container + ALC
- `src/Core/Interfaces/IPluginCompositionService.cs` — Vertrag `Compose(InstalledPluginPackage)`
- `src/Core/Plugins/Composition/PluginCompositionService.cs` — MEF-Komposition über `AggregateCatalog`
- `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` — `IPluginCompositionService` als Singleton registriert
- `tests/AvaloniaAgentWorkspace.Tests/PluginCompositionTests.cs` — 12 Tests (Sharing-Regeln, Komposition, Isolierung, Fehlerpfade)

**Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → erfolgreich, 0 Warnungen · `dotnet test` → **250/250 grün**

**Entscheidungen**
- **MEF1 (`System.ComponentModel.Composition` 10.0.14) statt MEF2 (`System.Composition`).** MEF2 bietet kein `DirectoryCatalog`; MEF1 liefert `CompositionContainer`, `AggregateCatalog`, `DirectoryCatalog` und `ExportFactory` in einem Paket. Neues NuGet-Paket, weil ohne MEF keine `[Export]`-Komposition möglich ist (Begründung nach W-Regel für neue Pakete).
- **`AssemblyCatalog` pro geladener Datei statt `DirectoryCatalog`.** Die zu ladenden Assemblies sind bereits durch `IPluginPackageManager` bekannt; explizite Kataloge vermeiden, dass versehentlich Fremd-DLLs komponiert werden.
- **`Compose` ist synchron.** MEF-Komposition ist CPU-gebunden und ohne I/O; asynchron hinzuzufügen würde nur `ValueTask`-Overhead erzeugen. Der Aufrufer (3.6) bleibt asynchron.
- **`DynamicPluginLoader.LoadAsync` wird hier bewusst noch nicht verdrahtet.** Sein Vertrag verlangt das Registrieren von `[KernelFunction]`s und das Füllen von `FunctionNames` — das ist Task 3.6. Ein frühes Verdrahten hätte die Loader-Tests zweimal umgeschrieben.
- **Deduplizierung nach `GetType()`.** MEF instanziiert eine Klasse mit mehreren `[Export]`-Attributen einmal **pro Kontrakt**. Ohne Dedupe stünde ein Plugin doppelt in `Plugins`.
- **`HostSharedAssemblies` ist eine Präfix-Allow-List.** Assembly-Identität muss zwischen Host und Plugin übereinstimmen, sonst ist `IAgentWorkspacePlugin` des Plugins ein anderer Typ als der des Hosts. Ein Plugin, das die Kontrakte selbst mitbringt, ist damit stillschweigend kein Plugin mehr.

**Gotchas**
- MEF-Kontraktidentität ist der **vollständige Typname des Kontrakts**. Ein Plugin, das nur `IAgentWorkspacePlugin` exportiert, ist über `GetExports<IAgentPlugin>()` **nicht** erreichbar → Fähigkeiten immer per `is`/`OfType<T>` auf der Instanz prüfen, nicht über den Kontrakt.
- `ArgumentException.ThrowIfNullOrWhiteSpace(pluginDirectory)` muss in `CreateName` stehen: der Basis-Konstruktor `AssemblyLoadContext(string, bool)` läuft **vor** dem Konstruktor-Rumpf, ein Guard dort käme zu spät.
- NuGet-Abhängigkeiten eines Plugin-Pakets werden von `IPluginPackageManager` **nicht** mit restauriert. Plugins müssen self-contained sein oder ausschließlich Host-geteilte Assemblies nutzen.
- Hat ein Plugin `[Import]`s, müssen die Host-Services **vor** `Compose` im Container vorhanden sein — der `CompositionContainer` wird pro Plugin neu aufgebaut, nicht geteilt.
- `ComposedPlugin.Dispose()` ist idempotent (`IsUnloaded`); das ALC-Feld bleibt nach `Unload()` gesetzt, damit `LoadContext` weiter beobachtbar ist.

### [2026-11-07] 3.3 – Download & Extraktion von Plugin-Paketen
- **Status:** ✅
- **Dateien:** `src/Core/Models/InstalledPluginPackage.cs` (neu – installierte Version: `PackageId`, `Version`, `InstallDirectory`, `AssemblyPaths`), `src/Core/Interfaces/IPluginPackageManager.cs` (neu – Vertrag für Installieren, Deinstallieren, Abfragen und die Pfadregel), `src/Core/Plugins/Marketplace/PluginPackageManager.cs` (neu – Download über `FindPackageByIdResource`, Extraktion in ein Staging-Verzeichnis), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (`IPluginPackageManager` registriert), `tests/AvaloniaAgentWorkspace.Tests/PluginPackageManagerTests.cs` (neu, 28 Tests), `plan.md`, `.github/skills/avalonia-agent-workspace/SKILL.md`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Warnungen, 0 Fehler; `dotnet test AvaloniaAgentWorkspace.slnx` → 225/225 grün (197 + 28 neu). Die Tests laufen **ohne Netzwerk** (Pfadregel, Temp-Verzeichnisse), der NuGet-Feed wird nie berührt.
- **Entscheidungen:**
  - **Eigener Service statt Erweiterung von `DynamicPluginLoader`:** Der Loader besitzt Suche und (später) Komposition; Download/Extraktion/Deinstallation ist eine eigene Verantwortung mit eigenem Zustand (Dateien auf Platte). 3.5 und 6.4 hängen damit von einem kleinen, testbaren Vertrag ab statt von einem wachsenden Alleskönner.
  - **Die Pfadregel ist eine reine Methode** (`GetInstallDirectory`) – ohne Dateisystem- oder Netzzugriff prüfbar. Genau das fordert das Akzeptanzkriterium „Pfadregel testbar“, und es hält die Ordnerkonvention an einer Stelle (`{plugins}/{id}/{version}`, alles kleingeschrieben).
  - **Atomare Installation über ein Staging-Verzeichnis:** Erst `{version}.staging-{guid}` befüllen, dann `Directory.Move` auf den Zielpfad. Ein abgebrochener Download hinterlässt so nie ein Verzeichnis, das später fälschlich als installiert gilt.
  - **`IsInstalled` verlangt mindestens eine DLL**, nicht nur das Verzeichnis – ein leeres oder halb extrahiertes Verzeichnis gilt bewusst nicht als Installation.
  - **`UninstallAsync` gehört schon hierher**, obwohl der Task-Text nur Download/Extraktion nennt: es teilt sich dieselbe Ordnerregel und hätte sonst in 3.8/6.4 gedoppelt werden müssen. Das leere Paketverzeichnis wird mitgelöscht, solange keine andere Version mehr darin liegt.
  - **`NuGetVersion.TryParse` vor jedem I/O:** eine ungültige Version scheitert als `ArgumentException`, bevor irgendetwas angelegt oder heruntergeladen wird.
  - **`ToFolderName` als Schutz gegen Pfad-Traversal:** `..`, `Path.GetInvalidFileNameChars()` und leere Werte werden abgewiesen, damit ein Paketname nie aus dem Plugin-Verzeichnis ausbrechen kann.
- **Gotchas:**
  - Ein `.nupkg` ist ein **ZIP** → `ZipFile.ExtractToDirectory(..., overwriteFiles: true)` extrahiert direkt; die heruntergeladene Datei wird danach gelöscht und liegt nicht im Zielverzeichnis.
  - `FindPackageByIdResource.CopyNupkgToStreamAsync` **wirft nicht**, wenn das Paket fehlt, sondern liefert `false` → ohne Prüfung würde ein leeres Verzeichnis als „installiert“ durchgehen.
  - `NuGet.Common.NullLogger.Instance` **voll qualifizieren** – `using NuGet.Common` bringt `ILogger` in den Scope und kollidiert mit `Microsoft.Extensions.Logging.ILogger`.
  - Das Ablegen des Kommentarblocks über der Registrierung in `CoreServiceCollectionExtensions.cs` hat einmal die Zeile `services.TryAddSingleton<INuGetPluginLoader, ...>` mit dem neuen Code verschmolzen – beim Einfügen auf die Zeilengrenze achten, sonst CS1002/CS1513.

### [2026-11-07] 3.4 – MEF-Kontrakte (`IAgentWorkspacePlugin`, `IAgentPlugin`, `IUiPlugin`)
- **Status:** ✅
- **Dateien:** `src/Core/Plugins/Contracts/IAgentWorkspacePlugin.cs` (neu – Basisvertrag: `Id`, `Name`, `Version`, `Author`, `Description`), `src/Core/Plugins/Contracts/IAgentPlugin.cs` (neu – Agent-Fähigkeiten via `AgentFunctions`), `src/Core/Plugins/Contracts/IUiPlugin.cs` (neu – UI-Beiträge via `Views`), `src/Core/Plugins/Contracts/PluginViewContribution.cs` (neu – ein Navigationsbeitrag), `tests/AvaloniaAgentWorkspace.Tests/PluginContractTests.cs` (neu, 17 Tests), `plan.md`, `.github/skills/avalonia-agent-workspace/SKILL.md`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Warnungen, 0 Fehler; `dotnet test AvaloniaAgentWorkspace.slnx` → 197/197 grün (180 + 17 neu).
- **Entscheidungen:**
  - **Reine Interfaces, kein MEF-Attribut in Core** – die Kontrakte sind MEF-Verträge durch ihren Typ, `[Export]` gehört in das Plugin. Das Paket `System.ComponentModel.Composition` kommt erst mit 3.5 (Komposition), damit Core keine Abhängigkeit ohne Nutzen trägt.
  - `IAgentPlugin.AgentFunctions` liefert **`object`** statt `KernelPlugin`: das Plugin markiert seine Methoden nur mit `[KernelFunction]` und bleibt frei von SK-Plumbing; der Host baut daraus das `KernelPlugin`.
  - `IUiPlugin.Views` liefert **ViewModel-`Type`** – der `ViewLocator` der App löst daraus die View auf, Core bleibt Avalonia-frei.
  - `PluginViewContribution` liegt **in `Contracts/`**, nicht in `Models/`: es ist reiner Vertragsbestandteil (wird nie serialisiert/persistiert) und wird nur von `IUiPlugin` referenziert.
  - `NavigationKey` + `ViewModelType` sind **Konstruktor-Parameter** mit Guard – eine Contribution ohne diese Werte lässt sich gar nicht erst erzeugen; `Title`, `IconKey`, `Description`, `SortOrder` bleiben optionale Setter.
- **Gotchas:**
  - `ArgumentException.ThrowIfNullOrWhiteSpace(null)` wirft **`ArgumentNullException`** (Unterklasse), nicht `ArgumentException` → `Assert.Throws<ArgumentException>` schlägt exakt fehl, solange der Test nicht Fall für Fall trennt. Deshalb zwei getrennte Tests (null vs. leer/whitespace).
  - Assembly-Präfix `"Avalonia"` trifft **auch `AvaloniaAgentWorkspace.*`** → der UI-Freiheits-Test prüft exakt `Avalonia` oder `Avalonia.*`, sonst meldet er eigene Typen fälschlich als Avalonia-Referenz.

### [2026-11-07] 3.2 – NuGet-v3-Suche im `DynamicPluginLoader`
- **Status:** ✅
- **Dateien:** `src/Core/Plugins/Marketplace/DynamicPluginLoader.cs` (neu – `INuGetPluginLoader`-Implementierung mit Paket- und Versionssuche über NuGet v3), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (Default jetzt `DynamicPluginLoader`), `src/Core/AvaloniaAgentWorkspace.Core.csproj` (`NuGet.Protocol` 7.9.0), `tests/AvaloniaAgentWorkspace.Tests/DynamicPluginLoaderTests.cs` (neu, 21 Tests), `plan.md` (Phase 3 auf MEF umgestellt), `.github/skills/avalonia-agent-workspace/SKILL.md` (Plugin-Architektur korrigiert)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Warnungen, 0 Fehler; `dotnet test AvaloniaAgentWorkspace.slnx` → 180/180 grün (159 + 21 neu).
- **Neues NuGet-Paket:** `NuGet.Protocol` 7.9.0 – **Begründung:** einzige offizielle, von Microsoft gepflegte Client-Bibliothek für NuGet v3 (`PackageSearchResource`, `FindPackageByIdResource`); eine Eigenimplementierung des v3-Protokolls wäre unverhältnismäßig. Version 2026-08-11 veröffentlicht und gegen `net9.0` gebaut.
- **Entscheidungen:**
  - **Ordner/Namespace `Plugins/Marketplace`** statt `Plugins/NuGet`: ein Namespace-Segment `NuGet` würde im eigenen Scope den Bezeichner `NuGet.*` verdecken und `NuGet.Protocol` unauflösbar machen (CS0234).
  - `LoadAsync`/`UninstallAsync` sind jetzt schon echte Teil-Implementierungen: `LoadAsync` wirft nach Argumentprüfung `NotSupportedException` (Download + MEF-Komposition fehlen noch), `Unload`/`Uninstall` liefern `false` – so bleibt 6.1 (Marktplatz-Suche) unabhängig von 3.3–3.8 nutzbar.
  - Netzwerkfehler werden geloggt und als leere Trefferliste beantwortet; **`OperationCanceledException` wird durchgereicht**, damit `CancellationToken` korrekt wirkt.
  - `LoadedPluginsChanged` mit expliziten Accessoren (`add { } remove { }`) – verhindert CS0067, solange noch nichts geladen wird.
- **Gotchas:**
  - `SourceRepository.GetResourceAsync<T>()` liefert **nullable** (`T?`) → ohne Null-Prüfung CS8602 (zwei Warnungen).
  - `NuGet.Common.ILogger` kollidiert mit `Microsoft.Extensions.Logging.ILogger` → `using NuGet.Common` weglassen und `NuGet.Common.NullLogger.Instance` voll qualifizieren.
  - Eine leere Suche (`take: 0`) kehrt vor jedem Feed-Aufruf zurück – dadurch bleiben die Tests **offline-fähig** (keine Netzabhängigkeit in der Suite).

### [2026-11-07] 3.1 – `INuGetPluginLoader`
- **Status:** ✅
- **Dateien:** `src/Core/Interfaces/INuGetPluginLoader.cs` (neu – Vertrag für Suche, Versionen, Laden, Entladen, Deinstallieren), `src/Core/Models/NuGetPluginPackage.cs` (neu – Suchtreffer), `src/Core/Models/LoadedNuGetPlugin.cs` (neu – Laufzeitzustand eines geladenen Plugins), `src/Core/Services/NullNuGetPluginLoader.cs` (neu – Headless-Fallback), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (`TryAddSingleton<INuGetPluginLoader, NullNuGetPluginLoader>`), `tests/AvaloniaAgentWorkspace.Tests/NullNuGetPluginLoaderTests.cs` (neu, 20 Tests)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (159/159 grün, davon 20 neu)
- **Entscheidungen:**
  - **Ein Interface für den ganzen Lebenszyklus:** Der Task verlangt „search/load/unload contract“, und die Folge-Tasks 3.2–3.6 implementieren genau diese Stufen. Ein Aufteilen in `INuGetSearchService` und `IPluginHost` hätte einen gemeinsamen Zustand (`LoadedPlugins`) über zwei Verträge verteilt.
  - **`UnloadAsync` ≠ `UninstallAsync`:** Entladen gibt nur Speicher frei und lässt die Dateien liegen (Weg für „Plugin deaktivieren“), Deinstallieren entlädt und löscht zusätzlich das Verzeichnis. Task 6.4 braucht beide Wege; ein einzelnes `Remove` hätte die UI gezwungen, den Unterschied zu erraten.
  - **Eigene Modelle statt `PluginMetadata`:** `PluginMetadata` beschreibt Herkunft und Anzeige, `LoadedNuGetPlugin` beschreibt Laufzeit (`PluginName`, `InstallDirectory`, `AssemblyPath`, `FunctionNames`). `PluginMetadata.PackageId` zu erfinden hätte den quellenunabhängigen DTO mit NuGet-Belangen belastet.
  - **`LoadedPluginsChanged`-Ereignis statt Polling:** Passt zum bestehenden Muster (`AgentsChanged`, `CultureChanged`) und erlaubt Marktplatz- und Manager-Ansicht, ohne erneutes Suchen zu aktualisieren.
  - **`NullNuGetPluginLoader` über `TryAddSingleton`:** Der Vertrag ist damit ab 3.1 auflösbar (Task 6.1 hängt nur an 3.1), der echte Loader aus 3.2 ersetzt ihn per `AddSingleton`-Überschreibung – dieselbe Konvention wie bei `IClipboardReader` und `IFilePickerService`.
  - **Kein `NuGet.Protocol` in 3.1:** Das Paket kommt mit dem echten Loader (3.2); ein Paket ohne Implementierung hätte die Begründungspflicht im Repo unnötig früh ausgelöst.
- **Gotchas:**
  - **`event` im Null-Objekt braucht explizite Accessoren:** Ein ungenutztes Feld-Ereignis erzeugt `CS0067`; `add { } remove { }` hält den Build warnungsfrei, ohne `#pragma warning disable` zu missbrauchen.
  - **`ArgumentOutOfRangeException` bei `skip`/`take`:** Beide Werte werden auch im Null-Loader geprüft, damit vertragsbrechende Aufrufer schon dort rot werden und nicht erst gegen den echten Loader.
  - **`PluginsDirectory` ist im Null-Loader leer:** Ein geratener Pfad hätte in der UI einen Ordner suggeriert, in den nie etwas geschrieben wird.
  - **`IAsyncDisposable` am Interface, nicht nur an der Implementierung:** Der echte Loader hält `AssemblyLoadContext`-Instanzen; die Freigabe beim Herunterfahren muss über den Vertrag erreichbar sein.

### [2026-11-07] 6.6 – Settings: Datenverzeichnis wählbar
- **Status:** ✅
- **Dateien:** `src/Core/Settings/AppSettingsPaths.cs` (neu – gemeinsame Auflösung des effektiven Datenverzeichnisses), `src/Core/Interfaces/IFilePickerService.cs` (`PickFolderAsync`), `src/Core/Services/NullFilePickerService.cs`, `src/App/Services/AvaloniaFilePickerService.cs` (Ordner-Dialog über `OpenFolderPickerAsync`), `src/App/ViewModels/SettingsViewModel.cs` (`DataDirectory` + `Browse…`/`Standard verwenden`), `src/App/Views/SettingsView.axaml` (Abschnitt mit Eingabe, Buttons, effektivem Pfad und Hinweis), `src/Core/Services/JsonAgentConfigStore.cs` + `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs` (nutzen den gemeinsamen Resolver), `src/Core/Localization/Lang/{de,en}.json` (`Settings.DataDirectoryHint`, `Settings.Browse`, `Settings.Reset`), `tests/AvaloniaAgentWorkspace.Tests/AppSettingsPathsTests.cs` (neu, 6 Tests)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (139/139 grün, davon 6 neu)
- **Entscheidungen:**
  - **Nur der fehlende Teil wurde umgesetzt:** Sprache, Theme, Akzent und LLM-Endpunkt waren bereits an die Persistenz gebunden; offen war allein das Datenverzeichnis. Der Task wurde deshalb nicht neu gebaut, sondern ergänzt.
  - **`AppSettingsPaths.ResolveDataDirectory` statt zwei Kopien der Regel:** Store und Plugins hatten die Fallback-Logik dupliziert. Eine statische Hilfe im Core macht die Regel testbar (Unit-Tests ohne UI) und garantiert, dass Settings-Seite und Ablage denselben Ordner zeigen.
  - **Leeres Feld = Standardverzeichnis:** `DataDirectory` bleibt `null`, wenn das Feld geleert wird. Ein explizit gesetzter Standardpfad würde die Nutzerentscheidung „Standard“ von „nie gewählt“ unterscheidbar machen, ohne einen Vorteil zu bieten.
  - **Wirkt ohne Neustart, aber nur für künftige Schreibvorgänge:** `ResolveDirectory()` wird bei jedem Zugriff neu ausgewertet, deshalb landen weitere Speicherungen im neuen Ordner. Bereits geladene Daten bleiben im Speicher – der Hinweistext sagt das bewusst, statt einen Neustart zu verlangen.
  - **Ordner-Dialog über `IFilePickerService`:** Datei-Dialoge gehören nicht ins ViewModel; die Erweiterung des bestehenden Interfaces hält den Core UI-frei und den `NullFilePickerService` als Headless-Fallback gültig.
- **Gotchas:**
  - **`TextBox` hat in Avalonia 12 `PlaceholderText`, nicht `Watermark`:** `Watermark` ist ein `[Obsolete]`-Alias; die Warnung hätte den Build vergiftet.
  - **`IStorageProvider.TryGetFolderFromPathAsync` wirft bei unbrauchbaren Pfaden:** Der Startordner wird deshalb nur bei `Directory.Exists` übergeben und der Aufruf fängt `UriFormatException`/`ArgumentException` – ein kaputter gespeicherter Pfad darf den Dialog nicht verhindern.
  - **`TryGetFolderAsync` ist `async`:** `SuggestedStartLocation` ist eine Property des Options-Objekts, kein `await`-fähiger Ausdruck – der Ordner muss vor dem Öffnen des Dialogs ermittelt werden.
  - **Relativer Pfad in der Datei:** `AppSettingsPaths` macht ihn per `Path.GetFullPath` absolut; sonst hinge der Ablageort am Arbeitsverzeichnis des Prozesses.

### [2026-11-07] 5.5 – Agent-Switcher im Chat
- **Status:** ✅
- **Dateien:** `src/Core/Interfaces/IAgentConfigStore.cs`, `src/Core/Services/JsonAgentConfigStore.cs`, `src/Core/Interfaces/ISemanticKernelService.cs`, `src/Core/Services/SemanticKernelService.cs`, `src/App/ViewModels/ChatViewModel.cs`, `src/App/Views/ChatView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/AgentConfigStoreTests.cs`, `tests/AvaloniaAgentWorkspace.Tests/PromptVariableResolverTests.cs`, `tests/AvaloniaAgentWorkspace.Tests/BuiltInPluginTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen) · `dotnet test` ✅ (133/133, davon 2 neu)
- **Entscheidungen:**
  - Der Agent wird **pro Anfrage** in `ISemanticKernelService.SendAsync`/`StreamAsync` übergeben, nicht in den Kernel eingebaut: ein `Kernel`-Neuaufbau pro Wechsel wäre teuer und würde die Werkzeug-Registrierung jedes Mal wiederholen. `OpenAIPromptExecutionSettings.ModelId` erlaubt den Modellwechsel ohne Kernel-Neubau.
  - **Teilweise gefüllte Agenten bleiben benutzbar:** leeres `Model` behält das global konfigurierte Modell, `MaxTokens <= 0` behält den globalen Grenzwert, `Temperature` fällt auf den globalen Wert zurück. Ein halb ausgefüllter Agent darf keine kaputte Anfrage erzeugen.
  - Der **System-Prompt des Agenten** wird nur vorangestellt, wenn der Verlauf nicht bereits eine System-Nachricht enthält – ein explizit mitgegebener System-Prompt hat Vorrang.
  - Die **Plugin-Auswahl** filtert über `FunctionChoiceBehavior.Auto(functions, autoInvoke: true)` mit den Funktionen der aktivierten Plugins. Ohne Agent oder ohne aktivierte Plugins bleibt alles verfügbar (`FunctionChoiceBehavior.Auto`) – ein Agent ohne Plugins wäre sonst stillschweigend funktionslos.
  - `IAgentConfigStore.AgentsChanged` ist der **einzige** Aktualisierungspfad der Liste: der Chat lädt beim Erzeugen und bei jedem Ereignis neu, statt zu pollen. Der `JsonAgentConfigStore` löst es erst **nach** erfolgreichem Schreiben aus, sodass die Liste nie einen Zustand zeigt, der nicht auf der Platte steht.
  - Die aktuelle Auswahl wird beim Neuladen über die `Id` **beibehalten** (`_isReloadingAgents` unterdrückt die Statusmeldung dafür) – ein Speichern im Agent-Editor darf den Chat nicht auf den ersten Agenten zurücksetzen.
  - Der Wechsel wird über `Chat.AgentSwitched` gemeldet: er gilt nur für die **nächste** Nachricht, bereits gesendete Nachrichten behalten ihre Konfiguration.
- **Gotchas:**
  - `IAgentConfigStore` ist ein Singleton, `ChatViewModel` ebenfalls – das Ereignis darf **keine** starke Referenz auf kurzlebige Objekte halten. Der Handler wird deshalb als Feld (`_agentsChangedHandler`) gehalten, genau wie beim `CultureChanged`-Muster.
  - Ohne Agenten zeigt die Kopfzeile den Hinweis `Chat.NoAgents` statt eines leeren `ComboBox`; die Sichtbarkeit läuft über `HasAgents` und die inverse Bindung `{Binding !HasAgents}` (funktioniert nur mit Reflection-Bindings, nicht mit kompilierten).
  - `ComboBox.ItemTemplate` braucht `x:DataType="models:AgentConfig"` und den `models`-Namespace im Wurzelelement – sonst bleibt die Vorlage leer.
  - `FunctionChoiceBehavior.Auto` erwartet `IEnumerable<KernelFunction>`; `KernelPlugin` ist über seinen Enumerator direkt als Funktionen-Quelle nutzbar. Ein `HashSet` mit `StringComparer.OrdinalIgnoreCase` vergleicht die Plugin-Namen tolerant gegen die Konfiguration.
  - `GC.GetTotalMemory(false)` kann **0** liefern, solange der Heap leer ist: der Test `SystemInfoPlugin_GetMemoryInfo_ReturnsPositiveValues` hielt deshalb ein 1-MB-Puffer-Objekt mit `GC.KeepAlive` am Leben (vorher sporadisch rot).
  - `ChatViewModel` bekam einen dritten Konstruktorparameter; die DI-Registrierung `AddSingleton<ChatViewModel>()` bleibt unverändert, weil `IAgentConfigStore` bereits in Core registriert ist.

### [2026-11-07] 4.8 – Agent-Karten exportieren und importieren
- **Status:** ✅
- **Dateien:** `src/Core/Models/AgentCardFormat.cs` (neu), `AgentCardPluginReference.cs` (neu), `AgentCardManifest.cs` (neu), `AgentCardImportResult.cs` (neu), `src/Core/Interfaces/IAgentCardService.cs` (neu), `IFilePickerService.cs` (neu), `src/Core/Services/AgentCardService.cs` (neu), `NullFilePickerService.cs` (neu), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/Services/AvaloniaFilePickerService.cs` (neu), `src/App/App.axaml.cs`, `src/App/ViewModels/AgentEditorViewModel.cs`, `src/App/Views/AgentEditorView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/AgentCardServiceTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen) · `dotnet test` ✅ (131/131, davon 15 neu)
- **Entscheidungen:**
  - **Ein Dienst, zwei Formate:** `IAgentCardService.Import` entscheidet über die Dateiendung (`.json` → Karte, `.zip` → Paket). Eine separate Methode pro Richtung hätte die UI gezwungen, das Format vorab zu kennen.
  - Karte und Paket nutzen **dasselbe** `AgentConfigSerializer`-Dokument wie der Store – eine Karte ist damit genau das, was auch in `agents.json` steht, und kann künftige Felder ohne Formatwechsel transportieren.
  - Das Paket enthält `agents.json` **und** `manifest.json` (Version, Quelle, Export-Zeitpunkt, referenzierte Plugins). Das Manifest ist optional beim Import: fehlt es, wird die Agentendatei trotzdem gelesen.
  - Plugin-Verweise sind **namensbasiert** (`AgentCardPluginReference`), weil Plugins einkompiliert sind – ein Pfad oder eine Datei wäre nicht übertragbar. `IsBuiltIn` unterscheidet mitgelieferte von selbst bereitgestellten Plugins über `BuiltInPlugins.KnownNames`.
  - Unbekannte Plugins sind **kein Fehler**: `AgentCardImportResult.UnknownPlugins` meldet sie, die Agenten werden trotzdem importiert. Ein Abbruch würde den Nutzer zwingen, den Import erst zu reparieren.
  - **ID-Kollisionen** beim Import werden aufgelöst: eine bereits vorhandene `Id` bekommt eine neue GUID, damit eine geteilte Karte keinen fremden lokalen Agenten überschreibt.
  - `IFilePickerService` liegt im Core (ohne Avalonia-Typen), damit das ViewModel testbar bleibt; `NullFilePickerService` ist der headless-Fallback, `AvaloniaFilePickerService` die echte Implementierung über den `StorageProvider` des Hauptfensters.
  - Dateiendungen und Suchmuster sind **Konstanten auf dem Interface** (`CardPattern`, `PackagePattern`), damit die App-Schicht keinen Verweis auf `Core.Services` braucht.
  - Export schreibt auch hier über `.tmp` + `File.Move(..., overwrite: true)` – eine überschriebene Karte kann nicht halbfertig zurückbleiben.
- **Gotchas:**
  - `AgentItemViewModel.Id` ist `init`-only: bei einer ID-Kollision muss die `Id` am **`AgentConfig`** geändert werden, bevor `FromModel` läuft – nachträglich lässt sie sich am ViewModel nicht mehr setzen.
  - Nach dem Import darf nicht pro Element persistiert werden: der Import setzt `_isLoading`, fügt alle Agenten ein und ruft `Persist()` **einmal** auf. Ein `CollectionChanged`-Abo pro Element hätte sonst N Schreibvorgänge ausgelöst.
  - `CardPattern` ist `*.json` – die Dateiauswahl muss für den Import **beide** Muster anbieten (`CardPattern`, `PackagePattern`), sonst sind ZIP-Pakete im Dialog unsichtbar.
  - Im Code-Behind-losen MVVM-Muster werden die Dialoge über `IFilePickerService` geöffnet; der Dienst ermittelt das Fenster über `IClassicDesktopStyleApplicationLifetime.MainWindow?.StorageProvider` und gibt `null` zurück, wenn keiner verfügbar ist (z. B. im Designer).
  - `App.axaml.cs` registriert den Picker **nach** `AddCoreServices()`; da Core `TryAddSingleton` nutzt und `GetRequiredService` die letzte Registrierung gewinnt, greift die App-Implementierung. Reihenfolge nicht vertauschen.
  - Der Dateinamens-Vorschlag im Speichern-Dialog wird über `Path.GetInvalidFileNameChars()` bereinigt; der Fallback-Name ist lokalisiert (`AgentEditor.CardFileName`), damit kein sichtbarer String als Literal im Code steht.

### [2026-11-07] 4.2 – Agent-Konfigurationen als JSON persistieren
- **Status:** ✅
- **Dateien:** `src/Core/Models/AgentConfigDocument.cs` (neu), `src/Core/Services/AgentConfigSerializer.cs` (neu), `src/Core/Interfaces/IAgentConfigStore.cs` (neu), `src/Core/Services/JsonAgentConfigStore.cs` (neu), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/ViewModels/AgentItemViewModel.cs`, `src/App/ViewModels/AgentEditorViewModel.cs`, `src/App/Views/AgentEditorView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/AgentConfigStoreTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen) · `dotnet test` ✅ (116/116, davon 11 neu)
- **Entscheidungen:**
  - Versioniertes Umschlag-Dokument (`AgentConfigDocument` mit `Version = 1`) statt einer nackten Liste – spätere Migrationen bleiben möglich und 4.8 kann dasselbe Format wiederverwenden.
  - `AgentConfigSerializer` ist eine statische Fassade über festen `JsonSerializerOptions` (**camelCase, `WriteIndented`, `WhenWritingNull`, `PropertyNameCaseInsensitive`**) – die Leserichtung bleibt tolerant, die Schreibrichtung ist stabil und diff-freundlich.
  - **Normalisierung beim Lesen:** fehlende oder `null`-Werte (`Name`, `SystemPrompt`, `Model`, `EnabledPlugins`) werden auf leere Werte gesetzt und eine leere `Id` wird zu einer neuen GUID – die UI muss nie gegen `null` verteidigen.
  - `IAppSettingsService.Current.DataDirectory` wird ab jetzt wirklich ausgewertet (das Feld existierte, hatte aber keine Wirkung); fehlt es, greift `AppSettingsService.DefaultDataDirectory`.
  - `Save` schreibt über eine `.tmp`-Datei plus `File.Move(..., overwrite: true)` – ein Absturz mitten im Schreiben kann die vorhandene `agents.json` nicht zerstören.
  - **No-Op-Unterdrückung:** entspricht das serialisierte JSON dem zuletzt geschriebenen, wird nicht geschrieben. Autosave bei jeder Tasteneingabe erzeugt so keine Schreiblast.
  - `Load` ist fehlertolerant (`IOException`/`JsonException`/`UnauthorizedAccessException` → leere Liste + Log): eine kaputte Datei darf die App nicht am Start hindern.
  - Autosave hängt an `ObservableCollection.CollectionChanged` **und** an `PropertyChanged` jedes Elements (Abo/Abmelden beim Hinzufügen/Entfernen) – kein expliziter Speichern-Button nötig; „Neu laden“ bleibt als manueller Ausweg sichtbar.
- **Gotchas:**
  - Beim Laden wird `_isLoading` gesetzt: `Agents.Clear()`/`Add` lösen sonst sofort einen Speichervorgang aus und würden die Datei mit dem gerade gelesenen Zustand überschreiben (und beim Seeding den Beispiel-Agenten persistieren).
  - Der Beispiel-Agent wird nur erzeugt, wenn die Liste leer **und** `StoreExists == false` ist – sonst käme ein gelöschter Agent nach jedem Neustart zurück.
  - Ein `Reset`-Ereignis von `Agents.Clear()` liefert `OldItems == null`; die alten Element-VMs werden nicht abgemeldet, sind aber ohne Referenz sammelbar – kein Leak, aber beim Abmelden nie auf `e.OldItems!` verlassen.
  - Der No-Op-Test darf nicht `Task.Delay`/Zeitvergleich mit `DateTime.Now` nutzen: Datei-Zeitstempel auf ein Fixdatum setzen und prüfen, dass er unverändert bleibt.
  - Es gibt in `Avalonia.Themes.Fluent` 12.1.5 **keine** verifizierbare Fehler-Pinsel-Ressource → die Fehlerzeile ist fett und umbrechend, aber ohne eigenes `Foreground` gestaltet (kein erfundenes Theme-Resource).

### [2026-11-07] 4.5 – Variablen-Injektion im Prompt Builder
- **Status:** ✅
- **Dateien:** `src/Core/Models/PromptVariableTokens.cs` (neu), `src/Core/Interfaces/IPromptVariableResolver.cs` (neu), `src/Core/Interfaces/IClipboardReader.cs` (neu), `src/Core/Services/PromptVariableResolver.cs` (neu), `src/Core/Services/NullClipboardReader.cs` (neu), `src/App/Services/AvaloniaClipboardReader.cs` (neu), `src/App/ViewModels/PromptBuilderViewModel.cs`, `src/App/Views/PromptBuilderView.axaml`, `src/App/Views/PromptBuilderView.axaml.cs`, `src/App/App.axaml.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/PromptVariableResolverTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen) · `dotnet test` ✅ (105/105, davon 10 neu)
- **Entscheidungen:**
  - Platzhalter-Syntax als Konstanten in `Core.Models.PromptVariableTokens` (`{{snake_case}}`) – technische Syntax, daher **nicht** lokalisiert; `All` speist sowohl den Resolver als auch die Hinweiszeile im UI.
  - `Resolve` ist **synchron** und arbeitet ohne Regex (sequenzielle `string.Replace` mit `OrdinalIgnoreCase`); die asynchrone Clipboard-Lesung passiert vorab in `RefreshAsync` und wird gecacht – so kann die Live-Vorschau synchron bleiben.
  - Unbekannte Platzhalter bleiben stehen, damit Platzhalter aus Prompt-Templates überleben; nur die vier bekannten Tokens werden ersetzt.
  - `{{current_date}}` = ISO 8601 (`yyyy-MM-dd`, `InvariantCulture`, lokale Zeit) – eindeutig für das Modell und unabhängig von der UI-Kultur; injizierbarer `TimeProvider` für Tests.
  - `{{installed_plugins}}` kommt aus `ISemanticKernelService.RegisteredPlugins` (kommagetrennt) – kein neuer Dienst nötig.
  - Clipboard-Zugriff lebt im App-Layer (`AvaloniaClipboardReader`), `Core` registriert per `TryAddSingleton<IClipboardReader, NullClipboardReader>()` → Core-Tests und Nicht-UI-Konsumenten laufen ohne UI; die App-Registrierung gewinnt unabhängig von der Reihenfolge.
  - UI: eigener Abschnitt „Variablen“ mit Hinweiszeile (alle Tokens) und Button „Zwischenablage neu einlesen“; der Button ist nötig, weil der Clipboard-Wert gecacht ist.
- **Gotchas:**
  - **Avalonia 12:** `IClipboard.GetTextAsync()` existiert nicht mehr – Text kommt über die Erweiterungsmethode `ClipboardExtensions.TryGetTextAsync(this IClipboard)` (Namespace `Avalonia.Input.Platform`); Rückgabe ist `string?`.
  - Das Clipboard ist erst nach dem Anzeigen des Fensters erreichbar → `PromptBuilderView.OnLoaded` stößt `RefreshVariablesCommand` an, sonst bliebe `{{clipboard}}` bis zum ersten Klick leer.
  - Schlägt das Lesen fehl (z. B. kein `MainWindow`, Clipboard belegt), wird `_clipboardText` auf leer gesetzt und eine Warnung geloggt – die Vorschau darf daran nicht scheitern.
  - Im Test darf `{{topic}}` **nicht** in einem interpolierten String stehen: `$"{{topic}}"` ergibt `{topic}` – Erwartung per Konkatenation bauen; `DateTimeOffset.UtcDateTime.ToString(...)` braucht `CultureInfo.InvariantCulture` für stabile Erwartungen.

### [2026-11-07] 4.9 – Prompt-Templates im Prompt Builder
- **Status:** ✅
- **Dateien:** `src/Core/Models/PromptBuilderTemplate.cs` (neu), `src/App/ViewModels/PromptBuilderViewModel.cs`, `src/App/Views/PromptBuilderView.axaml`, `src/Core/Localization/Lang/{de,en}.json`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen) · `dotnet test` ✅ (95/95)
- **Entscheidungen:** Fünf Vorlagen (Softwareentwicklung, Technische Dokumentation, Datenanalyse, Übersetzung, Lernen) als `PromptBuilderTemplate`-Records in `Core.Models`; die Werte kommen aus Resource-Keys (`Prompts.Template.<Id>.<Field>`), damit sie der aktiven Kultur folgen · Auswahl per `ComboBox` über dem Formular belegt alle sechs CO-STAR-Felder einmalig vor, danach bleibt jedes Feld frei editierbar · `CultureChanged` baut die Vorlagenliste neu und zieht unveränderte Felder mit
- **Gotchas:** Ohne Gedächtnis der zuletzt angewandten Vorlage würde das Neuerzeugen der Liste (Sprachwechsel) die Nutzereingaben überschreiben – `ApplyTemplate` merkt die Instanz in `_appliedTemplate`, `OnSelectedTemplateChanged` bricht per `ReferenceEquals` ab, und nur `MatchesAppliedTemplate()` entscheidet, ob die Felder beim Sprachwechsel mitgezogen werden · `Reset` muss `SelectedTemplate` **vor** den Feldern leeren, sonst greift die Neu-Anwendung der Vorlage noch einmal

### [2026-11-07] 4.3.1 – Stil, Tonfall und Antwortformat als `AutoCompleteBox`
- **Status:** ✅
- **Dateien:** `src/App/ViewModels/PromptBuilderViewModel.cs`, `src/App/Views/PromptBuilderView.axaml`, `src/Core/Localization/Lang/{de,en}.json`
- **Verifikation:** `dotnet build` ✅ (0 Warnungen) · `dotnet test` ✅ (95 Tests)
- **Entscheidungen:** Die drei Kernfelder sind jetzt `AutoCompleteBox` mit `ItemsSource` an eine `IReadOnlyList<string>` des ViewModels; `MinimumPrefixLength="0"` öffnet die Liste auch bei leerem Feld, `FilterMode="Contains"` filtert culture-abhängig und case-insensitiv, `IsTextCompletionEnabled="True"` ergänzt die Eingabe zur Auswahl · Freitext bleibt erlaubt, das Feld ist also Vorschlag und nicht Auswahlliste · die Listen werden aus Resource-Keys (je Feld sechs bis sieben Werte) aufgebaut und bei `CultureChanged` neu erzeugt
- **Gotchas:** `Watermark` ist in Avalonia 12 nur ein `[Obsolete]`-Alias und leitet an **`PlaceholderText`** weiter – immer `PlaceholderText` verwenden · `TextBox.VerticalScrollBarVisibility` existiert nicht mehr · `CultureChanged` ist schwach verdrahtet, der Handler muss als Feld gehalten werden, sonst stirbt die Neuauflösung der Vorschläge · neue Optionen brauchen Keys in **allen** Sprachdateien, sonst liefert der Indexer den Key selbst und der Key erscheint in der Auswahl

### [2026-11-07] UI.2.3 – Navigationsseiten rendern als View-Instanzen
- **Status:** ✅
- **Problem:** Nach UI.2.2 wurde im Inhaltsbereich statt der Seite der rohe Typname `Avalonia.Controls.Border` angezeigt.
- **Dateien:** `src/App/App.axaml`, `src/App/Views/MainWindow.axaml`, `.github/skills/avalonia-agent-workspace/SKILL.md`
- **Verifikation:** `dotnet build` ✅ (0 Warnungen) · `dotnet test` ✅ (95 Tests)
- **Entscheidungen:** `NavigationViewItem.Content` enthält jetzt direkt die **View-Instanz** (`<views:ChatView DataContext="{Binding ChatPage}" />`) statt des ViewModels; `SelectedContentTemplate` wird nicht mehr gesetzt · die benannte Ressource `PageViewLocator` in `App.axaml` ist entfallen, der implizite `Application.DataTemplates`-Eintrag bleibt
- **Gotchas:** `NavigationView.OnSelectedItemChanged` → `FindContentInHierarchy` reicht `item.Content` **unverändert** an den `PART_SelectedContentPresenter` weiter. Ist dieser Inhalt bereits ein `Control`, baut ein gesetztes `SelectedContentTemplate` (z. B. der `ViewLocator`) daraus per Namenskonvention ein **neues** View ohne `DataContext`; für Framework-Typen wie `Border` greift der `Errors.ViewNotFound`-Fallback – genau dieser Fallback-Text war sichtbar. View-Instanz + `DataContext`-Binding ist der stabile Weg; `SelectedContentTemplate` nur für VM-Inhalte

### [2026-11-07] UI.2.2 – Navigationsinhalt wird angezeigt
- **Status:** ✅
- **Dateien:** `src/App/App.axaml`, `src/App/Views/MainWindow.axaml`, `src/App/Views/MainWindow.axaml.cs`, `src/App/ViewModels/PlaceholderViewModel.cs`, `.github/skills/avalonia-agent-workspace/SKILL.md`
- **Verifikation:** `dotnet build` ✅ (0 Warnungen) · `dotnet test` ✅ (95 Tests) · manuell: offen (Sichtprüfung durch Nutzer)
- **Entscheidungen:** `ViewLocator` zusätzlich als benannte Ressource `PageViewLocator` registriert und in `SelectedContentTemplate` gesetzt, statt sich auf die implizite `Application.DataTemplates`-Suche zu verlassen · `DataContext` wird **vor** `InitializeComponent()` zugewiesen, damit die `Content`-Bindings der Navigationspunkte beim ersten Selektieren bereits einen Wert haben · `PlaceholderViewModel` erbt jetzt von `ViewModelBase`, sonst greift `ViewLocator.Match` nicht
- **Gotchas:** `NavigationView` (ein `TreeView`) selektiert beim Anhängen ans Logical Tree automatisch `Items[0]`; ist `NavigationViewItem.Content` zu dem Zeitpunkt `null`, bricht `ChangeNavigationContent(null)` ab und `SelectedContent` bleibt dauerhaft leer, weil sich die Auswahl danach nie mehr ändert. Sicherheitsnetz: in `OnLoaded` die Auswahl einmal neu setzen (`SelectedItem = null` → zurück), wenn `SelectedContent` noch `null` ist · `SelectedContent` ist eine **read-only** `DirectProperty`, `SelectedContentTemplate` hat keinen Default

### [2026-11-07] 6.3 – `PluginManagerView` + `PluginManagerViewModel`
- **Status:** ✅
- **Dateien:** `src/App/ViewModels/PluginItemViewModel.cs`, `src/App/ViewModels/PluginManagerViewModel.cs`, `src/App/Views/PluginManagerView.axaml`, `src/App/Views/PluginManagerView.axaml.cs`, `src/App/App.axaml.cs`, `src/App/ViewModels/MainViewModel.cs`, `src/Core/Localization/Lang/{de,en}.json`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Warnungen / 0 Fehler; `dotnet test` → 95/95 grün.
- **Entscheidungen:**
  - Nur lesende Ansicht: `PluginManagerViewModel` projiziert `ISemanticKernelService.RegisteredPlugins` in eine sortierte `ObservableCollection<PluginItemViewModel>`. Aktivieren/Deaktivieren bleibt Task 6.4 vorbehalten.
  - Beschreibungen kommen aus dem Katalog über den Konventions-Key `Plugins.{Name}.Description`; so braucht ein neues Plugin nur einen Katalog-Eintrag, keine Code-Änderung.
  - `PluginManager.ActivationHint` sagt offen, dass ein Umschalten zur Laufzeit noch fehlt — statt einen Button anzubieten, der nichts tut (gleiche Haltung wie `PersistenceHint` in 4.1).
  - `RefreshCommand` liest die Plugin-Liste neu ein, damit später dynamisch geladene Plugins ohne Neustart sichtbar werden.
  - `CountText` ist berechnet und wird nach jedem `Reload()` sowie bei Sprachwechsel benachrichtigt.
- **Gotchas:**
  - **Fehlender Key ≠ Fehler:** `LocalizationService.Get` liefert den Key selbst zurück. `PluginItemViewModel.Description` prüft deshalb `text == key` und fällt auf `PluginManager.UnknownPlugin` zurück.
  - `Plugins.CollectionChanged` muss `HasPlugins` benachrichtigen, sonst bleibt der Empty-State nach dem ersten Laden stehen.
  - `CultureChanged` ist ein schwaches Event → Handler in `readonly`-Feld halten (siehe 4.3).

### [2026-11-07] 4.3 / 4.4 – `PromptBuilderView` + `PromptBuilderViewModel` (CO-STAR)
- **Status:** ✅
- **Dateien:** `src/App/ViewModels/PromptBuilderViewModel.cs`, `src/App/Views/PromptBuilderView.axaml`, `src/App/Views/PromptBuilderView.axaml.cs`, `src/App/App.axaml.cs`, `src/App/ViewModels/MainViewModel.cs`, `src/Core/Localization/Lang/{de,en}.json`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Warnungen / 0 Fehler; `dotnet test` → 95/95 grün.
- **Entscheidungen:**
  - 4.3 und 4.4 in einem Schritt umgesetzt: die Live-Vorschau *ist* der CO-STAR-Generator, ein separater "Generieren"-Button wäre nur ein zusätzlicher Klick.
  - `GeneratedPrompt` ist eine berechnete Property (kein Zustand); jedes Feld trägt `[NotifyPropertyChangedFor(nameof(GeneratedPrompt))]`, damit die Vorschau beim Tippen mitläuft.
  - Leere Abschnitte werden weggelassen; Abschnittsüberschriften kommen aus dem Katalog (`## {lokalisierter Titel}`), damit der Prompt der UI-Sprache folgt.
  - Kein Kopier-Button: `SelectableTextBlock` erlaubt manuelles Kopieren, ohne dass das ViewModel eine Clipboard-Abhängigkeit bekommt.
  - `ResetCommand` leert alle sechs Felder; `HasContent` schaltet zwischen Empty-State und Vorschau um.
- **Gotchas:**
  - `CultureChanged` ist ein schwaches Event → Handler in `readonly`-Feld halten, sonst bleibt die UI nach Sprachwechsel deutsch.
  - `TextBlock` kennt kein `TextWrapping`-Problem, aber mehrzeilige Felder brauchen `AcceptsReturn="True"` **und** `TextWrapping="Wrap"`; `VerticalScrollBarVisibility` existiert auf `TextBox` nicht (AVLN2000).
  - `FontFamily="Consolas,Menlo,monospace"` funktioniert als Fallback-Liste; kein `FontFamily`-Resource-Key nötig.

### [2026-11-07] 4.1 – `AgentEditorView` + `AgentEditorViewModel`
- **Status:** ✅
- **Dateien:**
  - `src/App/ViewModels/AgentItemViewModel.cs` (neu) – beobachtbare Projektion von `AgentConfig` (`Name`, `Description`, `SystemPrompt`, `Model`, `Temperature`, `MaxTokens`, `PluginList` als Komma-Text) mit `FromModel(...)`/`ToModel()`
  - `src/App/ViewModels/AgentEditorViewModel.cs` (neu) – `ObservableCollection<AgentItemViewModel> Agents`, `SelectedAgent`/`HasSelection`, `NewCommand`, `DeleteCommand`, lokalisierte Labels
  - `src/App/Views/AgentEditorView.axaml` / `.axaml.cs` (neu) – zweispaltig: Liste mit Neu/Löschen-Buttons links, Formular rechts (`TextBox`, zwei `NumericUpDown`, Plugin-Feld), gesamtes Formular über `IsEnabled="{Binding HasSelection}"` gesperrt
  - `src/App/ViewModels/MainViewModel.cs` – `AgentEditorPage` ist jetzt `AgentEditorViewModel`
  - `src/App/App.axaml.cs` – `AgentEditorViewModel` als Singleton registriert
  - `src/Core/Localization/Lang/de.json` / `en.json` – 15 neue `AgentEditor.*`-Keys (Feld-Labels, Hinweise, Beispiel-Agent)
- **Verifikation:** `dotnet build` → 0 Warnungen / 0 Fehler; `dotnet test` → 95/95 grün
- **Entscheidungen:** Das Formular bindet **direkt** an `SelectedAgent.*` statt an Pufferfelder — dadurch gibt es keinen „Speichern“-Zwischenschritt, der ohne Persistenz (Task 4.2) nur eine Illusion wäre; die Liste ist die einzige Quelle. `AgentItemViewModel` existiert, weil `AgentConfig` ein POCO ohne `INotifyPropertyChanged` ist — ohne Projektion würde die ListBox den bearbeiteten Namen erst nach einem Neuaufbau zeigen. `Temperature`/`MaxTokens` sind `decimal?`, weil `NumericUpDown.Value` `decimal?` ist; die Umrechnung nach `double`/`int?` passiert in `ToModel()`. Plugin-Namen werden als Komma-Text editiert und beim Materialisieren geparst. Der Beispiel-Agent wird aus lokalisierten Keys erzeugt (Regel W6); ein späterer Sprachwechsel lokalisiert ihn **nicht** nach, weil er ab dann Nutzerdaten ist.
- **Gotchas:** `TextBox.VerticalScrollBarVisibility` existiert in Avalonia 12 nicht mehr als eigene Property (AVLN2000) — bei `AcceptsReturn="True"` scrollt das Control von selbst. Der `PersistenceHint` ist bewusst temporär und wird mit Task 4.2 entfernt.

### [2026-11-07] 5.1 – `ChatView` + `ChatViewModel`
- **Status:** ✅ (Build/Test) · Sichtprüfung offen
- **Dateien:**
  - `src/App/ViewModels/ChatMessageItemViewModel.cs` (neu) – Sprechblase mit `Role`, mutablem `Content` (für Streaming), lokalisiertem `Author`, `ToModel()` für den Kernel-Aufruf und `RefreshLocalizedText()`
  - `src/App/ViewModels/ChatViewModel.cs` (neu) – `ObservableCollection<ChatMessageItemViewModel> Messages`, `Input`, `IsBusy`, `StatusMessage`/`HasStatus`, `IsEmpty`; `SendCommand` (CanExecute: nicht beschäftigt + Eingabe nicht leer), `StopCommand` (`CancellationTokenSource.Cancel`), `ClearCommand`
  - `src/App/Views/ChatView.axaml` / `.axaml.cs` (neu) – Verlauf als `ItemsControl` in `ScrollViewer` mit `PleasantBorder`-Blasen und `SelectableTextBlock`; Code-Behind scrollt bei neuen/aktualisierten Nachrichten ans Ende
  - `src/App/ViewModels/MainViewModel.cs` – `ChatPage` ist jetzt `ChatViewModel`, zusätzlicher Ctor-Parameter
  - `src/App/App.axaml.cs` – `ChatViewModel` als Singleton registriert
  - `src/App/ViewModels/SettingsViewModel.cs`, `PlaceholderViewModel.cs` – Culture-Handler in einem Feld festgehalten
  - `src/Core/Localization/Lang/de.json` / `en.json` – `Chat.Clear`, `Chat.EmptyState`, `Chat.RoleUser`, `Chat.RoleAssistant`, `Chat.RoleSystem`, `Chat.RoleTool`, `Chat.Cancelled`, `Chat.SendFailed`
- **Verifikation:** `dotnet build` → 0 Warnungen / 0 Fehler; `dotnet test` → 95/95 grün
- **Entscheidungen:** Senden läuft über `StreamAsync` (Task 5.2), damit die Antwort beim Eintreffen sichtbar wächst. Historie wird als `ChatMessageModel`-Liste **vor** dem Anhängen der neuen Blasen aufgebaut; die Assistant-Blasen werden leer angelegt und beim ersten Fragment gefüllt. `Stop` cancelt über ein `CancellationTokenSource`-Feld. Bei Fehler wird die leere Assistant-Blase wieder entfernt, damit kein leerer Kasten stehen bleibt. Enter sendet (`KeyBinding` am `TextBox` **und** `IsDefault` am Button) — ein doppelter Aufruf ist ausgeschlossen, weil `CanSend` nach dem Leeren der Eingabe `false` liefert. `ChatViewModel` implementiert heute schon das Streaming-Ziel von 5.2.
- **Gotchas:** `TextBox.Watermark` ist in Avalonia 12 obsolet (AVLN5001) → `PlaceholderText`. `LocalizationService.CultureChanged` hält Handler nur als `WeakReference` — ein Method-Group- oder Lambda-Abo ohne starken Verweis wird eingesammelt, dann bleibt die UI in der alten Sprache stehen; deshalb hält jeder ViewModel das Delegate in einem Feld. `PleasantBorder` wird ohne eigene `Padding`-Angabe verwendet (Innenabstand über ein inneres `StackPanel`), weil das Control seinen Inhalt über ein Template präsentiert.

### [2026-11-07] 5.2 – Streaming-Antworten in der Chat-UI
- **Status:** 🧪 (Code vorhanden, Live-Prüfung braucht laufendes LM Studio)
- **Dateien:** siehe 5.1 (`ChatViewModel.SendAsync`, `ChatMessageItemViewModel.Content`)
- **Verifikation:** `dotnet build` → 0 Warnungen / 0 Fehler; Sichtprüfung mit Modell steht aus (Task 1.4 ist ebenfalls 🧪)
- **Entscheidungen:** `await foreach` über `ISemanticKernelService.StreamAsync` ohne `ConfigureAwait(false)`, damit die Fortsetzung auf dem UI-Thread läuft und `ObservableCollection`/`Content` thread-sicher aktualisiert werden.
- **Gotchas:** Wächst der Text pro Fragment ohne `StringBuilder`, entstehen quadratische Kopien — deshalb puffert `SendAsync` in einem `StringBuilder` und setzt `Content` aus dessen Stand.

### [2026-11-07] UI.5 – UI-Strings vollständig lokalisiert
- **Status:** ✅
- **Dateien:**
  - `src/App/ViewModels/CultureOption.cs` (neu) – Sprach-Option mit `Culture`, `LocalizationKey` (`Language.{code}`) und `RefreshName(...)`; Fallback auf `Culture.DisplayName`, wenn der Katalog den Key nicht kennt
  - `src/App/ViewModels/SettingsViewModel.cs` – `Cultures` ist jetzt `ObservableCollection<CultureOption>`, `SelectedCulture` nullable, `OnSelectedCultureChanged` arbeitet auf `value.Culture`, neu `RefreshCultureNames()` (Ctor + `CultureChanged`)
  - `src/App/Views/SettingsView.axaml` – Sprach-`DataTemplate` bindet `Name` statt `DisplayName`
  - `src/App/ViewLocator.cs` – Fallback `"Not Found: " + name` ersetzt durch `LocalizationLocator.Current.Get("Errors.ViewNotFound", name)`
  - `src/Core/Localization/Lang/de.json` / `en.json` – Key `Errors.ViewNotFound` (`Keine Ansicht gefunden für '{0}'.` / `No view found for '{0}'.`)
  - `tests/…/LocalizationTests.cs` – 3 neue Tests (Sprachname je Kultur vorhanden, Sprachnamen folgen der aktiven Kultur, `ViewNotFound` wird formatiert)
  - `.github/skills/avalonia-agent-workspace/SKILL.md` – Lokalisierungs-Gotchas + Test-Klassenname korrigiert
- **Verifikation:** `dotnet build` → 0 Warnungen / 0 Fehler; `dotnet test` → 95/95 grün
- **Entscheidungen:** Sprachnamen kommen aus dem Katalog (Regel W6), nicht aus `CultureInfo.DisplayName` — dadurch ist die Liste unabhängig von der OS-Sprache und wechselt live mit. `Errors.ViewNotFound` nutzt den vorhandenen `Get(key, params object?[])`-Overload statt String-Konkatenation. `SelectedCulture` ist nullable, weil `FirstOrDefault` ohne Treffer `null` liefert; der Handler ignoriert `null` (verhindert Rückkopplung beim Neuaufbau der Liste).
- **Gotchas:** Die Keys `Language.de`/`Language.en` waren bereits vorhanden, aber toter Code — erst `CultureOption` macht sie wirksam. `ViewLocator.Build` läuft im Designer ohne `LocalizationLocator.Current` (`null`) → dann bleibt der Typname sichtbar, sonst gäbe es `NullReferenceException` in der Vorschau.

### [2026-11-07] REPO.1 – Fremdänderungen übernommen (ToolKit-Dictionary, `.gitignore`)
- **Status:** ✅
- **Dateien:**
  - `src/App/App.axaml` – `<puikit:PleasantUIToolKit />` aus `Application.Resources` entfernt, dadurch ungenutztes `xmlns:puikit` ebenfalls entfernt
  - `.gitignore` – Eintrag `.fake` ergänzt (+ abschließendes Zeilenende)
  - `.github/skills/avalonia-agent-workspace/SKILL.md` – Theme-Bullet: ToolKit-Dictionary ist derzeit **nicht** gemerged
- **Verifikation:** `dotnet build` → 0 Warnungen / 0 Fehler; `dotnet test` → 92/92 grün
- **Entscheidungen:** Änderungen stammen **nicht** vom Agenten, wurden aber auf Wunsch des Users übernommen und dokumentiert. Das PleasantUI-ToolKit-Dictionary wird erst beim ersten ToolKit-Control wieder eingebunden (`avares://PleasantUI.ToolKit/PleasantUIToolKit.axaml`).
- **Gotchas:** Der Wegfall des Dictionarys ist aktuell unsichtbar, weil kein ToolKit-Control verwendet wird — beim ersten Einsatz (z. B. `PleasantSnackbar`-Styles) äußert er sich als still fehlendes Styling, nicht als Compilerfehler.

### [2026-11-07] UI.2.1 – Navigations-Labels sichtbar (`MainWindow`)
- **Status:** ✅
- **Dateien:**
  - `src/App/Views/MainWindow.axaml` – bei allen sechs `NavigationViewItem` zusätzlich `Header="{loc:Localize Nav.*}"` gesetzt; Kommentar erklärt die Rollen von `Header` und `Title`
  - `.github/skills/avalonia-agent-workspace/SKILL.md` – Property-Tabelle und Gotcha-Block korrigiert
- **Verifikation:** `dotnet build` → 0 Warnungen / 0 Fehler; `dotnet test` → 92/92 grün; Sichtprüfung: Pane zeigt Labels
- **Entscheidungen:** `Header` **und** `Title` setzen — `Header` ist das Pane-Label, `Title` die Überschrift im Inhaltsbereich. Keine eigene `HeaderTemplate` nötig.
- **Gotchas:** Das PleasantUI-ControlTheme bindet `ContentPresenter.Content` an **`Header`**; `Title` landet im Inhaltsbereich. Die XML-Docs der DLL nennen `Header` überhaupt nicht (geerbt von `TreeViewItem`) und sind hier irreführend — maßgeblich ist `src/PleasantUI/Styling/ControlThemes/PleasantControls/NavigationViewItem.axaml` im PleasantUI-Repo. Pane-Label wird über `IsOpen` (nicht `IsExpanded`) gesteuert.

### [2026-11-07] 2.4 – `WebScraperPlugin` (Webseiten zu Modellkontext reduzieren)
- **Status:** ✅
- **Dateien:**
  - `src/Core/Models/WebPageContent.cs` (neu) – `sealed record` mit `Url`, `Title`, `Description`, `Text`, `Links`
  - `src/Core/Plugins/BuiltIn/HtmlTextExtractor.cs` (neu) – `internal static partial class`, regex-basierte Reduktion (Text, Titel, Description, Links)
  - `src/Core/Plugins/BuiltIn/HttpUri.cs` (neu) – gemeinsame URL-Validierung (absolut + http/https)
  - `src/Core/Plugins/BuiltIn/WebScraperPlugin.cs` (neu) – `scrape_page` und `scrape_text`
  - `src/Core/Plugins/BuiltIn/HttpPlugin.cs` – nutzt `HttpUri.Parse` statt eigener `ParseUri` (Duplikat entfernt)
  - `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs` – `WebScraperPluginName` + Registrierung vor der Bridge
  - `tests/AvaloniaAgentWorkspace.Tests/WebScraperPluginTests.cs` (neu) – 13 Tests (Stub-`HttpMessageHandler`)
  - `tests/AvaloniaAgentWorkspace.Tests/BuiltInPluginTests.cs` – Pluginnamen/-anzahl 5 → 6
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Fehler / 0 Warnungen; `dotnet test` → 92/92 grün
- **Entscheidungen:**
  - **Kein HTML-Parser-Paket** (AngleSharp/HtmlAgilityPack): benötigt wird nur Fließtext, kein DOM-Traversal → BCL-only mit `[GeneratedRegex]`.
  - Zwei Kernel-Funktionen: `scrape_page` (strukturiert) und `scrape_text` (nur Text) — das Modell wählt die billigere Variante, wenn Links/Titel irrelevant sind.
  - Grenzen als `public const`: `MaxTextCharacters = 100_000` (kleiner als `HttpPlugin.MaxCharacters`, weil nur Text übrig bleibt), `MaxLinks = 200`.
  - Eigener `HttpClient` nur, wenn keiner übergeben wird (`_ownsClient`-Muster wie `HttpPlugin`); Timeout 30 s, User-Agent gesetzt.
  - Relative Links werden gegen die **finale** URL nach Redirects (`response.RequestMessage?.RequestUri`) aufgelöst, Fragmente entfernt (`GetLeftPart(UriPartial.Query)`).
  - `head`-Inhalt wird verworfen → `Text` enthält ausschließlich Body-Fließtext; Titel/Description kommen aus dem Original-HTML.
- **Gotchas:**
  - Quelltext-Newlines dürfen **nicht** als Zeilenumbrüche durchschlagen: erst `[ \t\r\n\f\v\u00A0]+` → `" "`, dann Block-Tags → `"\n"`. Sonst zerfallen Sätze an der HTML-Formatierung.
  - Titel und Description werden mit `keepLineBreaks: false` normalisiert (einzeilig); mehrzeilige `<title>`-Inhalte würden sonst Umbrüche behalten.
  - `WebUtility.HtmlDecode` **nach** dem Tag-Strippen ausführen — sonst entstehen aus `&lt;`/`&gt;` scheinbare Tags, die entfernt würden.
  - Die Attribut-Regex nutzt drei Alternativen mit derselben benannten Gruppe `value` (doppelte/ einfache Anführungszeichen, unbeschränkt) — .NET erlaubt das; ein einfaches `content="..."`-Muster scheitert an Attributreihenfolge.
  - Tag-Entfernung durch `" "` (nicht `""`), damit benachbarte Wörter nicht verkleben.

### [2026-11-07] 2.3 – `UtcpBridgePlugin` (JSON-RPC-2.0-Brücke zu den SK-Plugins)
- **Status:** ✅
- **Dateien:**
  - `src/Core/Models/JsonRpcErrorCodes.cs` (neu) – Standard-Codes + `ToolExecutionFailed` (-32000)
  - `src/Core/Models/JsonRpcError.cs` (neu) – `sealed record` mit `code`/`message`
  - `src/Core/Models/JsonRpcResponse.cs` (neu) – `jsonrpc`/`id`/`result`/`error`, `result`+`error` werden bei `null` nicht serialisiert
  - `src/Core/Models/UtcpToolDescriptor.cs` (neu) – Tool-Name, Beschreibung, JSON-Schema, Invoke-Delegate
  - `src/Core/Plugins/BuiltIn/UtcpBridgePlugin.cs` (neu) – Manifest, Dispatch, Batch, Fehlerabbildung
  - `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs` – `UtcpBridgePluginName` + Bridge als letzter Eintrag
  - `tests/AvaloniaAgentWorkspace.Tests/UtcpBridgePluginTests.cs` (neu) – 25 Tests
  - `tests/AvaloniaAgentWorkspace.Tests/BuiltInPluginTests.cs` – erwartete Plugin-Anzahl 4 → 5
- **Akzeptanzkriterium:** „Handles JSON-RPC requests" → erfüllt.
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (76/76 grün, 25 neue Tests)
- **Entscheidungen:**
  - UTCP wird pragmatisch als **JSON-RPC-2.0-Transport-Bridge** umgesetzt (so im Plan gefordert: „(JSON-RPC bridge)" / „Handles JSON-RPC requests"). MCP-kompatible Methodennamen `tools/list` / `tools/call` sind die Primärform; `utcp.*`- und Kurzformen (`list_tools`, `call_tool`) sind Aliase.
  - Drei Methodenfamilien: `tools/list` + `utcp.list_tools` + `list_tools` → Manifest; `tools/call` + `utcp.call_tool` + `call_tool` → Tool-Aufruf; `rpc.discover` + `utcp.describe` + `describe` → Protokoll-Deskriptor. Zusätzlich ist **jeder registrierte Toolname** (`Time.get_current_date`) direkt als Methode aufrufbar.
  - Zwei Ergebnisformen: `tools/call` liefert den MCP-Envelope `{content:[{type:"text",text}],isError:false}`, ein direkter Methodenaufruf den rohen Output.
  - Die Bridge wird in `BuiltInPlugins.Create` **zuletzt** gebaut, weil sie die vier anderen Plugins wrappt; dadurch registriert `AddCoreServices` sie automatisch ohne Änderung an der DI-Extension.
  - `JsonRpcRequest` wurde **bewusst nicht** angelegt – das Parsen erfolgt über `JsonElement`, ein Typ wäre toter Code.
  - `JsonRpcError` hat **kein** `Data`-Property (Vereinfachung); das Protokoll verlangt es nicht.
  - Catch-all `catch (Exception)` an der Protokollgrenze ist beabsichtigt: JSON-RPC verlangt ein Fehlerobjekt statt einer fliegenden Exception. `OperationCanceledException` wird durchgereicht, `ArgumentException` wird zu `-32602`.
  - Tool-Namen sind `{PluginName}.{FunctionName}`; für MCP-Kompatibilität akzeptiert `TryResolveTool` zusätzlich einen **eindeutigen** Kurznamen ohne Punkt.
  - Das Argument-Schema wird aus `KernelFunctionMetadata.Parameters` abgeleitet (`IsRequired` → `required`), `CancellationToken`-Parameter werden übersprungen.
  - Notification-Erkennung rein über fehlendes `id` (JSON-RPC-2.0-Semantik); Notifications erzeugen niemals eine Antwort, auch nicht im Batch.
- **Gotchas:**
  - `KernelPluginFactory.CreateFromObject` funktioniert mit jedem Objekt, das `[KernelFunction]`-Methoden hat – ein `Kernel` lässt sich ohne AI-Service mit `Kernel.CreateBuilder().Build()` erzeugen; `function.InvokeAsync` braucht keinen Service.
  - `JsonElement`-Werte sind nur innerhalb der `using (JsonDocument)`-Lebensdauer gültig – `ParseArguments` nutzt daher `.Clone()`, und die Antwort wird noch im `using`-Block serialisiert.
  - Ein `JsonNode` darf nur **einen** Parent haben → im Manifest wird deshalb `DeepClone()` pro Tool verwendet, sonst wirft das zweite `tools/list` eine `InvalidOperationException`.
  - `JsonObject["required"]` nur setzen, wenn `required.Count > 0` – ein leeres Array im Schema ist für manche Clients ein Validierungsfehler.
  - **Reihenfolge in `MapJsonSchemaType` ist kritisch:** `string` **vor** `IEnumerable<char>` prüfen, sonst wird `string` als `array` gemappt.
  - `result.GetValue<object>()` liefert bei `null`-Rückgabe `null` → auf `string.Empty` normalisieren, sonst enthält der Envelope `text: null`.
  - `BuiltInPlugins.Create` liefert jetzt 5 statt 4 Tupel – jede künftige Erwartung an die Anzahl muss mitwandern.

### [2026-11-07] UI.4 – PleasantUI-Control-Referenz für künftige Views dokumentiert
- **Status:** ✅
- **Dateien:**
  - `.github/skills/avalonia-agent-workspace/SKILL.md` (neuer Abschnitt `## PleasantUI-Controls – Kurzreferenz` mit 6 Kategorietabellen + Merkregeln; ein neuer Gotcha-Eintrag für `ContentDialog`/`PleasantSnackbar`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (51/51 grün) – reine Doku-Änderung, Build/Test nur zur Absicherung
- **Entscheidungen:**
  - **Katalog nach Einsatzgebiet gruppiert** (Fenster/Shell · Navigation · Dialoge · Eingabe · Datenanzeige · Docking/Wizard) statt alphabetisch: beim View-Bau ist die Frage „was gibt es für Liste-mit-Suche?“ und nicht „was macht `P`…“. Genau das spart Tokens.
  - **Fakten aus dem Paket, nicht aus dem Gedächtnis:** Property-Namen wurden aus `PleasantUI.xml` (XML-Doku) und per Reflection über `PleasantUI.dll` 5.2.2 verifiziert. Ein aus dem Kopf geschriebener Katalog hätte erfundene Properties enthalten.
  - **Gotchas nicht dupliziert:** Der Abschnitt verweist auf die bestehende `## Gotchas`-Liste, statt Navigations-/Theming-Fallen ein zweites Mal zu führen – eine Wahrheit, ein Ort.
  - **Merkregeln als Abschluss:** „Vor jedem Eigenbau hier nachsehen“ ist der eigentliche Nutzen des Katalogs – verhindert, dass Standard-Controls nachgebaut werden.
- **Gotchas:**
  - **`ContentDialog` hat kein `Title` und keine Button-Properties:** Überschrift gehört in `Content`, Buttons in `BottomPanelContent`; Ergebnis über `ShowAsync<T>()` + `CloseAsync(object)`.
  - **`PleasantSnackbar.Show(...)` ist `static`:** Alle vier Overloads (`options`, `TopLevel`, `Window`, `IPleasantWindow`) sind statisch – das Control wird nie selbst instanziiert. Die Queue hängt am `TopLevel` (`WindowHelper.GetSnackbarQueueManager`).
  - **`NotificationType` liegt außerhalb von PleasantUI:** Es ist `Avalonia.Controls.Notifications.NotificationType` (`Information`/`Success`/`Warning`/`Error`) – der `using` muss auf Avalonia zeigen.
  - **`PleasantDatePicker` ist template-gebunden:** Braucht `PART_ClickArea` und `PART_FlyoutButton` im eigenen Template, sonst keine Interaktion.
  - **`PleasantSplashScreen` nicht instanziieren:** Wird aus `PleasantWindow.SplashScreen` befüllt.

### [2026-11-07] UI.3 – Theme-Umschaltung (Hell/Dunkel/Akzent) an Settings gebunden
- **Status:** ✅
- **Dateien:**
  - `src/App/Theming/ThemeApplier.cs` (neu – zentrale Anwendung von Theme-Variante und Akzentfarbe, inkl. Systemakzent-Ermittlung)
  - `src/App/Theming/AccentOption.cs` (neu – auswählbare Akzentfarbe mit lokalisiertem Namen und Farbvorschau-Brush + `AccentPalette`)
  - `src/App/ViewModels/SettingsViewModel.cs` (`AccentOptions`/`SelectedAccent`, Umbenennung der Akzentnamen bei Sprachwechsel, Theme-Wechsel delegiert an `ThemeApplier`)
  - `src/App/Views/SettingsView.axaml` (ComboBox mit Farb-Ellipse + Name als `ItemTemplate`)
  - `src/App/App.axaml.cs` (`ApplyTheme` → `ApplyAppearance`, ruft `ThemeApplier.Apply(Theme, AccentColor)` auf)
  - `src/Core/Settings/AppSettings.cs` (neue Eigenschaft `AccentColor`, `null` = Systemakzent)
  - `src/Core/Localization/Lang/de.json` + `en.json` (Keys `Settings.Accent`, `Settings.Accent{System,Blue,Teal,Green,Purple,Pink,Orange,Red}`, `Settings.Description` erweitert)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (51/51 grün) · App startet ohne Exception mit gespeichertem Theme/Akzent (manuell)
- **Entscheidungen:**
  - **Theme-Variante über `Application.RequestedThemeVariant`, nicht über `PleasantSettings.Theme`:** Letzteres kennt nur `System`, `Custom` und `VGUI` – eine explizite Hell/Dunkel-Wahl lässt sich damit nicht ausdrücken. Avalonia Theme-Variant ist die Ebene, auf der PleasantUI und Avalonia gleichermaßen reagieren.
  - **Akzentfarbe über `PleasantSettings.Current.NumericalAccentColor`:** Setzt PleasantUI seine Ressourcen-Dictionaries sofort neu, sodass die Änderung ohne Neustart sichtbar ist; PleasantUI persistiert den Wert zusätzlich selbst.
  - **`PreferUserAccentColor` steuert die Herkunft:** `false` + gesetzter `NumericalAccentColor` = eigene Farbe; `true` = Plattformakzent. Damit braucht es kein eigenes Nachführen des Systemakzents bei Laufzeit-Themewechsel.
  - **`AccentColor = null` als „Systemakzent“:** Unterscheidet „bewusst System gewählt“ von „noch nie gewählt“ nicht – das ist gewollt, beide führen zum selben Verhalten. Leerstring wäre mehrdeutig gegenüber fehlerhaften Werten.
  - **`ThemeApplier` im App-Projekt statt im Core:** Beide Ziele (`Application`, `PleasantSettings`) sind UI-Typen; Core bleibt UI-frei.
  - **Akzentnamen als `AccentOption.Name` (ObservableProperty) statt dynamischem `Binding` auf den Localizer:** Die ComboBox-Items sind POCOs; beim Sprachwechsel werden die Namen einmalig neu gesetzt (`RefreshAccentNames`), was ohne `MultiBinding`/Converter auskommt.
- **Gotchas:**
  - **`PleasantSettings.Current` kann `null` sein:** In `ThemeApplier.ApplyAccent` und in `AccentOption` (Systemakzent-Brush) wird der Nullfall abgefangen – Systemakzent liefert dann `#FF0078D4` als Fallback, statt zu werfen.
  - **`GetColorValues().AccentColor1` ist plattformabhängig:** Kann auf Windows/Linux fehlen (`A == 0`); der Fallback greift genau dann.
  - **`Color.FromUInt32` erwartet ARGB, `Color.ToUInt32` liefert BGRA:** Deshalb wird im Helper explizit gepackt (`ToUInt32`), sonst vertauschen Rot und Blau.
  - **ComboBox-`ItemTemplate` braucht `x:DataType`:** Ohne `x:DataType="theming:AccentOption"` kompilierte Bindings im Template nicht (Compiled-Bindings sind in diesem Projekt aktiv).
  - **`SelectedAccent` darf nicht `null` werden:** `ComboBox` setzt beim Leeren der Auswahl `null`; `OnSelectedAccentChanged` steigt dann sofort aus, damit kein `NullReferenceException` und kein versehentliches Speichern folgt.

### [2026-11-07] UI.2 – Shell auf `PleasantWindow` + `NavigationView` umgebaut
- **Status:** ✅
- **Dateien:**
  - `src/App/Views/MainWindow.axaml` (Root `<Window>` → `<pui:PleasantWindow>`; `<SplitView>` + `ListBox`-Navigation → `<pui:NavigationView>` mit sechs `NavigationViewItem`)
  - `src/App/Views/MainWindow.axaml.cs` (`Window` → `PleasantWindow`)
  - `src/App/ViewModels/NavigationItem.cs` (**gelöscht** – PleasantUI übernimmt Auswahl und Darstellung)
  - `src/App/ViewModels/MainViewModel.cs` (Navigation-Liste → sechs Einzel-Properties `ChatPage` … `SettingsPage`)
  - `src/App/ViewModels/PlaceholderViewModel.cs` (aus `NavigationItem` extrahiert – Seite mit lokalisiertem Titel und Body)
  - `src/App/Views/PlaceholderView.axaml`, `src/App/Views/SettingsView.axaml` (`Margin`/`Padding` 24 ergänzt – PleasantUI-Content-Presenter bringt kein Eigen-Padding)
  - `src/Core/Localization/Lang/de.json` + `en.json` (Key `Nav.Header` entfernt)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (51/51 grün) · App startet, alle sechs Navigationsziele schalten die Seite um (manuell)
- **Entscheidungen:**
  - **`PleasantWindow` als Fenster-Root:** Liefert die PleasantUI-Titelleiste und das Andocken der Navigation; ein `<Window>` mit eigener Titelleisten-Nachbildung wäre doppelte Arbeit und würde Theme-Farben duplizieren.
  - **`NavigationView` statt `SplitView` + `ListBox`:** Das Control bringt Auswahl, Hover-/Selection-Farben, Pane-Öffnen/-Schließen und `BindWindowSettings` mit – alles Punkte, die vorher manuell im ViewModel lagen. `NavigationItem` wurde damit überflüssig und entfernt.
  - **Seiten als einzelne Properties statt `ObservableCollection`:** `NavigationView` verwaltet seine Items selbst; das ViewModel muss nur die Seitenobjekte bereitstellen, an die `NavigationViewItem.Content` bindet.
  - **`BindWindowSettings="True"`:** Koppelt Pane-Breite und -Zustand an die Fenstergröße (PleasantUI-Verhalten) – kein eigenes `GridLength`-Handling nötig.
- **Gotchas:**
  - **`NavigationViewItem` hat `Title`, nicht `Header`** (5.2.2): `Header` ist eine `TreeViewItem`-Property und wird vom Template nicht gerendert. In PleasantUI-master wurde sie in `Header` umbenannt – beim Bump beachten.
  - **`NavigationViewItem` nutzt `IsOpen`, nicht `IsExpanded`:** Die `TreeViewItem`-Property wird ignoriert.
  - **`NavigationView` selektiert beim Laden automatisch das erste Item:** `OnLoaded`/`OnAttachedToLogicalTree` rufen die Selektion selbst auf – eine Vorauswahl im ViewModel ist nicht nötig, aber die Reihenfolge der Items bestimmt die Startseite.
  - **`SelectedContent` hat keinen öffentlichen Setter:** Das Control setzt es in `OnSelectedItemChanged` aus `item.Content`. Ein eigenes `Content`-Binding am `NavigationView` wird überschrieben.
  - **Kein `PleasantTitleBar`-Control:** `PleasantWindow` bringt Titelleiste, Caption-Buttons und (optional) Splashscreen selbst mit; `TitleContent`/`Subtitle` sind Properties des Fensters.
  - **`NavigationView` bringt kein Padding für den Content:** `PlaceholderView` und `SettingsView` brauchen ihr eigenes `Margin`/`Padding` (24), sonst klebt der Inhalt am Rand.
  - **`Nav.Header` ist entfallen:** Ohne `ListBox`-Kopfzeile gibt es keinen Header-Eintrag mehr – der Key wurde aus beiden Katalogen entfernt (Paritäts-Test bleibt grün).

### [2026-11-29] SA.3 – Subagenten-Blöcke in der Chat-UI
- **Status:** ✅
- **Dateien:** `src/App/ViewModels/ChatActivityItemViewModel.cs`, `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/ViewModels/SubagentRunItemViewModel.cs`, `src/App/Views/ChatActivityView.axaml`, `src/App/Views/ChatActivityView.axaml.cs`, `src/App/Views/ChatView.axaml`, `src/App/Views/SubagentRunView.axaml`, `src/App/Views/SubagentRunView.axaml.cs`, `src/App/Views/ToolCallView.axaml`, `src/App/Views/ToolCallView.axaml.cs`, `src/Core/Services/SubagentRunFormatter.cs`, `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json`, `tests/AvaloniaAgentWorkspace.Tests/SubagentRunFormatterTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx --no-restore -warnaserror` ✅ (0 Warnungen/0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx --no-build` ✅ (1387 Tests) · `tools/Test-Localization.ps1` ✅ (1102 Keys je Katalog, keine neuen ungenutzten Schlüssel)
- **Entscheidungen:** Werkzeugaufrufe und Top-Level-Subagenten teilen eine geordnete Aktivitätsfolge; stabile Run-ViewModels erhalten Aufklappzustand und Werkzeugzeilen bei Live-Updates. `ParentId`/Tiefe bilden verschachtelte Läufe ab, Ergebnisse werden als Markdown gerendert.
- **Gotchas:** App-ViewModels sind vom plattformneutralen Testprojekt nicht referenzierbar; Status-, Dauer- und Summenformatierung liegt deshalb UI-frei im Core. Kinder werden aus der Hauptfolge entfernt, sobald ihr Parent eintrifft, damit sie nicht doppelt dargestellt werden.
- **Neue Pakete:** Keine.

### [2026-11-29] SA.2 – Persistenz und Live-Modell der Subagenten-Läufe
- **Status:** ✅
- **Dateien:** `src/Core/Models/ChatMessageModel.cs`, `src/Core/Models/SubagentModels.cs`, `src/Core/Services/ChatSessionSerializer.cs`, `src/Core/Services/SubagentRunScope.cs`, `src/Core/Services/SubagentService.cs`, `src/Core/Plugins/BuiltIn/SubAgentPlugin.cs`, `src/App/ViewModels/ChatMessageItemViewModel.cs`, `src/App/ViewModels/ChatViewModel.cs`, `tests/AvaloniaAgentWorkspace.Tests/ChatSessionStoreTests.cs`, `tests/AvaloniaAgentWorkspace.Tests/SubagentServiceTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx --no-restore -warnaserror` ✅ (0 Warnungen) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1378 Tests) · `tools/Test-Localization.ps1` ✅ (717 referenzierte Keys, 2 Kataloge)
- **Entscheidungen:** Lauf-Updates enthalten jeweils einen vollständigen `SubagentRunRecord` und werden anhand stabiler IDs in der Nachrichten-VM aktualisiert; `ParentId`/Tiefe bilden verschachtelte Aufrufe ab. Laufzustände werden während der Antwort persistiert, Summen bleiben berechnete ViewModel-Werte.
- **Gotchas:** `SubagentRunScope` muss den vorherigen AsyncLocal-Wert einschließlich `null` beim Dispose wiederherstellen; ein Root-Budget darf Antworten nicht überleben. Deserialisierte `Running`-Runs werden als `Cancelled` mit Endzeit normalisiert.
- **Neue Pakete:** Keine.

---

### [2026-11-29] DOTNET-11 – Upgrade auf .NET 11
- **Status:** ✅
- **Dateien:** `Directory.Build.props`, `src/Core/*.csproj`, `src/Telegram/*.csproj`, `src/App/*.csproj`, `src/Plugins/Directory.Build.props`, `tests/*.csproj`, `.github/workflows/ci.yml`, `.github/workflows/release.yml`
- **Verifikation:** SDK 11.0.100 · `dotnet build AvaloniaAgentWorkspace.slnx -warnaserror` ✅ 0 Warnungen/0 Fehler · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ 1372/1372 · Lokalisierungscheck ✅ · keine vulnerablen NuGet-Pakete
- **Entscheidungen:** Alle Projekt-TFMs auf net11.0 bzw. net11.0-windows10.0.19041.0, Plugins auf net11.0, CI/Release auf .NET 11. `<LangVersion>preview</LangVersion>` aktiviert verfügbare neue C#-Features; Native Union-Syntax wurde nicht erfunden oder erzogen, da kein verifizierter Compilervertrag vorliegt.
- **Gotchas:** PleasantUI 5.3.1 prüft `.resx` und meldet die JSON-Ressourcen als PUILOC102/PUILOC002; gezielte Suppression im App-Projekt, übrige Build-/Nullable-/Plattformwarnungen bleiben als Fehler aktiv. `System.Security.Cryptography.Pkcs` wurde auf 11.0.0 gepinnt.
- **Neue Pakete:** `System.Security.Cryptography.Pkcs` 11.0.0, Begründung: ersetzt anfälliges transitive 8.0.1.

---

### [2026-11-29] SA.1 – Subagent-Delegation in Core
- **Status:** ✅
- **Dateien:** `src/Core/Models/SubagentModels.cs`, `src/Core/Interfaces/ISubagentService.cs`, `src/Core/Services/SubagentService.cs`, `src/Core/Services/SubagentRunScope.cs`, `src/Core/Plugins/BuiltIn/SubAgentPlugin.cs`, `src/Core/Models/AgentConfig.cs`, `src/Core/Models/AgentConfigFieldCatalog.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/Services/SemanticKernelService.cs`, `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json`, `tests/AvaloniaAgentWorkspace.Tests/SubagentServiceTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1372 Tests)
- **Entscheidungen:** Delegation läuft ausschließlich über Core-Verträge. Das Kernel-Plugin stellt `list_subagents` und `run_subagent` bereit; der Service prüft Bekanntheit, Freigabe, Tiefe, Antwort-Budget und Timeout. Werkzeugaktivitäten werden live beobachtet und Laufzustände über `IProgress<SubagentRunUpdate>` gemeldet.
- **Gotchas:** Das Haupt-`CancellationToken` wird durchgereicht und ein Timeout wird als abgebrochener Lauf gemeldet. Das vollständige Persistenz-/UI-Modell kommt erst in SA.2/SA.3; SA.1 enthält bewusst noch keine `ChatMessageModel.SubagentRuns`.
- **Neue Pakete:** Keine.

---

### [2026-11-29] 4.9 – Selbstkonfiguration von Agenten
- **Status:** ✅
- **Dateien:** `src/Core/Models/AgentConfigFieldCatalog.cs`, `src/Core/Interfaces/IAgentSelfConfig.cs`, `src/Core/Models/AgentConfigChangeRecord.cs`, `src/Core/Services/AgentSelfConfigContext.cs`, `src/Core/Services/AgentConfigChangeLog.cs`, `src/Core/Services/NullAgentSelfConfigDialogService.cs`, `src/Core/Plugins/BuiltIn/AgentConfigPlugin.cs`, `src/App/Services/PleasantAgentSelfConfigDialogService.cs`, `src/App/ViewModels/AgentConfigChangeDialogViewModel.cs`, `src/App/Views/AgentConfigChangeDialogView.axaml`, `src/App/Views/AgentConfigChangeDialogView.axaml.cs`, `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json`, `tests/AvaloniaAgentWorkspace.Tests/AgentSelfConfigurationTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1367 Tests)
- **Entscheidungen:** Das UI-freie `AgentConfigFieldCatalog` ist die gemeinsame Registry für Konfiguration, Vorschlag und Dialog. Der aktuell gewählte Agent und die Sitzungs-ID werden über `AsyncLocal` in den laufenden Request eingebracht. Änderungen werden erst nach Bestätigung über `IAgentConfigStore.Save` persistiert; Ablehnung und Validierungsfehler landen als lokalisierte Funktionsergebnisse und Sitzungsänderungsprotokoll vor.
- **Gotchas:** Das Plugin darf keinen Agent-Id-Parameter anbieten; der Ziel-Agent kommt ausschließlich aus dem aktuellen Chat-Scope. Ein Host ohne PleasantUI-Dialog erhält die Null-Umsetzung und lehnt jede Änderung ab.
- **Neue Pakete:** Keine.

---

### [2026-11-07] UI.1 – PleasantUI-Theme, `MaterialIcons` und `ToolKit` aktiviert
- **Status:** ✅
- **Dateien:**
  - `src/App/AvaloniaAgentWorkspace.App.csproj` (neue Pakete `PleasantUI` 5.2.2, `PleasantUI.MaterialIcons` 5.2.2, `PleasantUI.ToolKit` 5.2.2)
  - `src/App/App.axaml` (`<FluentTheme />` → `<pui:PleasantTheme />`; `PleasantUIToolKit` in `Application.Resources` als `MergedDictionaries`-Eintrag)
  - `src/App/ViewModels/NavigationItem.cs` (`string Glyph` → `Geometry Icon`, `ArgumentNullException.ThrowIfNull`)
  - `src/App/ViewModels/MainViewModel.cs` (Navigations-Icons aus `MaterialIcons`)
  - `src/App/Views/MainWindow.axaml` (`TextBlock`-Glyph mit `SymbolThemeFontFamily` → `PathIcon`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (51/51 grün) · App startet mit PleasantUI-Theme und MaterialIcons ohne Exception (manuell)
- **Entscheidungen:**
  - **Version 5.2.2 für alle drei PleasantUI-Pakete:** `PleasantUI` 5.3.1 verlangt `net10.0` + Avalonia 12.1.1; `PleasantUI.MaterialIcons` hat **gar keine** 5.3.x-Version (letzte ist 5.2.2). Mit 5.2.2 bleiben alle drei auf `net9.0` und sind untereinander konsistent. Der Bump ist als Task 9.4 hinter die .NET-10-Migration gelegt.
  - **`MaterialIcons` statt Segoe-Fluent-Glyph-Strings:** Die bisherigen `\uE8BD`-Codepoints brauchten `SymbolThemeFontFamily` und waren an die Windows-Symbolschrift gebunden. `PleasantUI.MaterialIcons` liefert ~7450 `Geometry`-Felder (Material Design Icons) – plattformunabhängig, färbbar und in der Breite ausreichend für alle geplanten Views.
  - **`PathIcon` statt `TextBlock`:** `PathIcon` erbt `Foreground` vom umgebenden `ListBoxItem` und bekommt so Hover-/Selection-Farben des PleasantUI-Themes, ohne eigene Brush-Literale (Querschnittsregel 6).
  - **`ToolKit` als `MergedDictionaries`-Eintrag:** Damit stehen `ThemeEditorWindow`, `PleasantDialog`, `MessageBox`, `ColorPickerWindow`, `StepDialog`, `LogViewerPanel`, `DownloadPanel`, `TerminalPanel` und `NoticeDialog` ab sofort zur Verfügung – `ThemeEditorWindow` wird direkt für UI.3 (Akzentfarbe) gebraucht.
- **Gotchas:**
  - **`PleasantTheme` hat keinen parameterlosen Konstruktor, aber einen optionalen Parameter:** Signatur ist `PleasantTheme(IServiceProvider serviceProvider = null)`. Deshalb funktioniert `<pui:PleasantTheme />` in XAML trotzdem, und `null` ist zulässig (zur Laufzeit verifiziert) – kein Code-Behind-Umweg und keine DI-Verdrahtung nötig.
  - **Der MaterialIcons-Typ heißt `PleasantUI.MaterialIcons`:** Er liegt im Namespace `PleasantUI`, die Klasse heißt `MaterialIcons`. `PleasantUI.MaterialIcons.MaterialIcons` existiert **nicht** (`CS0426`). In C# daher Alias `using Icons = PleasantUI.MaterialIcons;`.
  - **`PleasantUI.MaterialIcons` enthält keine XAML-Ressourcen:** Nur statische `Geometry`-Felder, keine `!AvaloniaResources` und kein `ResourceDictionary` – Zugriff ausschließlich über `x:Static` oder C#.
  - **`FluentTheme` darf nicht parallel stehen:** PleasantUI ist ein vollständiges Theme inklusive Control-Templates; beide zusammen erzeugen doppelte Style-Auflösung.
  - **App-Projekt hat keine ImplicitUsings:** `using System;` muss für `ArgumentNullException` explizit stehen.
  - **PleasantUI bringt eine eigene `LocalizeExtension` mit** (`PleasantUI.Core.Extensions.Markup.LocalizeExtension`). Für dieses Projekt bleibt `loc:Localize` (EmbeddedResource-JSON) verbindlich – nicht vermischen.

### [2026-11-07] 2.6 – `LocalMcpAdapter` (stdio + SSE) und SK-Plugin-Brücke
- **Status:** ✅
- **Dateien:**
  - `src/Core/Services/LocalMcpAdapter.cs` (neu – stdio/SSE-Transport, Verbindungszustand, Werkzeugerkennung, `CreateKernelPlugin`)
  - `src/Core/Services/McpPluginFactory.cs` (neu – `Create`, `NormalizePluginName`)
  - `src/Core/Interfaces/IMCPServerAdapter.cs` (erweitert – `KernelPlugin CreateKernelPlugin()`)
  - `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (Registrierung `IMCPServerAdapter` → `LocalMcpAdapter`)
  - `src/Core/AvaloniaAgentWorkspace.Core.csproj` (neues Paket `ModelContextProtocol` 2.4.0)
  - `tests/AvaloniaAgentWorkspace.Tests/McpAdapterTests.cs` (neu – 17 Tests)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (51/51 grün)
- **Entscheidungen:**
  - **Offizielles `ModelContextProtocol`-SDK statt eigenem JSON-RPC:** `McpClient.CreateAsync` + `StdioClientTransport` / `HttpClientTransport` übernehmen Handshake, Protokollversion und Stream-Abbau. Selbst geschriebenes JSON-RPC wäre nicht wartbar.
  - **Keine eigene Funktions-Factory:** Semantic Kernel 1.82 bringt `AIFunctionExtensions.AsKernelFunction(AIFunction)` mit, und `McpClientTool` **ist** ein `AIFunction`. Damit genügt `tools.Select(t => t.AsKernelFunction())` + `KernelPluginFactory.CreateFromFunctions(...)` – die zunächst geschriebene `McpToolFunctionFactory` (manuelles JSON-Argument-Binding) wurde deshalb wieder **gelöscht**.
  - **`CreateKernelPlugin` im Kontrakt:** Der Aufrufer (Chat/Runtime) soll nicht wissen müssen, ob hinter einem Adapter stdio oder SSE steckt; das Plugin entsteht deshalb an der Adaptergrenze – und nur im Zustand `Connected`.
  - **Plugin-Namen normalisieren:** MCP-Servernamen dürfen Leerzeichen/Bindestriche enthalten, SK erlaubt nur Buchstaben, Ziffern und `_`. `NormalizePluginName` macht daraus einen gültigen Namen und verhindert so den Laufzeitfehler von `KernelPluginFactory`.
  - **`IsError` wird als Text zurückgegeben:** Ein fehlgeschlagener Werkzeugaufruf ist für das Modell eine Information, keine Ausnahme; nur der Transport selbst wirft.
  - **Timeouts aus `TimeoutSeconds`:** Verbindungsaufbau und Werkzeugerkennung teilen sich ein verknüpftes `CancellationTokenSource`.
- **Gotchas:**
  - **`KernelPluginFactory` liegt in `Microsoft.SemanticKernel.Core`, nicht in `.Abstractions`** – nur über das Meta-Paket `Microsoft.SemanticKernel` verfügbar.
  - **`KernelPluginCollection` nimmt kein `McpClientTool`:** `kernel.Plugins.Add` erwartet ein `KernelPlugin`, deshalb der Umweg über `KernelPluginFactory`.
  - **Semantic Kernel spricht MCP nicht selbst:** SK enthält keinen MCP-Namespace und keinen Transport – nur die `AIFunction`-Brücke. Das Protokoll lebt vollständig im `ModelContextProtocol`-SDK (`AddMcpServer` deckt nur die Serverseite ab).
  - **Kein Offline-Roundtrip testbar:** Die Tests decken Konfigurationsfehler, Zustandsübergänge und die Plugin-Brücke ab; ein echter Serverdialog braucht einen installierten MCP-Server.

### [2026-11-07] 2.5 – `IMCPServerAdapter` und MCP-Modelle
- **Status:** ✅
- **Dateien:**
  - `src/Core/Models/McpServerConfiguration.cs` (neu – `McpTransportKind`, `McpConnectionState`, `McpServerConfiguration`, `McpToolDescriptor`)
  - `src/Core/Interfaces/IMCPServerAdapter.cs` (neu – `ConnectAsync`, `InvokeToolAsync`, `DisconnectAsync`, `Tools`, `State`, `ServerName`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (34/34 grün, unverändert – reine Kontrakts-Änderung)
- **Entscheidungen:**
  - **Transport als Enum statt Klassenhierarchie:** `McpTransportKind` (`Stdio`, `Sse`) plus ein flaches `McpServerConfiguration` mit `Command`/`Arguments` bzw. `Url`/`Headers` – die Konfiguration bleibt ein einziges JSON-serialisierbares Objekt, das UI und Persistenz direkt nutzen können.
  - **Ergebnisse als Text:** `InvokeToolAsync` liefert `string` (JSON oder Klartext), weil MCP-Antworten `content`-Blöcke beliebigen Typs enthalten können; die Aufbereitung für das Modell passiert in 2.6.
  - **`IAsyncDisposable`:** Stdio-Prozesse und SSE-Streams müssen deterministisch beendet werden.
  - **`Tools` als `McpToolDescriptor`-Record:** Name, Beschreibung und rohes `inputSchema` (JSON-String) genügen, um daraus SK-Funktionen zu bauen.
- **Gotchas:**
  - `Name` ist gleichzeitig Anzeigename **und** geplanter SK-Pluginname-Präfix (2.6) – bei Sonderzeichen im Namen muss 2.6 normalisieren.
  - Die MCP-Werkzeugnamen sind innerhalb eines Servers eindeutig, **über** Server hinweg aber nicht → Kollisionen erst durch das Präfix im Plugin-Namen gelöst.

### [2026-11-07] 2.2 – `SystemInfoPlugin` (Betriebssystem, CPU, Arbeitsspeicher)
- **Status:** ✅
- **Dateien:**
  - `src/Core/Models/SystemInfo.cs` (neu – `SystemOsInfo`, `SystemCpuInfo`, `SystemMemoryInfo`)
  - `src/Core/Plugins/BuiltIn/SystemInfoPlugin.cs` (neu – `get_operating_system`, `get_cpu_info`, `get_memory_info`)
  - `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs` (neue Konstante `SystemInfoPluginName = "SystemInfo"`, Plugin in `Create`)
  - `tests/AvaloniaAgentWorkspace.Tests/BuiltInPluginTests.cs` (4 neue Tests, Factory-Test auf 4 Plugins erweitert)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (34/34 grün) · `get_cpu_info` wird über `Kernel.InvokeAsync` aufgerufen (echte SK-Bindung, ohne LLM)
- **Entscheidungen:**
  - **Keine WMI/`PerformanceCounter`/`System.Management`:** Das Plugin nutzt nur BCL-APIs (`RuntimeInformation`, `Environment`, `GC`) – dadurch plattformübergreifend, testbar ohne Administrationsrechte und ohne zusätzliche NuGet-Pakete.
  - **Strukturierte Rückgaben statt Strings:** Die Plugins liefern `sealed record`-Typen aus `Core.Models`; SK serialisiert sie für das Modell, das UI kann sie später direkt binden.
  - **Prozessorname nur best effort:** Windows über die Umgebungsvariable `PROCESSOR_IDENTIFIER`, Linux über `/proc/cpuinfo`; auf anderen Plattformen `null` statt Exception.
- **Gotchas:**
  - `Environment.WorkingSet` und `GC.GetTotalMemory(false)` sind **prozessbezogen**, nicht systemweit – für „freier RAM des Rechners“ wäre `GC.GetGCMemoryInfo().TotalAvailableMemoryBytes` die einzige portable Näherung.
  - `PROCESSOR_IDENTIFIER` enthält auf Windows die Family/Model-Kennung, nicht den Marketing-Namen; das ist für den Agenten ausreichend, aber kein Ersatz für WMI.

### [2026-11-07] 2.1 – Built-in Semantic-Kernel-Plugins: Time, FileIO, Http
- **Status:** ✅
- **Dateien:**
  - `src/Core/Plugins/BuiltIn/TimePlugin.cs` (neu – `get_current_time`, `get_current_date`, `get_current_weekday`)
  - `src/Core/Plugins/BuiltIn/FileIOPlugin.cs` (neu – `read_text`, `write_text`, `list_files`, `path_exists`, `delete_file`, sandboxed)
  - `src/Core/Plugins/BuiltIn/HttpPlugin.cs` (neu – `http_get`, nur GET/http/https, Ergebnis gekürzt)
  - `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs` (neu – Factory + Namenskonstanten + Workspace-Auflösung)
  - `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs` (registriert die Plugins beim Erzeugen von `ISemanticKernelService`)
  - `tests/AvaloniaAgentWorkspace.Tests/BuiltInPluginTests.cs` (neu – 19 Tests)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (30/30 grün) · ein Test ruft `get_current_time` über `Kernel.InvokeAsync` auf (also echte SK-Funktionsbindung, ohne LLM)
- **Entscheidungen:**
  - **Eigene Implementierung statt NuGet `Microsoft.SemanticKernel.Plugins.Core`:** Das Paket ist experimentell/archiviert, und sein `FileIOPlugin` hat **keine** Sandbox-Wurzel – das Modell könnte beliebig im Dateisystem lesen/schreiben. Eigene Plugins kosten keine zusätzliche Abhängigkeit und erlauben eine harte Grenze.
  - **Sandbox:** `FileIOPlugin` ist auf `{Datenverzeichnis}/workspace` (Default `%APPDATA%\AvaloniaAgentWorkspace\workspace`) begrenzt. `..`-Ausbrüche und absolute Pfade außerhalb → `UnauthorizedAccessException`. Verzeichnisse werden nie gelöscht (`delete_file` lehnt sie ab).
  - **Zeitzonen:** IANA- (`Europe/Berlin`) und Windows-IDs (`W. Europe Standard Time`) werden über `TryConvertIanaIdToWindowsId` / `TryConvertWindowsIdToIanaId` gegenseitig aufgelöst. Unbekannte Zone oder Kultur → `ArgumentException`, **kein** stiller Fallback auf Lokalzeit.
  - **HTTP:** nur GET, nur `http`/`https`, 30 s Timeout, Antwort auf `MaxCharacters = 200_000` gekürzt (Kontextschutz). `HttpClient` ist injizierbar (Testbarkeit), sonst eigener Client mit `IDisposable`.
  - **Registrierung im DI-Factory-Lambda:** Die Plugins entstehen zusammen mit dem `SemanticKernelService`, damit `RegisteredPlugins` ab Start gefüllt ist – der Kernel selbst (und damit das LLM) bleibt weiterhin lazy.
  - **Keine neuen NuGet-Pakete.**
- **Gotchas:**
  - `TimeZoneInfo.FindSystemTimeZoneById` kennt auf Linux/macOS keine Windows-IDs und umgekehrt → `.NET 8+` nutzt `TimeZoneInfo.TryFindSystemTimeZoneById` plus ID-Konvertierung statt Exception-Pfad.
  - `Path.Combine(root, @"C:\Windows\x")` liefert **den absoluten Pfad** statt zu werfen → die Sandbox-Prüfung muss auf dem `Path.GetFullPath`-Ergebnis laufen, mit `OrdinalIgnoreCase` auf Windows und `Ordinal` sonst.
  - `list_files` ist bewusst **nicht** rekursiv (Kontextschutz) – für Unterordner muss der Pfad explizit übergeben werden.
  - SK-Plugin-Tests brauchen kein laufendes LLM: `Kernel.CreateBuilder().Build()` + `kernel.Plugins.AddFromObject(...)` + `InvokeAsync` funktionieren offline.

### [2026-11-07] 1.12 – App-Icon + finale Startgröße
- **Status:** ✅
- **Dateien:**
  - `tools/New-AppIcon.ps1` (neu – reproduzierbarer ICO-Generator, GDI+)
  - `src/App/Assets/app.ico` (neu – 9 Auflösungen: 16/20/24/32/40/48/64/128/256)
  - `src/App/Assets/avalonia-logo.ico` (gelöscht – Template-Asset)
  - `src/App/Views/MainWindow.axaml` (`Icon="/Assets/app.ico"`, Startgröße 1280×800, `MinWidth`/`MinHeight`, `WindowStartupLocation`)
  - `src/App/AvaloniaAgentWorkspace.App.csproj` (`<ApplicationIcon>Assets\app.ico</ApplicationIcon>`)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (11/11 grün) · ICO-Container programmatisch geprüft (9 Einträge, alle `bpp=32`, alle PNG-codiert) · 256-px-Frame visuell geprüft
- **Entscheidungen:**
  - **Icon als Skript, nicht als Design-Datei:** `tools/New-AppIcon.ps1` erzeugt das ICO aus Code – dadurch versionskontrollierbar, ohne Farbverlaufs-Editor reproduzierbar und ohne binäre Fremdquelle.
  - **Design:** abgerundete Platte mit Indigo→Violett-Verlauf (Indigo 600 → Violet 500), darauf ein weißes Hub-and-Spoke-Glyph (Kern + 3 Satelliten) als Symbol für Agent-Verknüpfung.
  - **Zwei Icon-Ebenen:** `Icon=` am `Window` (Titelleiste/Taskleiste zur Laufzeit) **und** `<ApplicationIcon>` in der `.csproj` (Icon der `.exe` im Explorer) – beides nötig, sie bedingen einander nicht.
  - **Startgröße 1280×800** (statt 1100×700) bei `MinWidth=960`/`MinHeight=640` und `WindowStartupLocation="CenterScreen"` – passt zum SplitView-Layout (220 px Pane + Inhaltsbereich) und bleibt auf 1366×768-Displays vollständig sichtbar.
- **Gotchas:**
  - **PowerShell 5.1:** `$PSScriptRoot` ist **leer**, während Parameter-Defaults ausgewertet werden → Default-Pfade im Skriptrumpf auflösen, nicht im `param()`-Block.
  - **`System.Drawing.Icon.ToBitmap()` wirft `ArgumentOutOfRangeException`** bei PNG-codierten 256-px-ICO-Einträgen (GDI+-Limitierung). Zum Prüfen/Vorschau den ICO-Container manuell mit `BitConverter` parsen und die PNG-Bytes des Frames in eine temporäre Datei schreiben.
  - **ICO-Format:** Einträge ≥ 256 px müssen im Dimensions-Byte `0` tragen (nicht `256`); Einträge als PNG zu speichern ist ab Vista erlaubt und spart deutlich Größe (18 KB für 9 Auflösungen).
  - **Optische Zentrierung:** Ein Glyph mit 1 Knoten oben und 2 unten wirkt nach oben verschoben – der Bounding-Box-Schwerpunkt liegt `0.25 × orbit` über der Plattenmitte, daher `centerY = center + orbit * 0.25`.
- **Neue Pakete:** keine

### [2026-11-07] 1.3/1.6/1.7/1.9/1.10/1.11 – App-Shell, Navigation, i18n im UI
- **Status:** ✅
- **Dateien:** → erledigt am 2026-11-07
  - `src/App/App.axaml.cs` (DI-Container, `LocalizationLocator`-Init, Theme-Anwendung)
  - `src/App/Localization/LocalizeExtension.cs` (`{loc:Localize …}` + `LocalizedText`)
  - `src/App/ViewModels/MainViewModel.cs`, `NavigationItem.cs` (inkl. `PlaceholderViewModel`), `SettingsViewModel.cs`
  - `src/App/Views/MainWindow.axaml(.cs)`, `PlaceholderView.axaml(.cs)`, `SettingsView.axaml(.cs)`
  - `src/Core/Localization/LocalizationService.cs` (weak `CultureChanged`, `GetCatalog`)
  - `src/Core/Localization/Lang/{en,de}.json` (Theme-Keys)
  - `tests/AvaloniaAgentWorkspace.Tests/LocalizationTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (11/11 grün)
- **Entscheidungen:**
  - **Kein Service-Locator im UI:** `MainWindow` hat einen DI-Konstruktor; `MainViewModel`/`SettingsViewModel` sind Singletons im Container.
  - **MarkupExtension + DI:** MarkupExtensions können keinen Container auflösen → statischer `LocalizationLocator.Current`, gesetzt beim App-Start, `null` im Designer (dann Fallback: Key als Text).
  - **Live-Sprachwechsel:** `LocalizeExtension.ProvideValue` liefert eine `Binding` auf ein `LocalizedText`-Objekt (INPC). Ein `IObservable`/`IBinding`-Ansatz ist in **Avalonia 12 nicht mehr möglich** (siehe Gotchas).
  - **`CultureChanged` als schwaches Event** (Liste von `WeakReference`): verhindert, dass pro View-Instanz Handler im Singleton-Dienst hängen bleiben.
  - **Settings-UI** schaltet Sprache (ComboBox) und Theme (RadioButtons) sofort um und persistiert in `appsettings.user.json`.
  - Platzhalter-Bereiche teilen sich `PlaceholderViewModel` + `PlaceholderView`; `ViewLocator` löst per Namenskonvention auf.
- **Gotchas:**
  - `IBinding`, `InstancedBinding`, `IAvaloniaObject` und `MarkupExtensionReturnTypeAttribute` existieren in Avalonia 12 **nicht** mehr → MarkupExtension muss ein `Binding` (Namespace `Avalonia.Data`) zurückgeben.
  - `Design.DataContext` nur nutzen, wenn das VM einen parameterlosen Konstruktor hat – bei DI-VMs entfällt es (sonst Compilerfehler im XAML-Compiler).
  - `IClassicDesktopStyleApplicationLifetime.ShutdownRequested` zum `Dispose()` des `ServiceProvider`.
  - Symbol-Glyphen brauchen `FontFamily="{StaticResource SymbolThemeFontFamily}"`, sonst rendert nichts.
- **Folgetasks:** 1.12 (finales App-Icon) neu in `plan.md` aufgenommen.

### [2026-11-07] 1.1 – Solution + Projekte
- **Status:** ✅
- **Dateien:** `AvaloniaAgentWorkspace.slnx`, `src/Core/AvaloniaAgentWorkspace.Core.csproj`, `src/App/**`, `tests/AvaloniaAgentWorkspace.Tests/**`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen, 0 Fehler)
- **Entscheidungen:** Lösung als **`.slnx`** (SDK 10 erzeugt standardmäßig das neue XML-Format) · Avalonia 12.1.5 statt 11.x (aktuell installierbar) · `net9.0` als Target · MVVM-Template mit CommunityToolkit
- **Gotchas:** Build-Kommandos müssen `AvaloniaAgentWorkspace.slnx` verwenden – `AvaloniaAgentWorkspace.sln` existiert nicht · Templates waren nicht installiert (`dotnet new install Avalonia.Templates`), Template-Default ist `net10.0`, daher `-f net9.0` explizit nötig

### [2026-11-07] 1.2 – NuGet-Pakete
- **Status:** ✅
- **Dateien:** `src/Core/…Core.csproj`, `src/App/…App.csproj`
- **Verifikation:** Restore + Build ✅
- **Neue Pakete:** `Microsoft.SemanticKernel` 1.82.0 · `Microsoft.SemanticKernel.Connectors.OpenAI` 1.82.0 (LM Studio ist OpenAI-kompatibel) · `Microsoft.Extensions.DependencyInjection(.Abstractions)` 10.0.14 · `Microsoft.Extensions.Logging.Abstractions` 10.0.14 · `Microsoft.Extensions.Logging.Debug` 10.0.14
- **Entscheidungen:** Paketversionen 10.0.14 stammen aus der installierten Shared-Framework-Linie; bewusst kein `Microsoft.Extensions.Hosting` (schlanker Start)

### [2026-11-07] 1.4 – Semantic-Kernel-Service
- **Status:** 🧪 (Build grün, Live-Verbindung zu LM Studio noch nicht verifiziert)
- **Dateien:** `src/Core/Interfaces/ISemanticKernelService.cs`, `src/Core/Services/SemanticKernelService.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`
- **Verifikation:** `dotnet build` ✅ · manuell: offen (LM Studio muss laufen)
- **Entscheidungen:** `Kernel` wird **lazy** gebaut und über `ResetKernel()` verworfen, damit Einstellungsänderungen ohne Neustart greifen · `FunctionChoiceBehavior.Auto(autoInvoke: true)` für Tool-Calling · Endpoint/Modell/Key kommen aus `AppSettings`
- **Gotchas:** `Lock` (System.Threading.Lock, .NET 9) statt `object` für Kernel-Aufbau · Streaming nutzt `IAsyncEnumerable<string>` mit `[EnumeratorCancellation]`

### [2026-11-09] UI-Nav – Telegram als Unterpunkt der Einstellungen
- **Status:** ✅
- **Dateien:** `src/App/Views/MainWindow.axaml`, `src/Core/Localization/Lang/de.json`, `src/Core/Localization/Lang/en.json`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (832/832) · `tools/Test-Localization.ps1` ✅ (EXIT 0) · manuell per Screenshot: *Einstellungen* ist aufgeklappt, *Allgemein* zeigt die Einstellungsseite, *Telegram* ist Unterpunkt
- **Entscheidungen:** Der Eintrag *Einstellungen* ist jetzt ein **reiner Container** ohne `Content`; die Settings-View hängt am Kind *Allgemein*, die Telegram-View am Kind *Telegram*. Grund: Ein Eltern-Item mit eigenem `Content` kollabiert beim Auswählen den Unterbaum (PleasantUI toggelt `IsExpanded` bei Items mit Kindern), der Unterpunkt wäre also nach jedem Klick auf *Einstellungen* verschwunden. Beide Kinder unterliegen weiter `SettingsPage`/`TelegramPage` in `MainViewModel` – dort war keine Änderung nötig. Neuer i18n-Key `Nav.Settings.General` in beiden Katalogen.
- **Gotchas:** `NavigationViewItem` erbt von `TreeViewItem`; Kinder werden als normale `Items` im XAML notiert, `IsExpanded="True"` klappt sie beim Start auf. Aufklappen selektiert automatisch das **erste Kind**. Unterpunkte rendern kein `Icon` und brauchen `Header` **und** `Title`. Siehe `.github/skills/avalonia-agent-workspace/SKILL.md` (Gotchas → Navigation).

### [2026-11-07] 1.5 – Core-Modelle
- **Status:** ✅
- **Dateien:** `src/Core/Models/AgentConfig.cs`, `PluginMetadata.cs`, `ChatMessageModel.cs`, `PromptTemplate.cs`
- **Verifikation:** `dotnet build` ✅
- **Entscheidungen:** Alle Modelle `sealed`, mutable Properties (JSON-Roundtrip, Bindings) · `ChatRole`/`PluginSource` als Enums statt Strings · `ToolCallRecord` als `record` (immutable Wertobjekt)

### [2026-11-09] BUG-Start – Zirkuläre DI-Abhängigkeit blockierte den Start
- **Status:** ✅
- **Dateien:** `src/Core/Services/TriggerRunner.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`
- **Verifikation:** `dotnet build` ✅ (0 Fehler, 115 Warnungen) · `dotnet test` ✅ (832/832) · manuell: App zeigt das Hauptfenster (`Agentic Framework`) nach ~4 s
- **Ursache:** `ISemanticKernelService` registriert sein `SchedulingPlugin` mit `ITriggerService` → `ITriggerScheduler` → `ITriggerRunner` → zurück zu `ISemanticKernelService`. `Microsoft.Extensions.DependencyInjection` erkennt diesen Singleton-Zyklus **nicht** (die Auflösung wandert über `StackGuard.RunOnEmptyStack` auf einen Pool-Thread und blockiert dort), also hing der UI-Thread endlos: kein Fenster, keine Exception, kein Log, ~0 % CPU. Eingeführt mit dem Trigger-Feature (`3b2c966`), unabhängig von Telegram.
- **Entscheidungen:** Rückkante am `TriggerRunner` aufgelöst: Konstruktor nimmt jetzt `Func<ISemanticKernelService>`, die DI-Registrierung liefert `() => sp.GetRequiredService<ISemanticKernelService>()`. Der Kernel wird erst beim ersten Lauf geholt; kein Verhalten ändert sich, der Zyklus ist weg. Alternative (lazy `ITriggerService` im Plugin) hätte die Signatur von `BuiltInPlugins.Create` und `SchedulingPlugin` ändern müssen.
- **Gotchas:** Diagnose nur mit Managed-Stack möglich — `dotnet run` gibt ausschließlich Build-Ausgabe aus. `dotnet tool install -g dotnet-stack`, dann `dotnet-stack report -p <pid>`; die Datei ist **UTF-16**. Wiederholte `AddCoreServices+<>c.<AddCoreServices>b__0_N`-Frames im UI-Thread-Stapel = DI-Zyklus. Siehe auch `.github/skills/avalonia-agent-workspace/SKILL.md` (Gotchas → DI).

### [2026-11-07] 1.8 – Lokalisierungs-Grundgerüst
- **Status:** ✅
- **Dateien:** `src/Core/Interfaces/ILocalizationService.cs`, `src/Core/Localization/{LocalizationService,LocalizationOptions,LocalizationLocator}.cs`, `src/Core/Localization/Lang/{de,en}.json`, `src/Core/Settings/AppSettings.cs`, `src/Core/Services/AppSettingsService.cs`
- **Verifikation:** `dotnet build` ✅; Sprachtests folgen mit 1.11
- **Entscheidungen:** **JSON** statt `.resx` (diff-freundlich, kein Designer, Override-Verzeichnis für Nutzer-Übersetzungen) · Ressourcen als `EmbeddedResource` mit Prefix `AvaloniaAgentWorkspace.Core.Localization.Lang.` · Key-Schema `Area.SubArea.Key` · Fallback-Kette gespeicherte Sprache → System → `en` · `SetCulture` feuert `PropertyChanged("Item[]")`, damit Avalonia-Indexer-Bindings neu auswerten
- **Gotchas:** Statische Anonyme Funktionen dürfen keine lokalen Variablen capturen (CS8820) – bei `FirstOrDefault(...)` auf `static` achten · `LocalizationLocator` ist die Brücke für die spätere `LocalizeExtension` (kein DI im MarkupExtension-Konstruktor)

### [2026-11-29] UPDATE-RELEASE-NOTES – Release-Notizen vor der Installation
- **Status:** ✅
- **Dateien:** `src/Core/Services/GitHubReleaseNotesClient.cs`, `src/Core/Updates/UpdateCheckResult.cs`, `src/Core/Updates/UpdateFeedSettings.cs`, `src/App/Services/VelopackUpdateInstaller.cs`, `src/App/ViewModels/UpdateDialogViewModel.cs`, `src/App/Views/UpdateDialogWindow.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/GitHubReleaseNotesClientTests.cs`, `tests/AvaloniaAgentWorkspace.Tests/UpdateServiceTests.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx --no-restore` ✅ (0 Warnungen/0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx --no-build` ✅ (1392 Tests) · `tools/Test-Localization.ps1` ✅ (1104 Schlüssel je Katalog). Das öffentliche GitHub-Repository ist erreichbar; aktuell gibt es dort noch keine Releases, daher war keine Live-Dialogprüfung mit echten Notes möglich.
- **Entscheidungen:** Die Notizen werden über die öffentliche GitHub-API für exakt das Velopack-Tag `v{version}` geladen und als Markdown im scrollbar begrenzten Dialog gerendert. Fehlende Notes oder API-/Netzwerkfehler verhindern das Update nicht; stattdessen wird ein lokalisierter Hinweis gezeigt und der Fehler protokolliert. Die bestehende Velopack-Feed-URL bleibt unverändert.
- **Gotchas:** Das GitHub-Repository muss ein Release für das passende Tag veröffentlichen; ein fehlendes Release liefert HTTP 404. `dotnet run` ist kein Velopack-Build und öffnet den Dialog nicht.
- **Neue Pakete:** Keine.

### [2026-11-29] 8.4 – Lokale Wissensbasis (RAG ohne Server)
- **Status:** ✅
- **Dateien:** `src/Core/Rag/{RagChunk,RagDocument,RagIndex,RagDocumentInfo,RagSearchHit,RagIndexResult,TextChunker,TextFileReader,VectorMath,VectorCodec,RagIndexStore}.cs` (neu), `src/Core/Interfaces/{IEmbeddingService,IRagService}.cs` (neu), `src/Core/Services/{RagService,ProviderEmbeddingService,NullEmbeddingService}.cs` (neu), `src/Core/Plugins/BuiltIn/KnowledgePlugin.cs` (neu), `src/Core/Plugins/BuiltIn/BuiltInPlugins.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/Core/Settings/AppSettings.cs` (`EmbeddingModel`), `src/App/ViewModels/{KnowledgeDocumentItem,SettingsViewModel}.cs`, `src/App/Views/SettingsView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/{RagTests,BuiltInPluginTests}.cs`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx --no-restore` ✅ (0 Warnungen/0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1409 Tests, davon 17 neue) · `tools/Test-Localization.ps1` ✅ (1131 Schlüssel je Katalog, 750 referenziert)
- **Entscheidungen:** Kein Vector-Store-Paket: die Semantic-Kernel-Connectoren (`InMemory`, `SqliteVec`) existieren ausschließlich als `1.74.0-preview` und ziehen `sqlite-vec` 0.1.7-alpha bzw. `VectorData.Abstractions` 10.1.0, während SK selbst stabil auf 1.82 läuft. Stattdessen ein eigener Index in Core: `TextChunker` (absatzbewusst, 1200 Zeichen, 200 Overlap), `VectorCodec` (base64 über float32) und Kosinus-Suche über alle Chunks – bei Workspace-Größe schneller als jeder Roundtrip und ohne native Abhängigkeit (der CI-Job läuft auf Linux). Embeddings kommen über `ProviderEmbeddingService` vom aktiven Provider (`AppSettings.EmbeddingModel`, LM Studio/Ollama `/v1`), damit es keine zweite Netzwerk-Konfiguration gibt. Der Index liegt als `rag-index.json` im Datenverzeichnis und wird atomar über `.tmp` geschrieben; unveränderte Dateien werden über Größe + Änderungszeit übersprungen. Fehlt das Embedding-Modell, meldet `NullEmbeddingService`/`IsAvailable == false` einen lokalisierten Hinweis statt einer Ausnahme.
- **Gotchas:** Die Indexdatei kann im indexierten Ordner liegen – `RagService` überspringt deshalb `StorePath` und `StorePath.tmp`, sonst indexiert sich der Index selbst und jede Speicherung erzeugt einen neuen Lauf. `OpenAITextEmbeddingGenerationService` ist in SK 1.82 als veraltet markiert (`CS0618`, im CI Warnung-als-Fehler) → `OpenAIClient` + `AsIEmbeddingGenerator()` verwenden; der Connector hat **keine** Custom-Endpoint-Überladung für den Generator. Das Testprojekt referenziert nur `Core`/`Telegram`, die Einstellungsseite bleibt daher ohne eigene Tests; die Engine ist vollständig in Core abgedeckt.
- **Neue Pakete:** Keine (`Microsoft.Extensions.AI.OpenAI` kommt transitiv über den OpenAI-Connector).

### [2026-11-29] SA.4 – Subagenten im Agent-Editor freigeben
- **Status:** ✅
- **Dateien:** `src/Core/Models/{SubagentLimits,AgentSubagentIssue}.cs` (neu), `src/Core/Services/{AgentSubagentValidator,AgentFunctionSelector}.cs` (neu), `src/Core/Services/SemanticKernelService.cs`, `src/App/ViewModels/{AgentItemViewModel,AgentEditorViewModel,SubagentTargetOption}.cs`, `src/App/Views/AgentEditorView.axaml`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/AgentSubagentSettingsTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx --no-restore` ✅ (0 Warnungen/0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1423 Tests, davon 14 neue) · `tools/Test-Localization.ps1` ✅ (756 referenzierte Schlüssel)
- **Entscheidungen:** Delegation ist **opt-in**: `AgentFunctionSelector.IsPluginVisible` filtert `SubAgent` aus der Funktionsauswahl, solange `AllowedSubagentIds` leer ist – das Modell sieht die Werkzeuge dann gar nicht, statt bei jedem Versuch einen Fehler zu bekommen. Der Filter sitzt bewusst in Core und ist SK-frei, damit die Regel ohne Kernel testbar bleibt; die Kernel-Registrierung bleibt prozessweit. Grenzen und Meldungen liegen in `SubagentLimits`/`AgentSubagentValidator`, damit Editor, Selbstkonfiguration und Tests dieselbe Definition nutzen. Die Ziel-Auswahl sind Checkboxen über alle Agenten (der eigene ist erlaubt, Tiefe und Budget deckeln das), Änderungen persistieren sofort.
- **Gotchas:** `NumericUpDown` begrenzt die Eingabe bereits und `ToModel` clampt zusätzlich – Validierungswarnungen erscheinen deshalb vor allem bei importierten Agenten-Karten oder handbearbeiteten JSON-Dateien. Verwaiste IDs werden gemeldet, **nicht** automatisch entfernt. `SubAgent` bleibt in `BuiltInPlugins.KnownNames`, sonst würden Agenten-Karten den Plugin-Namen als unbekannt markieren.
- **Neue Pakete:** Keine.

### [2026-11-29] 8.1 – Workflows (Agenten als Pipeline)
- **Status:** ✅
- **Dateien:** `src/Core/Workflows/{WorkflowDefinition,WorkflowRunStatus,WorkflowStepResult,WorkflowRunResult,WorkflowStepUpdate,WorkflowIssue,WorkflowPromptComposer,WorkflowValidator,WorkflowService,JsonWorkflowStore}.cs` (neu), `src/Core/Interfaces/{IWorkflowStore,IWorkflowService}.cs` (neu), `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `src/App/ViewModels/{WorkflowsViewModel,WorkflowItemViewModel,WorkflowStepItemViewModel,WorkflowResultItemViewModel,AgentChoiceOption}.cs` (neu), `src/App/Views/WorkflowsView.axaml`(+`.cs`) (neu), `src/App/ViewModels/MainViewModel.cs`, `src/App/Views/MainWindow.axaml`, `src/App/App.axaml.cs`, `src/Core/Localization/Lang/{de,en}.json`, `tests/AvaloniaAgentWorkspace.Tests/WorkflowTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx --no-restore` ✅ (0 Warnungen/0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1435 Tests, davon 12 neue) · `tools/Test-Localization.ps1` ✅ (772 referenzierte Schlüssel)
- **Entscheidungen:** Eine Pipeline, kein Graph: `WorkflowDefinition` ist eine geordnete Liste von Schritten, jeder Schritt ist **ein** `SendAsync` an seinen Agenten. Der Prompt entsteht in `WorkflowPromptComposer` mit den Platzhaltern `{input}`/`{previous}`; benutzt ein Schritt keinen davon, wird die Eingabe (erster Schritt) bzw. das vorherige Ergebnis angehängt – sonst würde eine einfache Anweisung die Daten nie sehen. Ein fehlgeschlagener Schritt bricht den Lauf ab und markiert die restlichen als `Skipped`, damit kein halbwahres Ergebnis weiterläuft. Grenzen (max. 8 Schritte) und Meldungen liegen in `WorkflowValidator`; gespeichert wird `workflows.json` atomar über `.tmp`.
- **Gotchas:** `IAgentConfigStore.AgentsChanged` kommt vom Thread-Pool – die Seite marshallt den Neuaufbau über `IUiThreadDispatcher`, sonst kracht die Bindung. Der Agenten-Picker nutzt `SelectedItem` auf `AgentChoiceOption` (kein Index-Binding), weil die Liste bei jeder Agentenänderung neu aufgebaut wird; die Auswahl wird über `AgentId` wiederhergestellt. `WorkflowsView` liegt wie alle Seiten als Instanz in `NavigationViewItem.Content`; fehlt der Eintrag in `MainViewModel`, startet der DI-Container nicht.
- **Neue Pakete:** Keine.

### [2026-11-29] PA.1 – Beitrags-Vertrag für Plugin-Agenten
- **Status:** ✅
- **Dateien:** `src/Core/Plugins/Contracts/{IPluginAgentProvider,PluginAgentDefinition,PluginAgentContext,PluginAgentContextStrategy,PluginAgentFunction,PluginDataQuery,PluginDataItem,PluginDataResult}.cs` (neu), `tests/AvaloniaAgentWorkspace.Tests/PluginAgentContractTests.cs` (neu)
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx --no-restore` ✅ (0 Warnungen/0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx --filter PluginAgentContractTests` ✅ (7 Tests) · `tools/Test-Localization.ps1` ✅ (unverändert, keine neuen Texte)
- **Entscheidungen:** Der Vertrag ist bewusst **datengetrieben**: eine `PluginAgentDefinition` beschreibt Id, Prompt, Funktionsauswahl (`null` = alle), Icon-Key, Sortierung, Tags und die `PluginAgentContextStrategy`; Inhalte werden nie in den Systemprompt eingebettet, der Default `OnDemand` erzwingt den Abruf über Werkzeuge. `PluginAgentFunction` trägt Rolle (`Search`/`Get`/`Action`) plus Deckel (`DefaultLimit`, `SnippetLength`), damit der Host die Grenzen kennt, bevor ein Plugin sie selbst setzt. `PluginDataQuery`/`PluginDataResult` liefern nur kompakte Treffer (`Id`, `Titel`, `Auszug`) und melden `Truncated`, statt stillschweigend zu kürzen. Keine Avalonia-, Semantic-Kernel- oder Host-Service-Typen im Vertrag – damit bleibt Core UI-frei und ein Plugin ohne Host-Referenz kompilierbar.
- **Gotchas:** Der Test `Contracts_ReferenceNoUiOrKernelTypes` prüft Namensräume gegen Präfixe; `StartsWith("Avalonia")` traf auch `AvaloniaAgentWorkspace.Core` – deshalb wird auf `"Avalonia."` (mit Punkt) geprüft. MEF-Komposition im Test läuft über ein `AssemblyCatalog` der Test-Assembly, damit die Kontraktidentität dieselbe bleibt.
- **Neue Pakete:** Keine.

### [2026-11-29] UPDATE-GH-RELEASE – Updater auf GitHub-Releases umgestellt
- **Status:** ✅
- **Dateien:** `src/Core/Updates/UpdateFeedSettings.cs`, `src/App/Services/VelopackUpdateInstaller.cs`, `.github/workflows/release.yml` (Kommentar), `.github/skills/avalonia-agent-workspace/SKILL.md`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx --no-restore` ✅ (0 Warnungen/0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1442 Tests) · Paketierung über `tools/Pack-Release.ps1` ✅ (siehe Folgeeintrag)
- **Entscheidungen:** Der Update-Check nutzt jetzt `GithubSource` gegen `UpdateFeedSettings.ReleaseRepositoryUrl` (`https://github.com/furesoft/agentic-framework`, ohne Token, weil das Repository öffentlich ist). Damit fallen Update-Quelle und Release-Notizen auf denselben Host – der alte Weg über `SimpleWebSource` zeigte auf den statischen Forgejo-Feed, der anonym nur `403`/`404` lieferte. `FeedUrl`/`DefaultFeedUrl` sind ersatzlos entfallen, damit keine zweite, tote Feed-Konfiguration übrig bleibt; neu ist `IncludePrerelease` (Default `false`), sodass eine stabile Installation nicht versehentlich auf eine Vorabversion springt.
- **Gotchas:** `GithubSource` liest ausschließlich **veröffentlichte** Releases (keine Drafts); der Workflow veröffentlicht mit `vpk upload github --publish --merge`. Ein `accessToken: null` funktioniert nur für öffentliche Repositories und unterliegt dem anonymen Rate-Limit (60 Anfragen/Stunde). Channel (`win`) muss weiter zu `vpk pack --channel` passen.
- **Neue Pakete:** Keine (`Velopack` war bereits referenziert).

### [2026-11-29] BUG-DI-SUBAGENT – Startblocker durch DI-Zyklus
- **Status:** ✅
- **Dateien:** `src/Core/Services/SubagentService.cs`, `src/Core/DependencyInjection/CoreServiceCollectionExtensions.cs`, `tests/AvaloniaAgentWorkspace.Tests/CoreServiceGraphTests.cs` (neu), `.github/skills/avalonia-agent-workspace/SKILL.md`
- **Verifikation:** `dotnet build AvaloniaAgentWorkspace.slnx` ✅ (0 Warnungen/0 Fehler) · `dotnet test AvaloniaAgentWorkspace.slnx` ✅ (1444 Tests) · App-Start manuell ✅ (Fenstertitel „Agentic Framework" erscheint, Prozess reagiert)
- **Entscheidungen:** Ursache war ein Zyklus zwischen zwei Singletons: der Kernel-Factory reicht `ISubagentService` an `BuiltInPlugins.Create`, und `SubagentService` verlangte den Kernel direkt. Microsoft DI erkennt das nicht, sondern blockiert den auflösenden Thread dauerhaft (`StackGuard.RunOnEmptyStack` + `WaitOne`) – die App startete ohne Fenster, ohne Log, ohne Crash. `SubagentService` bekam einen zweiten Konstruktor mit `Func<ISemanticKernelService>`; die DI-Registrierung nutzt ihn, Tests und direkte Aufrufer behalten den bisherigen. `CoreServiceGraphTests` sichert die Startkette (Kernel, RAG, Workflows, Store) mit 30-s-Limit ab, damit ein künftiger Zyklus als Testfehler statt als stiller Hänger auffällt.
- **Gotchas:** Ein **aktivierter Start-Trigger** forderte den Kernel auf einem Worker-Thread an, während der UI-Thread ihn für den Chat auflöste – das verbreiterte das Zeitfenster und machte den Fehler reproduzierbar. `AddCoreServices()` allein genügt im Test nicht: einige Dienste verlangen `ILogger<T>` zwingend, deshalb registriert der Test `NullLoggerFactory`/`NullLogger<>`. Der Container ist **nur asynchron** entsorgbar (`DynamicPluginLoader` ist `IAsyncDisposable`), sonst wirft `Dispose()`.
- **Neue Pakete:** Keine.

<!--
TEMPLATE – pro abgeschlossenem Task ein Block:

### [YYYY-MM-DD] X.Y – Titel
- **Status:** ✅
- **Dateien:** `src/Core/...`, `src/App/Views/...`
- **Verifikation:** `dotnet build` ✅ · `dotnet test` ✅ (12 Tests) · manuell: Sprachwechsel de→en
- **Entscheidungen:** JSON-Resources statt .resx (diff-freundlich, kein Designer nötig)
- **Gotchas:** `LocalizeExtension` muss `ProvideValue` bei Culture-Wechsel erneut auslösen → über `Binding` auf `LocalizationService.CurrentCulture`
- **Folgetasks:** siehe plan.md

-->
