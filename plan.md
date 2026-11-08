# Master-Implementierungsplan: Avalonia AI-Agent Workspace

**Target:** C# .NET 10 (`net10.0`), Avalonia UI, Semantic Kernel, mehrere Modell-Provider (LM Studio, OpenRouter, Ollama, OpenAI-kompatibel) → siehe *Phase MP*
**UI-Framework:** **PleasantUI** 5.2.2 (Avalonia 12, Theme + Controls) – verbindlich für alle Views
**UI-Sprachen:** Deutsch + Englisch (erweiterbar) · **Versionierung:** GitVersion · **Distribution:** Velopack

> ⚠️ **Dieses Dokument enthält ausschließlich OFFENE Arbeit.**
> Erledigte Tasks werden hier gelöscht und in [`implemented.md`](./implemented.md) dokumentiert.

---

## 🔄 Workflow-Regeln (verbindlich für die KI)

| ID | Regel |
|----|-------|
| **W1** | **Single Source of Truth:** `plan.md` = offene Tasks. Nach Implementierung **und** grünem Build/Test: Task-Zeile hier entfernen, Eintrag in `implemented.md` anlegen. |
| **W2** | **implemented.md-Format:** Datum · Task-ID · Titel · geänderte Dateien · Verifikation (Build/Test/manuell) · Entscheidungen & Gotchas. |
| **W3** | **Keine Duplikate:** In `plan.md` stehen nur Task + Akzeptanzkriterium, keine Implementierungsdetails. |
| **W4** | **Wissen sichern:** Neue Erkenntnisse (Gotchas, Befehle, API-Eigenheiten) sofort in die passende Skill-/Instruction-Datei schreiben. |
| **W5** | **Token sparen:** Vor Code-Exploration `implemented.md` + `.github/skills/**` + `.github/instructions/**` lesen. Antworten kurz halten. |
| **W6** | **i18n ist Pflicht:** Kein sichtbarer Text als Literal in `.axaml`/`.cs`. Immer Resource-Key verwenden. |
| **W7** | **Commit pro Feature:** Nach jedem abgeschlossenen Feature (Build/Test grün) ein sauberer Commit im **Conventional-Commit-Format** (`feat(core): …`). Code- und Doku-Änderungen desselben Features gehören in denselben Commit. Keine `wip`-Commits. |
| **W8** | **Leere Phasen entfernen:** Hat eine Phase in dieser Datei keine offenen Task-Zeilen mehr, wird der komplette Phasen-Abschnitt gelöscht. Die Historie steht in `implemented.md`, Architekturwissen in den Skills. |

### KI-Support-Dateien (wachsen mit dem Projekt)

| Datei | Zweck |
|-------|-------|
| `.github/copilot-instructions.md` | Immer aktiv: Stack, Workflow, Befehle |
| `.github/instructions/csharp-avalonia.instructions.md` | C#/AXAML-Konventionen (`**/*.cs`, `**/*.axaml`) |
| `.github/instructions/localization.instructions.md` | i18n-Regeln (Keys, neue Sprache hinzufügen) |
| `.github/skills/plan-tracking/SKILL.md` | Prozedur: Task abschließen → plan.md → implemented.md |
| `.github/skills/avalonia-agent-workspace/SKILL.md` | Architektur-, Build- & Gotcha-Wissen (laufend gefüllt) |
| `implemented.md` | Historie aller erledigten Tasks |

---

## 📋 Project Structure

```
AvaloniaAgentWorkspace/
├── src/
│   ├── Core/                     # Bibliothek (UI-frei)
│   │   ├── Models/               # AgentConfig, PluginMetadata, ChatMessageModel, PromptTemplate
│   │   ├── Interfaces/           # ISemanticKernelService, INuGetPluginLoader, IMCPServerAdapter, ILocalizationService
│   │   ├── Localization/         # LocalizationService, LocalizationLocator, Lang/{de,en}.json
│   │   ├── Settings/             # AppSettings + AppSettingsService
│   │   ├── Services/
│   │   └── Plugins/
│   │       ├── BuiltIn/          # SystemInfo, UtcpBridge, WebScraper
│   │       ├── Contracts/        # MEF-Kontrakte (UI-frei): IAgentWorkspacePlugin, IAgentPlugin, IUiPlugin, PluginViewContribution
│   │       ├── Composition/      # PluginLoadContext (collectible ALC), PluginCompositionService (MEF), ComposedPlugin (Unload)
│   │       ├── Marketplace/      # DynamicPluginLoader (Suche), PluginPackageManager (Download/Extraktion)
│   │       └── Shared/
│   └── App/                      # Avalonia UI-Host
│       ├── App.axaml(.cs)
│       ├── Program.cs
│       ├── Localization/         # LocalizeExtension ({loc:Localize …})
│       ├── ViewModels/
│       └── Views/
├── tests/
│   └── AvaloniaAgentWorkspace.Tests/   # inkl. LocalizationTests (Key-Parität)
├── tools/                        # Hilfsskripte (Translation-Export, LocalizationCheck)
├── .github/
│   ├── workflows/                # ci.yml, release.yml
│   ├── instructions/
│   └── skills/
├── GitVersion.yml
└── AvaloniaAgentWorkspace.slnx
```

---

## ✅ Phase MP: Modell-Provider (LM Studio, OpenRouter, weitere)

> **Ausgangslage:** Provider sind als **Profile** modelliert (`ModelProviderKind`, `ModelProviderProfile`, `IModelProviderCatalog`, siehe MP.1–MP.3 in `implemented.md`); der Kernel wird aus dem aktiven Profil gebaut. Offen ist nur noch die Kostenanzeige.
> **Zurückgestellt (bewusst übersprungen):** **MP.4** (API-Keys per DPAPI verschlüsselt ablegen) → Profil hat bereits `ApiKeyProtected`, `ApiKey` ist `[JsonIgnore]`; Keys werden heute **gar nicht persistiert** und müssen nach jedem Start neu eingegeben werden. Siehe `implemented.md`.
> **Entscheidung:** Da LM Studio, Ollama und OpenRouter OpenAI-kompatibel sind, bleibt **ein** Connector ausreichend – kein zusätzliches Paket. **Azure OpenAI ist bewusst nicht Teil dieser Phase** (eigener Connector + Deployment-/`ApiVersion`-Semantik → separater Task bei Bedarf).
> **OpenRouter-Besonderheit:** benötigt echten API-Key; `HTTP-Referer`/`X-Title`-Header sind für die Attribution empfohlen (seit MP.3 automatisch gesetzt).
> **Modell-Katalog (MP.5, erledigt):** `IModelCatalogService.GetModelsAsync` liefert Id/Caption/Owner; **Token-Preise** werden mitgelesen, aber nur OpenRouter publiziert sie (`pricing.prompt`/`completion`/`request` pro Token) – LM Studio und Ollama liefern **keine** Preise, dort bleibt `Pricing` `null` (= unbekannt, nicht 0).

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| MP.10 | Token-Kosten anzeigen und pro Antwort mitschreiben | ☐ | P2 | MP.5 | Modellliste zeigt Preis pro 1 Mio. Tokens, wenn der Provider Preise publiziert · lokale Modelle zeigen „lokal (keine Kostenangabe)“ statt eines Preises · Kosten einer Antwort = `ModelPricing.EstimateCost(prompt, completion)` aus den gemeldeten Token-Zahlen · Summe pro Session in der UI sichtbar · Preise/Schätzung als solche gekennzeichnet · Tests grün |
| MP.12 | Kostenbericht: der Agent berichtet über die Kosten, die er verursacht hat | ☐ | P2 | MP.10 | Jeder Request schreibt seine Token-Nutzung (Prompt/Completion, Modell, Agent, Sitzung, Zeitpunkt) in ein Nutzungsprotokoll mit begrenzter Länge · ein eingebautes Kernel-Plugin `CostReport` stellt `get_cost_report(period)` bereit: Summen je Zeitraum, Agent und Modell inklusive Anzahl Requests · lokale Modelle erscheinen als „lokal (keine Kostenangabe)" und werden nicht mit 0 gerechnet · der Agent erzeugt den Bericht auf Anfrage im Chat als Markdown-Tabelle bzw. Adaptive Card, exportierbar als CSV/Markdown · Schätzungen sind als solche gekennzeichnet, fehlende Preise werden nicht als 0 gerechnet · Summen stammen aus den gespeicherten Nutzungsdaten, nicht aus einer Neuberechnung · alle Texte lokalisiert · Tests für Aggregation und Zeitraumfilter grün |

---

## ✅ Phase 4: Agent Builder & Prompt Builder

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 4.7 | Prompt A/B Testing Workbench | ☐ | P2 | 4.2 | Compare 2 agents side-by-side |
| 4.9 | Selbstkonfiguration: Agent ändert seine eigene Konfiguration per Semantic-Kernel-Plugin – nur nach Bestätigung | ☐ | P1 | 4.2, 5.4 | Das eingebaute Kernel-Plugin `AgentConfig` stellt dem Modell Funktionen wie `get_configuration`, `propose_change` und `apply_change` bereit (Name/Beschreibung, System-Prompt, Modell, Temperatur, MaxTokens, aktivierte Plugins) · **jede** Änderung läuft über einen Bestätigungsdialog (`PleasantUI` `ContentDialog`) und wird **erst nach Zustimmung** gespeichert – ohne Zustimmung bleibt das Profil unverändert und das Modell erhält ein Ergebnisfeld „vom Benutzer abgelehnt" statt einer Ausnahme · der Dialog zeigt eine **Vorher/Nachher-Gegenüberstellung nur der geänderten Felder** samt Agent-Name, mit den Aktionen *Übernehmen* und *Verwerfen* · das Plugin kennt das Ziel ausschließlich über das aktuell im Chat gewählte Agent-Profil (kein Agent-Id-Parameter im Funktionsaufruf), Änderungsversuche ohne gewählten Agenten werden mit lokalisierter Fehlermeldung abgewiesen · Wertgrenzen werden geprüft (Temperatur 0–2, MaxTokens > 0, Modellname nicht leer, unbekannte Plugin-Namen werden gemeldet statt still übernommen) · die Änderung ist sofort wirksam (Ablauf über `IAgentConfigStore.Save` + `AgentsChanged`) und der Chat nutzt beim nächsten Request das aktualisierte Profil · Änderungen werden pro Sitzung protokolliert (Werkzeugname, Feld, alt → neu, Entscheidung) als Datenquelle für 5.4 · `Core` bleibt UI-frei: das Plugin hängt an einer Core-Schnittstelle, die `ContentDialog`-Implementierung liegt in `src/App` und wird per DI aufgelöst; ein Host ohne Dialog bekommt eine `Null`-Umsetzung, die jede Änderung ablehnt · alle Texte lokalisiert (neue `AgentConfig.*`/`AgentSelfEdit.*`-Keys) · Tests für Vorschlagserstellung, Grenzwertprüfung, Ablehnung/Akzeptanz, Persistenz **und automatischer Feldübernahme** grün · **Selbstkonfiguration wird bei jedem neuen Feature mitgedacht:** jedes neue Agent-Feld (z. B. Reasoning-Stufe MP.11, Sprachausgabe TS.2, Trigger-/Benachrichtigungsverhalten TR.1) wird in einer einzigen Feld-Registry (`AgentConfigFieldCatalog`) registriert und erscheint dadurch **ohne** Änderung am Plugin in `get_configuration`, im Vorschlag und im Bestätigungsdialog (Vorher/Nachher) · ein Test registriert ein neues Feld und weist nach, dass es vorgeschlagen, bestätigt und gespeichert wird · bleibt ein neues Feld absichtlich nicht selbstkonfigurierbar, wird das im `implemented.md`-Eintrag begründet |

---

## ✅ Phase 5: Chat UI & Tool Execution

> **Ausgangslage 5.10 (belegt an einer gespeicherten Antwort in `%APPDATA%\AvaloniaAgentWorkspace\chat-sessions.json`):** Das Modell liefert die Karte als ```` ```json ````-Block mit `"$schema": "https://adaptivecards.net/v1.5/schema/card.json"`, `"type": "card"` und einem zusätzlichen `"title"`. `AdaptiveCardParser.LooksLikeCard` verlangt aber exakt `"type": "AdaptiveCard"` → Karte wird verworfen, der Block bleibt im Markdown und erscheint als JSON-Codeblock.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 5.4 | Tool Execution Logs (expandable accordions per call) | ☐ | P0 | - | Shows function, params, result |
| 5.6 | Tool Execution Inspector (DevTools panel) | ☐ | P1 | 5.4 | Shows raw JSON payloads |
| 5.10 | Adaptive Cards: tolerante Erkennung statt JSON-Codeblock | ☐ | P0 | 5.8 | Karte mit `"type": "card"`/`"type": "adaptivecard"` (case-insensitive), falschem oder fehlendem `$schema` und/oder fehlender `version` wird gerendert und der Block aus dem Markdown entfernt · `type` wird vor dem Deserialisieren auf `AdaptiveCard` normalisiert, unbekannte Top-Level-Felder (z. B. `title`) werden ignoriert, fehlende `version` erhält einen Default · Karte wird auch ohne Fence im Fließtext erkannt · mehrere Karten plus Text bleiben in Dokumentreihenfolge · ungültiges JSON bleibt als Codeblock sichtbar (kein stiller Verlust) · der echte Modellfall ist als Regressionstest in `AdaptiveCardParserTests` verankert |
| 5.13 | Anhänge im Chat (Button, horizontale Liste, Drag & Drop) | ☐ | P0 | 5.11 | Anhang-Funktion wird **nur angeboten, wenn das aktuell gewählte Modell Anhänge unterstützt** (`SupportsVision` aus den Modellfähigkeiten): Button, Drop-Ziel und Liste sind sonst ausgeblendet und ein Modellwechsel ohne Anhang-Unterstützung entfernt vorhandene Anhänge mit lokalisierter Meldung · ein Button unter dem Eingabefeld öffnet die Dateiauswahl (Mehrfachauswahl) · angehängte Dateien erscheinen **horizontal neben dem Button** als Chips mit Symbol, Dateiname und Entfernen-Aktion · Dateien lassen sich per **Drag & Drop** auf Eingabefeld bzw. Chatfläche ziehen und werden identisch angehängt · Bilder gehen als Bildinhalt, Textdateien als Textblock an das Modell · nicht unterstützte oder unlesbare Dateien werden mit lokalisierter Meldung abgelehnt statt still verworfen · nach dem Senden werden die Anhänge geleert und die Anzahl/Größe pro Nachricht ist begrenzt · alle Texte lokalisiert · Tests für Dateierkennung und -umwandlung grün |
| 5.14 | Bilder einfügen und in der Chat-Blase rendern | ☐ | P0 | 5.13 | Bilder lassen sich zusätzlich per **Clipboard-Paste** (Strg+V) und Dateiauswahl einfügen – nur wenn das Modell Bilder als Eingabe akzeptiert, sonst ausgeblendet mit lokalisierter Begründung · Bild-Anhänge erscheinen als Vorschau-Chip und können vor dem Senden entfernt werden · **gesendete Bilder werden in der eigenen Chat-Blase als Vorschaubild gerendert** (skaliert, Klick öffnet Großansicht), nicht nur als Dateiname · im Verlauf werden Bildinhalte aus der Sitzung dauerhaft nachgeladen, sodass sie nach einem Neustart weiterhin sichtbar sind · nicht unterstützte Formate/Größen werden mit lokalisierter Meldung abgelehnt · lokalisierte Fehlertexte · Tests für Format-Erkennung, Skalierung und Persistenz grün |
| 5.15 | Nachrichten-Warteschlange während laufender Antwort | ☐ | P0 | 5.11 | Während das Modell arbeitet, kann der Nutzer eine neue Nachricht eingeben und absenden · die Nachricht wird **nicht abgebrochen, sondern in eine sichtbare Warteschlange** unter dem Eingabefeld gelegt (Chips mit Reihenfolge und Entfernen-Aktion) · nach Abschluss der laufenden Antwort wird die nächste Nachricht automatisch gesendet, die restliche Warteschlange bleibt erhalten · mehrere Nachrichten sind nacheinander möglich · Warteschlangeneinträge lassen sich vor dem Senden entfernen bzw. umsortieren · eine Warteschlange überlebt einen Sitzungswechsel (gespeichert mit der Chat-Sitzung) · Abbrechen (Stop) leert die Warteschlange **nicht** · alle Texte lokalisiert · Tests für Einreihen/Abarbeiten/Entfernen grün |
| 5.16 | Slash-Commands im Chat (`/compact`, `/new`, `/model`, `/agent`, `/help`) mit Vorschlagsliste | ☐ | P1 | 5.11, MP.3 | Tippt der Nutzer am Zeilenanfang `/`, öffnet sich eine **Vorschlagsliste** (Name, Kurzbeschreibung, Tastenkürzel) und lässt sich per Pfeiltasten/Tab/Enter auswählen; Filterung nach Eingabe · `/compact` fasst den bisherigen Verlauf per LLM zusammen und ersetzt ihn durch eine kompakte Zusammenfassung (Kontextfenster verkleinern), mit Rückmeldung wie viele Nachrichten ersetzt wurden · `/new` startet eine leere Sitzung, `/clear` leert die aktuelle Sitzung, `/model` und `/agent` wechseln Modell bzw. Agenten (Auswahl-Dialog), `/help` zeigt alle Commands · unbekannte Commands zeigen eine lokalisierte Fehlermeldung und werden nicht gesendet · Command-Namen, Beschreibungen und Dialoge sind lokalisiert · die Command-Registry ist erweiterbar (neue Commands ohne UI-Änderung) · Tests für Parsing, Filterung und `/compact`-Zusammenfassung grün |
| 5.17 | Lustige Statusmeldungen während der Wartezeit (Vorbild GitHub Copilot) | ☐ | P2 | 5.11 | Nach der Ladeanimation (die drei Punkte in der Antwort-Blase) erscheint eine **wechselnde, augenzwinkernde Statuszeile** („Spaghetti entwirren", „Denke angestrengt nach", „Kaffee holen …") · die Zeile startet erst nach einer kurzen Verzögerung (~600 ms), damit kurze Antworten nicht flackern, und verschwindet mit dem ersten Text-Token des Modells · die Phrasen liegen als `Core`-Liste mit Lokalisierungsschlüsseln (`Chat.Status.*`) in `de.json` **und** `en.json`; ein Kulturwechsel mitten im Lauf nutzt für die nächste Phrase die neue Sprache · innerhalb einer Wartezeit wiederholt sich keine Phrase, bis alle einmal dran waren (Auswahl-Logik in `Core`, testbar ohne Timer) · es gibt mindestens zwei Sätze: eine für „wartet auf das Modell" und eine für „führt ein Werkzeug aus" (Tool-Aufruf sichtbar ⇒ neutrale, technische Formulierung statt Witz) · die Phrasen sind rein dekorativ und ändern kein Verhalten; bei aktivem Reasoning (5.9) bleibt die vorhandene „Denkt nach …"-Anzeige führend · alle Texte lokalisiert, keine hardcodierten Strings · Tests für Phrasen-Rotation (keine Wiederholung, Zyklus-Neustart) und für das Timing-Fenster grün |

---

## 📋 Phase TD: Aufgabenübersicht (Todo-Tracking im Chat, Vorbild GitHub Copilot)

> **Ziel:** Der Agent führt eine sichtbare Aufgabenliste und arbeitet sie ab – der Nutzer sieht jederzeit, woran gerade gearbeitet wird. Vorbild ist das Aufgaben-Panel im Copilot-Chat: eine einklappbare Karte über dem Eingabefeld mit Kopfzeile „Aufgaben (2/6)", Status-Icons (✓ erledigt, ● in Arbeit, ○ offen) und einem Text je Zeile. `Core` bleibt UI-frei (Modell, Validierung, Persistenz), die Darstellung liegt in `src/App`.
> **Abgrenzung:** Das ist **keine** zweite Trigger-/Scheduler-Mechanik und **kein** Ersatz für den Benachrichtigungsverlauf (TN) – die Liste gehört zu genau **einer** Chat-Sitzung und verschwindet mit ihr.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| TD.1 | Core: Aufgabenmodell, Validierung und Ablage pro Sitzung | ☐ | P1 | - | `TodoItem` mit `Id`, `Text`, `Status` (`Pending`, `InProgress`, `Completed`) und `Order`; `TodoList` kapselt die Einträge und bietet `SetItems(...)` (Voll-Ersetzung, Reihenfolge bleibt erhalten), `CompletedCount`, `TotalCount`, `InProgressItem` · **genau ein** Eintrag darf `InProgress` sein; Verstöße (mehrere, keiner bei nicht-leerer Liste, leerer Text, mehr als 20 Einträge) werden als Validierungsfehler gemeldet statt Ausnahmen zu werfen · die Liste gehört zur `ChatSession` und wird mit ihr gespeichert/geladen (JSON-Roundtrip, ältere Sitzungsdateien laden ohne Feld weiter) · `Changed`-Event bei jeder Änderung; alle Zugriffe threadsicher · Tests für Voll-Ersetzung, Validierungsfälle, Zähler und Persistenz/Roundtrip grün |
| TD.2 | Agent-Werkzeug `todo_write` (Kernel-Plugin `Tasks`) | ☐ | P1 | TD.1 | Eingebautes Kernel-Plugin `Tasks` mit **einem** Werkzeug `todo_write(items)` – die Liste wird immer **komplett** übergeben (kein Diff, kein Einzel-Update), weil ein Modell sonst stillschweigend doppelte Einträge erzeugt · Parameter als JSON-Array aus `{ text, status }` (`status` optional, Default `pending`), Ausgabereihenfolge = Eingabereihenfolge · der Host prüft die Regeln aus TD.1 und liefert bei Verstoß einen **lokalisierten** Fehlertext zurück, den das Modell korrigieren kann (Aufruf bricht die Antwort nicht ab) · die Beschreibung im Tool-Schema erklärt dem Modell knapp, wann es das Werkzeug nutzen soll (mehrstufige Aufgabe) und dass die Liste vollständig ist · Änderungen landen sofort in der Sitzung und lösen das `Changed`-Event aus · Plugin respektiert Rechte-Freigabe (3.9/3.10) und Freigabestufe (5.12) wie jedes andere Werkzeug · Tests für erfolgreiche Übernahme, Voll-Ersetzung (alte Einträge verschwinden), Status-Normalisierung und Fehlertexte grün |
| TD.3 | Aufgaben-Panel im Chat (einklappbar, live) | ☐ | P1 | TD.1 | Über dem Eingabefeld erscheint eine Karte mit Kopfzeile „Aufgaben (2/6)" (lokalisierter Key mit zwei Platzhaltern), aufklappbar/einklappbar (Zustand bleibt für die Sitzung erhalten) und einem Zeileneintrag je Aufgabe mit Status-Icon (✓ erledigt, ● in Arbeit, ○ offen) und Text; die Zeile „in Arbeit" ist hervorgehoben · die Karte ist **unsichtbar, solange die Liste leer ist**, und verschwindet wieder, wenn alle Aufgaben erledigt und eingeklappt sind · Aktualisierung live über das `Changed`-Event des Dienstes (Marshalling auf den UI-Thread), ohne dass die Chat-Seite neu aufgebaut wird · ein Sitzungswechsel zeigt die Liste der neu geöffneten Sitzung bzw. blendet die Karte aus · sehr lange Texte werden gekürzt (Tooltip mit vollem Text), die Karte scrollt ab etwa sechs Einträgen · alle Texte über Resource-Keys (`Tasks.*`) in `de.json` **und** `en.json` · Tests für Kopfzeilen-Text, Sichtbarkeitsregeln und Status-Zuordnung grün |
| TD.4 | Systemprompt-Hinweis, Doku und manuelle Verifikation | ☐ | P2 | TD.2, TD.3 | Der globale Systemprompt-Hinweis (bzw. die Agent-Vorlage) erklärt dem Modell in einem Satz, wann es `todo_write` nutzen soll – ohne die Aufgabenliste zu erzwingen · `implemented.md`-Eintrag mit Datum, Dateien, Verifikation, Entscheidungen und Gotchas · `SKILL.md` um „Aufgabenliste: wo sie liegt, wer sie schreibt, warum Voll-Ersetzung" erweitert · Plugin erscheint im Plugin-Manager mit lokalisiertem Namen und Beschreibung · manueller Prüfablauf dokumentiert und durchgeführt (mehrstufige Aufgabe auslösen, Liste live beobachten, Panel ein-/ausklappen, Sitzungswechsel) |

> **Festgelegte Entscheidungen:** Die Liste wird **immer vollständig** geschrieben, nie stückweise aktualisiert (stabile Reihenfolge, keine Duplikate) · Status ist eine **geschlossene** Aufzählung mit exakt einer „in Arbeit"-Zeile · die Liste hängt an der **Chat-Sitzung**, nicht an globalen Einstellungen oder am Benachrichtigungsverlauf · leere Liste ⇒ kein Panel (keine leere Karte im Chat) · das Modell wird **nicht** gezwungen, eine Liste anzulegen – das Werkzeug ist ein Angebot für mehrstufige Arbeit.

---

## 📱 Phase TG: Telegram-Bot (mobiler Zugang)

> **Ziel:** Der Nutzer schreibt seinem eigenen Telegram-Bot und bekommt Antworten von seinem Agenten – unterwegs, ohne den Rechner zu öffnen. Der Bot versteht **Text**, **Bilder** und **Sprachnachrichten** (jeweils nur so weit, wie der aktive Provider es kann) und antwortet im Chat, auf Wunsch zusätzlich als Sprachnachricht. Die Anbindung ist ein **Transport**, kein neuer Agenten-Typ: es gelten dieselben Agenten, Sitzungen, Werkzeuge, Rechte und Freigabestufen wie im Desktop-Chat. `Core` bleibt UI-frei und ohne Avalonia-Abhängigkeit; die Oberfläche liegt in `src/App`.
> **Abgrenzung:** Kein öffentlicher Webhook-Server, kein Multi-Bot-Betrieb, kein Gruppenchat-Verhalten und keine Datei-/Verzeichnisablage in der Cloud. Der Bot **läuft nur, solange die App läuft** (Hintergrundbetrieb im Infobereich genügt) – ist die App beendet, antwortet der Bot nicht. Bild- und Sprachverständnis sind **Fähigkeiten des Providers**, keine eigene Modell-Annahme: fehlt Vision oder Transkription, sagt der Bot das lokalisiert und verweist auf Text.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| TG.1 | Core: Telegram-Bot-API (Long Polling, Versand, Datei-Download) | ☐ | P1 | - | `ITelegramBotApi` in Core kapselt `getUpdates` (Long Polling, `timeout=25`), `sendMessage`, `editMessageText`, `sendChatAction`, `sendPhoto`, `sendVoice`/`sendAudio`, `getFile` + Datei-Download und `deleteWebhook`; die Umsetzung nutzt **einen** `HttpClient` und wirft **keine** Ausnahme bei fachlichen Fehlern (`ok=false` ⇒ Ergebnisobjekt mit Fehlercode, z. B. `429 retry_after`) · die Update-Verarbeitung merkt sich den `update_id`-Offset und **persistiert** ihn, damit ein Neustart keine Nachricht doppelt beantwortet (und keine verliert) · ein laufender Poller wird sauber beendet (`CancellationToken`), ein 409-Konflikt („anderer Poller aktiv") wird als sichtbarer Status gemeldet statt in einer Endlosschleife zu laufen · eingehende Updates werden in ein eigenes, UI-freies Modell übersetzt (`Text`, `Photo`, `Document`, `Voice`, `Audio`, `Caption`, Absender-/Chat-Id, `language_code`) · Markdown der Antwort wird in Telegrams HTML-Format überführt (fett, kursiv, Code, Links, Zitate) und auf 4096 Zeichen **an Zeilengrenzen** aufgeteilt, ohne Codeblöcke zu zerschneiden · Tests mit gefälschtem `HttpMessageHandler` für Update-Mapping, Offset-Persistenz, Fehlercodes, Markdown-Umwandlung und Splitting grün | |
| TG.2 | Core: Kanal-Brücke Chat ⇄ Telegram (Sitzung, Befehle, Streaming) | ☐ | P1 | TG.1 | `ITelegramBridge`/`TelegramBridge` (Hintergrunddienst, kein UI-Thread) verbindet Chat und Bot: jede Telegram-Chat-Id gehört dauerhaft zu **genau einer** `ChatSession` (Titel „Telegram: {Name}", `AgentId` aus der Kanal-Konfiguration), die wie jede andere Sitzung gespeichert und geladen wird; ein Sitzungswechsel in der App wirkt sich nicht auf den Bot aus · **Allow-List:** nur freigegebene Chat-Ids werden bedient – jede andere Anfrage erhält eine lokalisierte Absage und wird protokolliert (ohne Freigabe könnte jeder Fremde das lokale LLM **und alle Werkzeuge samt Dateisystem-Rechten** fernsteuern) · Befehle: `/start` (Kurzhilfe), `/new` (neue Sitzung), `/agent` (Agentenliste mit Auswahl), `/stop` (laufende Antwort abbrechen), `/status` (Agent, Modell, Werkzeug-Freigabe, Anzahl Nachrichten) – unbekannte Befehle ⇒ lokalisierter Hinweis, nichts wird gesendet · Antworten werden gestreamt: „tippt …"-Status während der Arbeit, danach höchstens **eine Bearbeitung pro Sekunde** über `editMessageText` (Telegram-Ratelimit), am Ende die vollständige Nachricht inkl. Aufteilung · parallele Anfragen derselben Chat-Id werden **serialisiert** (eine Warteschlange pro Chat), Anfragen verschiedener Chats laufen parallel · ein Fehler des Providers wird als lokalisierte Fehlermeldung im Chat ausgegeben, nicht als Absturz · Tests für Zuordnung Chat-Id → Sitzung, Absage an nicht freigegebene Chats, Befehlsparsing, Serialisierung und Ratelimit-Drosselung grün | |
| TG.3 | Core: Werkzeug-Freigabe per Telegram-Rückfrage | ☐ | P1 | TG.2 | Für Telegram-Läufe zeigt `IToolApprovalPrompt` die Rückfrage **im Telegram-Chat** (Funktionsname, Parameter, Inline-Tasten „Erlauben"/„Ablehnen") statt in einem Dialog, den niemand sieht; die Antwort kommt per `callback_query` und wird quittiert (`answerCallbackQuery`), damit der Knopf nicht „lädt" · Timeout (Default 2 min) ⇒ **Ablehnung** im Sinne von 5.12 (`FunctionResult` mit Ablehnungstext, kein Abbruch der Antwort) · ohne Antwort auf die Nachricht bleibt die Sitzung nicht hängen: die Warteschlange gibt nach dem Timeout wieder frei · die Stufe aus `/status` ist dieselbe wie in der App (`Autopilot`/`Jedes Mal fragen`/`Einmal fragen`); im Modus *Autopilot* wird nie gefragt · es gilt unverändert der zentrale `ToolApprovalFunctionFilter`, Telegram bekommt **keine** Sonderrechte · Tests für Erlauben, Ablehnen, Timeout, `callback_query`-Zuordnung und Freigabe-Wiederverwendung grün | |
| TG.4 | Core: Sprache ein- und ausgehend (`ISpeechRecognitionService`, Sprach-/Audionachrichten) | ☐ | P2 | TG.2, TS.1 | `ISpeechRecognitionService` in Core (`IsAvailable`, `Task<string> TranscribeAsync(Stream audio, string? fileName, CultureInfo?, ct)`), Umsetzung als OpenAI-kompatibler Multipart-Aufruf an `{endpoint}/audio/transcriptions` (Whisper-kompatible Dienste, z. B. lokales `whisper.cpp`/`faster-whisper` oder OpenRouter/OpenAI) plus `NullSpeechRecognitionService` als `TryAddSingleton`-Fallback · eingehende `voice`/`audio`/`video_note` werden heruntergeladen (Größenlimit, z. B. 20 MB) und transkribiert; der erkannte Text wird als Nutzernachricht verarbeitet, die Originaldatei bleibt für den Verlauf erhalten (Hinweis „🎤 {Text}" in der Sitzung) · ist der Dienst nicht konfiguriert oder schlägt die Erkennung fehl ⇒ **lokalisierte** Antwort („Sprachnachrichten kann ich noch nicht verstehen – bitte tippe den Text oder richte die Transkription in den Einstellungen ein"), kein stiller Fehlschlag · die Sprache kommt aus der Telegram-`language_code` (Fallback: App-Sprache) · **niemals** Audio-Rohdaten an das Chat-Modell senden, wenn der Provider keine Audio-Eingabe kann · **ausgehend:** die Option „Antwort als Sprachnachricht" nutzt `ISpeechSynthesisService` (TS.1) und sendet `sendVoice` **nur**, wenn das Audio OGG/Opus ist; andernfalls `sendAudio` als Datei mit lokalisiertem Hinweis oder – wenn keine Stimme verfügbar ist – reiner Text; die Einstellung ist pro Kanal, Default **Text** · das Vorlesen blockiert die Textantwort nicht: Text kommt zuerst, Audio als Nachsatz · Tests für erfolgreiche Transkription, Fehler/Timeout, fehlenden Dienst, Größenlimit und Auswahl des Ausgabeformats grün | |
| TG.5 | Core: Bild-Anhänge multimodal im Chat-Pfad (ein- und ausgehend) | ☐ | P2 | TG.2 | `ChatMessageModel` erhält `List<ChatAttachment>` (`Id`, `FileName`, `MimeType`, `Kind` = `Image`/`Audio`, `LocalPath`); die Bytes liegen in einem `attachments/`-Ordner des Datenverzeichnisses, in der Sitzungsdatei steht nur der **relative Pfad** (kein Base64 in JSON, keine Megabyte-Historie) · `SemanticKernelService` reicht Bilder als `ImageContent` (Data-URI) **nur** weiter, wenn `ModelCatalogEntry.SupportsVision` gilt; sonst wird der Verlaufstext um einen lokalisierten Hinweis ergänzt („Das aktive Modell kann keine Bilder sehen") und der Bot antwortet entsprechend – der Nutzer sieht also keinen stummen Fehlschlag · eingehende `photo`/Bild-`document`/`image/*`-Dokumente mit `Caption` werden zu genau **einer** Nutzernachricht (Bild + Text) · fehlt die Datei beim Laden (gelöscht/anderer Rechner), bleibt die Nachricht lesbar und zeigt einen lokalisierten Platzhalter statt zu werfen · alte Sitzungsdateien laden unverändert (Feld optional, `WhenWritingNull`) · das Anhangsverzeichnis räumt beim Löschen einer Sitzung mit auf · **ausgehend:** nennt die Antwort eine vorhandene Bilddatei des Arbeitsbereichs (z. B. ein vom Werkzeug erzeugtes Diagramm/Schaubild), wird sie als `sendPhoto` mitgeschickt – höchstens **eine** Datei je Antwort, statt eines Dateipfads im Text; Größen- und Formatgrenzen von Telegram (≤ 10 MB) werden eingehalten, sonst bleibt es beim Text mit Pfad · Tests für Serialisierungs-Roundtrip, Vision-Gate (mit/ohne Fähigkeit), fehlende Datei, Aufräumen und Auswahl der ausgehenden Datei grün | |
| TG.6 | App: Einstellungsseite „Telegram" (Token, Freigaben, Status) | ☐ | P1 | TG.2, TG.4 | Eigene Seite `TelegramView` + `TelegramViewModel` nach dem Muster der Settings-Seiten: Bot-Token (Passwortfeld, **DPAPI-verschlüsselt** gespeichert – nie im Klartext in `settings.json`, nie im Log), Schalter „Bot aktiv", Allow-List (Chat-Ids hinzufügen/entfernen, ein Eintrag „mich selbst freigeben" per `/whoami`-Hilfe), Agent-Auswahl, Werkzeug-Freigabe-Stufe, Transkriptions-Endpunkt/-Modell und „Antworten zusätzlich als Sprachnachricht" · Statuszeile live: „verbunden als @botname", letzter Fehler (409-Konflikt, ungültiger Token, kein Netz), Anzahl verarbeiteter Nachrichten und ein **Verbindungstest**, der `getMe` aufruft und Bot-Name + Freigabe-Status anzeigt · Start/Stop des Pollers wirkt **ohne Neustart**; beim Beenden der App wird er sauber beendet · fehlt ein Token oder ist der Bot aus, ist die Seite benutzbar und erklärt das lokalisiert · die Einstellungen sind in der Feld-Registry (4.9) als selbstkonfigurierbar registriert, soweit sie Agentenverhalten steuern (Agent, Antwort-Medium) · alle Texte über `Telegram.*`-Keys in `de.json` **und** `en.json`; keine Literale · Tests für Token-Verschlüsselung (Roundtrip, kaputter Wert ⇒ kein Start), Allow-List-Normalisierung und Statusabbildung grün | |
| TG.7 | Systemprompt-Hinweis, Doku und manuelle Verifikation | ☐ | P2 | TG.5, TG.6 | Der Kanal-Hinweis wird dem Systemprompt von Telegram-Läufen zusätzlich mitgegeben (`Telegram.SystemPrompt.Hint`, lokalisiert): knappe Antworten, **keine** Tabellen/breiten Codeblöcke, kein „ich kann keine Sprachnachrichten" – das ist Sache der Brücke · `implemented.md`-Eintrag (Datum, Dateien, Verifikation, Entscheidungen inkl. Long Polling statt Webhook, Allow-List als Sicherheitsgrenze, Token-Ablage) · `SKILL.md` um „Telegram: Transport, Sitzungsbindung, Ratelimits, Vision-/STT-Gate" erweitert · manueller Prüfablauf dokumentiert und durchgeführt: Bot in Betrieb nehmen, Text senden (Antwort kommt), `/new` und `/agent` prüfen, Bild senden (mit Vision-Modell und ohne), Sprachnachricht senden (mit und ohne Transkription), Werkzeug-Rückfrage erlauben **und** ablehnen, App beenden (Bot antwortet nicht mehr) | |

> **Festgelegte Entscheidungen:** **Long Polling statt Webhook** – die App ist eine Desktop-Anwendung ohne öffentliche HTTPS-Adresse; Long Polling funktioniert hinter NAT und ohne Zertifikat. **Die Allow-List ist Pflicht, keine Komfortfunktion:** der Bot hängt am lokalen Rechner und an Werkzeugen mit Dateisystem-Rechten; unbekannte Absender werden abgewiesen. **Der Bot ist ein Transport, kein Agent:** keine eigenen Systemprompts, keine eigenen Sitzungsdateien, keine eigenen Rechte – eine Telegram-Sitzung ist eine normale `ChatSession`. **Medien sind Provider-Fähigkeiten:** Vision nur bei `SupportsVision`, Sprache nur mit konfigurierter Transkription/Stimme – der Bot täuscht nichts vor und fällt lokalisiert auf Text zurück. **Anhänge liegen als Datei, nicht als Base64** in der Sitzung. **Der Token ist ein Geheimnis** und wird verschlüsselt abgelegt.

---

## �🔊 Phase TS: Sprachausgabe (Vorlesen)

> **Ziel:** Antworten lassen sich auf Wunsch vorlesen – auf Knopfdruck je Nachricht und optional automatisch nach jeder Antwort. `Core` bleibt frei von UI- und Plattform-Abhängigkeiten.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| TS.1 | Sprachausgabe-Dienst (`ISpeechSynthesisService`) | ☐ | P2 | 5.11 | `ISpeechSynthesisService` in Core (`GetVoicesAsync`, `SpeakAsync(text, voice, rate, ct)`, `StopAsync`, `IsAvailable`) mit `NullSpeechSynthesisService` als Fallback · Windows-Umsetzung in `src/App` (neues Plattform-Paket, Begründung im `implemented.md`); fehlende Stimmen oder Plattformen werden als „nicht verfügbar" gemeldet statt zu werfen · Markdown, Codeblöcke, Tabellen und Karten-JSON werden **vor** dem Vorlesen entfernt, Links als Text gesprochen, Aufzählungen als lesbare Sätze · `StopAsync` bricht sofort ab, ein neuer Aufruf ersetzt den laufenden · die Ausgabe läuft im Hintergrund und blockiert das Streaming nicht · Tests für die Textaufbereitung grün |
| TS.2 | Vorlesen in der UI (Einzel-Nachricht und automatisch) | ☐ | P2 | TS.1 | Lautsprecher-Knopf an jeder Assistenten-Nachricht (Vorlesen/Stopp, Zustand sichtbar) · Einstellungen: Stimme, Geschwindigkeit, Lautstärke, „Antworten automatisch vorlesen" (Default aus) · Auto-Vorlesen startet erst, wenn die Antwort fertig gestreamt ist, und bricht ab, wenn eine neue Anfrage gesendet oder ein anderer Chat geöffnet wird · fehlt eine Stimme, ist der Knopf ausgeblendet und die Einstellungsseite erklärt warum (lokalisiert) · die Einstellungen sind in der Agent-Konfiguration registriert (Feld-Registry aus 4.9), damit ein Agent dauerhaft vorliest · alle Texte lokalisiert (`Speech.*`) · Tests grün |

---
## 🤝 Phase SA: Subagenten (Agenten delegieren an Agenten)

> **Ziel:** Ein Agent kann während einer Antwort andere Agenten als **Subagenten** beauftragen – wie Copilots `runSubagent`. Der Chat zeigt jeden Aufruf als einklappbaren Block **innerhalb** der Assistenten-Nachricht (Name, Aufgabe, Status, Dauer, verschachtelte Tool-Aufrufe, Ergebnis); Subagenten-Läufe erscheinen **nicht** als eigene Chat-Nachrichten. Vertrag, Ausführung und Protokoll liegen UI-frei in `Core`, die Darstellung ausschließlich in `src/App`.
> **Abgrenzung:** Kein frei verketteter Graph und keine Pipeline zwischen Agenten – das bleibt 8.1/8.2. Subagenten erben Rechte-Freigabe (3.9/3.10) **und** Freigabestufe (5.12) des aufrufenden Agenten; **keine** Rechteausweitung. Die Blockdarstellung baut auf den Tool-Logs aus 5.4 auf.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| SA.1 | Delegations-Vertrag + Ausführung in Core (`ISubagentService`, Kernel-Plugin `SubAgent`) | ☐ | P1 | 5.4 | `ISubagentService` in Core mit `IReadOnlyList<SubagentDescriptor> GetAvailableAsync(...)` und `Task<SubagentResult> RunAsync(SubagentRequest, ct)`; `SubagentRequest` (aufrufender Agent, Subagent-Id, Aufgabe, Tiefe, übergeordnete Nachricht) und `SubagentResult` (Endtext, Kurzfassung, Status, Dauer, Tool-Aufrufe, Token-Verbrauch) sind Records · eingebautes Kernel-Plugin `SubAgent` bietet dem Modell `list_subagents()` (nur freigegebene Agenten mit Name + Kurzbeschreibung) und `run_subagent(agent_id, task)`; das Ergebnis geht als Text mit Kurzfassung an das Modell zurück · **Schutzregeln:** unbekannter oder nicht freigegebener Agent ⇒ lokalisierter Fehlertext als Funktionsergebnis (**keine** Ausnahme), Überschreiten der Maximal-Tiefe (Default 2) und des Budgets pro Antwort (Default 5 Läufe) ⇒ erklärender Fehlertext statt Rekursion, Timeout je Lauf (Default 120 s) ⇒ „hat nicht rechtzeitig geantwortet" · `CancellationToken` wird durchgereicht: Stoppen der Hauptantwort bricht alle laufenden Subagenten ab (Status `Cancelled`) · jeder Lauf wird als `SubagentRunRecord` (Id, Eltern-Id, Tiefe, Agent-Id, Agent-Name, Aufgabe, Status `Pending`/`Running`/`Succeeded`/`Failed`/`Cancelled`, Start/Ende/Dauer, verschachtelte Tool-Aufrufe, Token-Verbrauch, Ergebnis) protokolliert und über `IProgress<SubagentRunUpdate>` live gemeldet · läuft ohne UI-Thread; keine Abhängigkeit auf Avalonia oder das ViewModel · Tests mit Fake-Completion für Erfolg, Fehler, Rekursion, Budget, Timeout und Abbruch grün |
| SA.2 | Persistenz und Live-Modell der Subagenten-Läufe | ☐ | P1 | SA.1 | `ChatMessageModel` erhält `List<SubagentRunRecord> SubagentRuns` (Reihenfolge = Ausführungsreihenfolge, Tiefe für die Verschachtelung); ältere Sitzungsdateien laden unverändert (Feld ist optional, `WhenWritingNull`) · Läufe werden mit der Nachricht gespeichert und nach einem Neustart mit Endzuständen angezeigt; ein beim Beenden noch `Running`-Lauf wird beim Laden als `Cancelled`/„unterbrochen" markiert · Live-Updates ändern bestehende Einträge (Status, Dauer, verschachtelte Tool-Aufrufe), statt neue Blöcke zu erzeugen – auch mehrere parallele Läufe bleiben eindeutig zuordenbar · Summenzeile (Anzahl Läufe, Gesamtdauer, Gesamt-Token) wird aus den Läufen berechnet, nicht mitgespeichert · Tests für Serialisierungs-Roundtrip, Reihenfolge/Nesting und Statusübergänge grün |
| SA.3 | Subagenten-Blöcke in der Chat-UI (Vorbild GitHub Copilot) | ☐ | P1 | SA.2, 5.4 | Jede Assistenten-Nachricht zeigt ihre Subagenten-Läufe als **einklappbare Blöcke** an der Stelle der Nachricht, an der der Aufruf stattfand (Aktivitäts-Timeline), nicht als eigene Blasen · Kopfzeile: Agenten-Icon, Agenten-Name, einzeilige Aufgabenzusammenfassung (gekürzt, Tooltip mit vollem Text), Status-Symbol (laufend: pulsierender Punkt/`ProgressRing`, Erfolg: Häkchen, Fehler: Warnsymbol, Abbruch: gestoppt) und Dauer („3,2 s") · aufgeklappt: vollständiger Auftrag, verschachtelte Tool-Aufrufe in derselben Accordion-Optik wie 5.4, Ergebnis-Vorschau als Markdown · laufende Blöcke aktualisieren sich live während des Streamings ohne Flackern und ohne die Scrollposition zu verschieben; nach Abschluss bleiben sie sichtbar · mehrere Läufe hintereinander und parallel erscheinen als eigene Blöcke; bei eingeklappter Liste steht eine Summenzeile („2 Subagenten · 12,4 s") · läuft gerade ein Subagent, zeigt die Statuszeile aus 5.17 statt der Wartezeit-Phrase „Subagent {name} arbeitet …" · ohne Subagenten-Läufe ist nichts sichtbar (kein Layoutsprung) · per Tastatur auf-/zuklappbar, alle Texte lokalisiert (`Chat.Subagent.*`) · Tests für Gruppierung, Status- und Dauer-Formatierung im ViewModel grün |
| SA.4 | Agent-Editor: Subagenten erlauben und Grenzen setzen | ☐ | P2 | SA.1, 4.9 | `AgentConfig` erhält `AllowedSubagentIds` (Mehrfachauswahl), `MaxSubagentDepth` (0–3, Default 2), `MaxSubagentsPerAnswer` (Default 5) und `SubagentTimeoutSeconds` (Default 120); alle vier Felder sind in der Feld-Registry aus 4.9 registriert und damit selbstkonfigurierbar · ist die Liste leer, wird das `SubAgent`-Plugin für diesen Agenten **gar nicht** registriert (das Modell sieht die Funktion nicht) · Validierung inline und lokalisiert (Tiefe 0 = keine Delegation, Budget ≥ 1, Timeout im sinnvollen Bereich) · Änderungen gelten ab der nächsten Antwort, ohne Neustart · ein Agent kann sich selbst als Subagent wählen – das ist erlaubt, aber durch Tiefen- und Budgetgrenze gedeckelt · Deaktivieren/Entfernen eines Subagenten im Agent-Editor wird im aufrufenden Agenten als ungültige ID behandelt (Fehlertext an das Modell, kein Absturz) · alle Texte lokalisiert (`AgentEditor.Subagent*`) · Tests für Validierung und Plugin-Registrierung grün |

---
## 🔌 Phase PA: Plugin-gelieferte Agenten (dynamisch + Token-sparende Datenbeschaffung)

> **Ziel:** Ein Plugin stellt dem Host **eigene Agenten zur Verfügung** – statisch (feste Definitionen) oder dynamisch aus seinen Daten (Beispiel BookStack: ein Agent pro Buch, ein Agent über alle Bücher). Die Agenten erscheinen im Agent-Picker unter dem Plugin, sind sofort nutzbar und verschwinden beim Deaktivieren des Plugins wieder. Inhalte aus dem Plugin werden **nicht** vorab in den Systemprompt geschrieben, sondern vom Agenten **gezielt nachgeladen** (Tool-Aufruf, Ergebnis als Funktionsnachricht) – dadurch zahlen Sitzungen nur die Tokens, die sie wirklich benötigen. Verträge, Katalog und Policy liegen UI-frei in `Core`, Darstellung und Dialoge in `src/App`.
> **Abgrenzung:** Kein generischer „Agent-Marktplatz" und kein Nachladen fremder Plugins – ein Plugin-Agent darf **nur** Funktionen seines eigenen Plugins anbieten. Es entsteht kein zweiter Agenten-Speicher: ein Plugin-Agent ist ein **virtueller, schreibgeschützter** Eintrag; bearbeiten heißt „Kopie als eigener Agent" (PA.7). Plugin-Texte werden vom Plugin geliefert, der Host lokalisiert ausschließlich seine eigene Oberfläche (`PluginAgent.*`). Rechte-Freigabe (3.9/3.10) und Freigabestufe (5.12) gelten unverändert auch für Plugin-Agenten.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| PA.1 | Beitrags-Vertrag für Plugin-Agenten (`IPluginAgentProvider`) | ☐ | P1 | - | `src/Core/Plugins/Contracts/IPluginAgentProvider.cs` spezialisiert `IAgentWorkspacePlugin` und liefert `Task<IReadOnlyList<PluginAgentDefinition>> GetAgentsAsync(PluginAgentContext context, CancellationToken ct)` sowie `event EventHandler? AgentsChanged` · `PluginAgentDefinition` (Record) enthält `Id` (eindeutig **innerhalb** des Plugins), `Name`, `Description`, `SystemPrompt`, `FunctionNames` (`null` = alle Funktionen des Plugins, sonst nur diese Teilmenge), optional `IconKey`, `SortOrder`, `Tags` und `ContextStrategy` (`OnDemand` = Default, `Preloaded` = PA.5, `Both`, `None`) · zusätzlich liegen im selben Ordner `PluginAgentContext` (Anfragedaten: Sitzung, aktive Sprache, optionaler Suchbegriff), `PluginAgentFunction` (`Role` = `Search`/`Get`/`Action`, `KeywordHint`, `DefaultLimit`, `SnippetLength`) und `PluginDataQuery`/`PluginDataResult` (PA.4) · der Vertrag enthält **keine** Avalonia-, Semantic-Kernel- oder Host-Service-Typen; ein Plugin kann ihn ohne Host-Referenz implementieren · `GetAgentsAsync` darf mehrfach aufgerufen werden (Katalog-Aktualisierung) und liefert bei gleichen Daten denselben Agenten mit derselben `Id` · `AgentsChanged` meldet dynamische Änderungen (z. B. ein neues Buch) ohne Polling · **keine** sichtbaren Host-Texte im Vertrag · Contract-Test prüft, dass ein Fake-Provider komponierbar ist und die Vertragsassembly frei von UI-Typen bleibt |
| PA.2 | Katalog-Aggregation in Core (`IPluginAgentCatalog`) | ☐ | P1 | PA.1 | `IPluginAgentCatalog` führt `BuiltInAgentCatalog`, gespeicherte Agenten (`IAgentConfigStore`) und alle Plugin-Agenten zu **einer** Quelle zusammen; alle Verbraucher (Chat-Agent-Picker, Editor-Auswahl) beziehen ihre Liste nur noch hierüber · Plugin-Agent-IDs werden namespaced (`plugin:{pluginId}:{agentId}`), sodass ein Konflikt mit benutzerdefinierten Agenten unmöglich ist; bei Gleichstand gewinnt der benutzerdefinierte Agent, doppelte Plugin-IDs desselben Plugins werden mit Log verworfen · Aktivieren/Deaktivieren eines Plugins sowie `AgentsChanged` aktualisieren den Katalog **live** (entprellt, ohne Neustart, ohne den UI-Thread zu blockieren) · ein Plugin, das in `GetAgentsAsync` wirft oder das Zeitlimit (Default 10 s) reißt, wird mit Log-Warnung übersprungen; Agenten anderer Plugins bleiben vollständig erhalten (kein Alles-oder-nichts) · Deaktivieren entfernt Agenten und Funktionen; eine Sitzung, die auf einen verschwundenen Plugin-Agenten zeigt, fällt ohne Absturz auf „ohne Agent" zurück und zeigt einen lokalisierten Hinweis · ein Plugin-Agent kann **ausschließlich** Funktionen seines eigenen Plugins aktivieren; deklarierte fremde Funktionsnamen werden verworfen und protokolliert (keine Rechteausweitung) · Tests mit Fake-Providern für Merge, Namespacing, Duplikate, Fehler/Timeout, Live-Aktualisierung und Sitzungs-Fallback grün |
| PA.3 | Chat und Sitzung: Plugin-Agenten auswählbar und nutzbar | ☐ | P1 | PA.2 | Der Agent-Picker im Chat listet Plugin-Agenten **gruppiert nach Plugin** (Gruppenkopf = Plugin-Name, nicht auswählbar) mit Name, einzeiliger Beschreibung als Tooltip und Badge „Vom Plugin" · die Auswahl wird in `ChatSession.AgentId` als namespaced ID gespeichert; ältere Sitzungen laden unverändert · die Auswahl startet eine Sitzung wie jeder andere Agent: Systemprompt, Funktionsumfang (`FunctionNames`) und Icon kommen aus der Definition, Reasoning-Stufe (MP.11) und Freigabestufe (5.12) bleiben pro Sitzung einstellbar · ist das Plugin nicht geladen, bleibt der Chat bedienbar, zeigt einen lokalisierten Hinweis am Agenten-Namen und sendet ohne Agent-Funktionen · Plugin-Agenten sind **schreibgeschützt**: „Bearbeiten" öffnet statt des Editors die Aktion „Als eigenen Agenten speichern" (PA.7) · der Wechsel des Agenten innerhalb einer Sitzung entfernt Prompt und Funktionen des vorherigen Agenten sofort, ohne Reste im nächsten Request · alle Host-Texte lokalisiert (`PluginAgent.*`) · Tests für Auswahl-Persistenz, Fallback ohne Plugin und Funktionsumfang pro Agent grün |
| PA.4 | Token-Sparen durch gezielte Datenbeschaffung (Abruf-Tools statt Vorwissen) | ☐ | P1 | PA.1 | Regel im Vertrag: ein Plugin-Agent bettet **keine** Massendaten in `SystemPrompt` ein; Inhalte werden über als Datenabruf markierte Funktionen geholt (`Search`/`Get`) statt vorab geladen · der Host erzwingt Obergrenzen unabhängig vom Plugin: Default 8 Treffer, 400 Zeichen je Auszug, harte Deckelung des Gesamtergebnisses (Default 8 000 Zeichen) mit lokalisiertem Kürzungshinweis („weitere Treffer vorhanden – Suche verfeinern") · `PluginDataResult` liefert ausschließlich kompakte Trefferlisten (Id, Titel, Auszug), nie ganze Dokumente; Volltext nur über einen expliziten `Get`-Aufruf mit Id · identische Abrufe (gleiche Funktion + gleiche Argumente) je Sitzung werden aus einem Sitzungs-Cache bedient (Default 10 min TTL), sodass eine Rückfrage keine neuen Tokens kostet; der Cache wird bei Agent-Wechsel und Sitzungsende verworfen · der Host hängt dem Systemprompt nur einen kurzen, lokalisierten Nutzungshinweis an („Nutze search/get für Inhalte, statt zu raten"), niemals die Daten selbst · Akzeptanznachweis: eine Sitzung mit einem Buch-Agenten enthält vor dem ersten Tool-Aufruf **keinen** Buchinhalt im Prompt; das Ergebnis landet als Funktions-/Tool-Nachricht in der Sitzung und ist im Tool-Log (5.4) sichtbar · Tests für Limitierung, Kürzung, Cache-Treffer und „kein Inhalt im Prompt" grün |
| PA.5 | Optionaler kompakter Vorab-Kontext je Agent (`IPluginAgentContextProvider`) | ☐ | P2 | PA.2 | Plugins, die eine **kleine** Zusammenfassung liefern können, implementieren zusätzlich `IPluginAgentContextProvider` mit `Task<PluginAgentContextData> GetContextAsync(PluginAgentContext, CancellationToken)`; das Ergebnis enthält Text, `EstimatedTokens` und `GeneratedAt` · der Host kürzt auf ein Budget (Default 1 500 Tokens, einstellbar) und markiert die Kürzung lokalisiert („Kontext gekürzt") · der Kontext wird **lazy** beim ersten Senden einer Sitzung geholt (parallel zum Modell-Warmup, ohne den ersten Token zu verzögern) und je Sitzung zwischengespeichert; TTL (Default 10 min) und ein Knopf „Kontext aktualisieren" holen ihn neu · schlägt der Abruf fehl oder dauert er länger als das Zeitlimit (Default 15 s), startet die Antwort **ohne** Vorab-Kontext mit lokalisiertem Hinweis statt zu blockieren · die Statuszeile zeigt Herkunft und Umfang („Kontext: BookStack · 12 Kapitel · aktualisiert 14:32") · `ContextStrategy` entscheidet, ob ein Agent nur on-demand (PA.4), nur vorab, beides oder gar keinen Kontext nutzt · Tests für Budget-Kürzung, TTL/Refresh, Fehlerdegradation und Strategie-Auswahl grün |
| PA.6 | Plugin-Agenten in UI und Plugin-Manager sichtbar machen | ☐ | P2 | PA.3 | Der Plugin-Manager zeigt je Plugin „stellt N Agenten bereit" mit aufklappbarer Liste (Name + Kurzbeschreibung) und einem Hinweis, wenn das Plugin erst nach Aktivierung Agenten liefert · Aktivieren/Deaktivieren blendet die Agenten im Picker sofort ein bzw. aus, ohne Neustart und ohne Sprung in der laufenden Sitzung · der Picker ist per Tastatur bedienbar (Gruppen überspringbar, Suche filtert auch Plugin-Agenten) und zeigt bei vielen Agenten eine Zählerzeile je Plugin · hat ein Plugin keine Agenten, ist nichts sichtbar (keine leeren Gruppen) · ein fehlerhaftes Plugin erzeugt keine kaputte Liste, sondern einen lokalisierten Hinweis am Plugin-Eintrag · alle Host-Texte lokalisiert (`PluginAgent.*`, `PluginManager.Agents.*`) · ViewModel-Tests für Gruppierung, Zählung und Live-Aktualisierung grün |
| PA.7 | Kopie eines Plugin-Agenten als eigener Agent (Provenienz + Funktionsumfang) | ☐ | P2 | PA.3, 4.9 | „Als eigenen Agenten speichern" erzeugt einen normalen `AgentConfig` mit Prompt, Temperatur, Reasoning-Standard und Funktionsumfang der Definition; die Kopie trägt `SourcePluginId`, `SourceAgentId` und `SourceVersion` (nur Herkunftsnachweis, **kein** Auto-Update) · in der Kopie lassen sich die übernommenen Funktionen einzeln abwählen; die Felder sind in der Feld-Registry aus 4.9 registriert und damit selbstkonfigurierbar · wird das Quell-Plugin deaktiviert oder aktualisiert, bleibt die Kopie funktionsfähig bzw. zeigt lokalisiert „Quell-Plugin nicht mehr aktiv" · Namen werden beim Kopieren eindeutig gemacht (Suffix „(Kopie)"), IDs neu vergeben · alle Texte lokalisiert (`AgentEditor.PluginSource.*`) · Tests für Kopie, Funktionsauswahl, Eindeutigkeit der IDs und Provenienz-Roundtrip grün |
| PA.8 | Referenz-Beispiel und Doku: BookStack-Agentenmuster | ☐ | P2 | PA.6, PB.1 | Ein Beispiel-Plugin (nicht Teil des App-Builds) demonstriert alle drei Muster: **ein Agent pro Buch** (dynamische Liste aus der API, `AgentsChanged` nach Aktualisierung), **ein Agent über alle Bücher** (Suchfunktion statt Vorwissen) und **Token-Nachweis** (Sitzung mit Buch-Agent: Prompt bleibt klein, Inhalte kommen ausschließlich als Tool-Ergebnis) · `implemented.md`-Eintrag mit Datum, Dateien, Verifikation und Entscheidungen · `SKILL.md` um Plugin-Agent-Autorenwissen erweitert (Vertrag, Grenzen, Caching, typische Fehler) · manueller Prüfablauf dokumentiert und durchgeführt (Plugin aktivieren, Agent wählen, Frage stellen, Tool-Log prüfen, Plugin deaktivieren) · das Beispiel fordert nur die Rechte an, die es wirklich nutzt |

> **Festgelegte Entscheidungen:** Plugin-Agenten sind **virtuelle, schreibgeschützte** Katalogeinträge (kein Schreiben in den Agenten-Speicher; Bearbeiten = Kopie) · IDs sind namespaced (`plugin:{pluginId}:{agentId}`), benutzerdefinierte Agenten haben bei Konflikten Vorrang · ein Plugin-Agent darf **nur** Funktionen seines eigenen Plugins aktivieren (keine Rechteausweitung, Rechte-Freigabe bleibt Pflicht) · **kein** Vorwissen-Ballast im Systemprompt: Inhalte kommen on-demand über `search`/`get`-Funktionen (PA.4), optional ergänzt um einen kleinen, budgetierten Vorab-Kontext (PA.5) · Grenzen für Treffer, Auszüge und Gesamtgröße werden im **Host** durchgesetzt, nicht im Plugin · Sitzungs-Cache für identische Datenabrufe, Verwerfen bei Agent-Wechsel und Sitzungsende · Plugin-Texte werden nicht vom Host lokalisiert; der Host lokalisiert nur seine Oberfläche (`PluginAgent.*`) · Fehler und Zeitüberschreitungen eines Plugins degradieren isoliert (Log + Hinweis), nie mit Absturz oder Verlust der anderen Agenten.

---

## 🧰 Phase BP: Erweiterte Built-in-Plugins (Kontext aus Host, Suche, Werkzeuge)

> **Ziel:** Die eingebauten Plugins (`Time`, `FileIO`, `Http`, `SystemInfo`, `WebScraper`, `UtcpBridge`) um die Funktionen erweitern, die im Alltag am häufigsten Tokens sparen: Zugriff auf **Zwischenablage**, **Dateisuche** statt Datei-Raten, **Git-Delta** statt Repo-Lesen, **Fenster-Kontext der laufenden Anwendung** (abgestufte Kette Text → Screenshot) sowie **Prozess-Sicht** und ein kleines **Notiz-Gedächtnis**. Alle Plugins liegen in `src/Core/Plugins/BuiltIn/`, sind UI-frei, werden in `BuiltInPlugins.Create` registriert und respektieren Rechte-Freigabe (3.9/3.10) und Freigabestufe (5.12).
> **Abgrenzung:** **Kein** Kommando-Ausführer (`run_command`/Shell), **kein** UI-Automation-*Handeln* (Klicks/Tastatur), **keine** OCR (das Vision-Modell liest den Screenshot), **kein** MCP-Nachbau (dafür existiert `UtcpBridgePlugin`). Lesende Werkzeuge sind Default; alles, was Zustand verändert, ist ausdrücklich als solches markiert.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| BP.1 | Rechte-Modell erweitern: `Clipboard`, `Screen`, `Processes` | ☐ | P1 | - | `PluginPermission` erhält `Clipboard = 8`, `Screen = 16`, `Processes = 32`; `All` enthält sie · pro neuem Recht existieren lokalisierte Label-/Hint-Keys (`PluginManager.Permission.*`) in **beiden** Sprachen · `PluginPermissions.Format`/`Parse` verarbeiten die neuen Flags inklusive Roundtrip; ältere gespeicherte Freigaben laden unverändert · der Dialog aus 3.10 zeigt die neuen Zeilen automatisch · Tests für Format/Parse-Roundtrip und Parität der Lokalisierungs-Keys grün | 
| BP.2 | Plugin `Clipboard` (lesen/schreiben) | ☐ | P1 | BP.1 | Kernel-Plugin `Clipboard` mit `read_clipboard()` (Text, hart gekürzt auf 8 000 Zeichen mit lokalisiertem Kürzungshinweis) und `write_clipboard(text)` · Textinhalte werden als Text gemeldet, Bilder/Dateilisten als lokalisierter Hinweis „kein Text in der Zwischenablage" · `IClipboardReader`/`IClipboardWriter` werden nicht dupliziert, sondern als optionaler Konstruktor-Parameter genutzt (Fallback: lokalisierter Fehlertext statt Ausnahme) · benötigt `PluginPermission.Clipboard`; fehlt die Freigabe, liefert die Funktion einen Fehlertext und wirft nicht · kein Zugriff außerhalb des UI-Threads nötig (Aufruf wird auf den Dispatcher marshallt) · Tests mit Fake-Reader/-Writer für Erfolg, Kürzung und fehlende Freigabe grün | 
| BP.3 | Plugin `FileIO` um `search_files` und `read_file_range` erweitern | ☐ | P1 | - | `search_files(pattern, glob?, maxResults = 20, contextLines = 0)` durchsucht Dateien unter dem Arbeitsverzeichnis (Regex, `IgnoreCase`, binäre/zu große Dateien > 1 MB übersprungen) und liefert pro Treffer Pfad, Zeilennummer und optional Kontextzeilen; Obergrenzen werden im Host durchgesetzt (Default 20 Treffer, 400 Zeichen je Treffer) mit lokalisiertem Kürzungshinweis · `read_file_range(path, startLine, lineCount)` liest einen Ausschnitt statt der ganzen Datei · Pfad-Ausbrüche (`..`, absolute Pfade außerhalb des Arbeitsverzeichnisses) werden abgewiesen · Treffer sind deterministisch sortiert (Pfad, dann Zeile) · Tests für Treffer, Limits, Ausbruchsversuch und Zeilenausschnitt grün | 
| BP.4 | Plugin `Git` (read-only) | ☐ | P2 | - | Kernel-Plugin `Git` mit `git_status()`, `git_diff(path?, staged?)`, `git_log(maxCount = 10)`, `git_show(reference)` – **ausschließlich** lesende Befehle, ausgeführt per `ProcessStartInfo` mit `ArgumentList` (keine Shell-Interpretation) · arbeitet nur in einem erkannten Repository, sonst lokalisierter Fehlertext · Ausgaben werden token-bewusst gekürzt (Default 8 000 Zeichen, Diff zusätzlich auf 400 Zeilen) mit lokalisiertem Hinweis · Timeout (Default 10 s) ⇒ lokalisierter Fehlertext statt Hänger · benötigt `PluginPermission.FileSystem`; fehlt sie, Fehlertext · Tests mit temporärem Repo (Fixture) für Status, Diff, Log, Nicht-Repo und Timeout grün | 
| BP.5 | Plugin `WindowContext`: aktives Fenster, Fenstertext, Screenshot | ☐ | P2 | BP.1 | Abstufung nach Kosten: `get_active_window()` liefert Titel, Prozessname, Fenstergröße und Monitor (~20 Tokens); `get_window_text(titlePart?)` liest den sichtbaren Text über UI Automation (Control-Baum, gekürzt auf 4 000 Zeichen, lokalisierter Kürzungshinweis) · `screenshot(monitor = 0)` und `screenshot_window(titlePart)` erfassen das Bild über Win32 (`PrintWindow`/`BitBlt`, **kein** NuGet-Paket) und liefern es als `ImageContent` der Nachricht bei; **vorher** wird `ModelCatalogEntry.SupportsVision` geprüft – ohne Vision-Modell ein lokalisierter Fehlertext, kein Blindflug-Versand · benötigt `PluginPermission.Screen`, der Screenshot zusätzlich die Freigabestufe (5.12) `Manual`/`AllowForSession` als Pflicht (im `Autopilot`-Modus verweigert der Host und erklärt es lokalisiert) · plattformgebunden: unter Nicht-Windows lokalisierter Fehlertext, `[SupportedOSPlatform("windows")]` · Multi-Monitor-fähig, Bild wird vor dem Versand auf max. 1600 px Kantenlänge skaliert · Tests für Fenster-Enumeration-Fakes, Vision-Guard, Freigabe-Guard und Skalierung grün (echter Bildschirmzugriff nicht im Test) | 
| BP.6 | Plugin `Processes` (read-only) | ☐ | P2 | BP.1 | `list_processes(top = 10, sortBy = "memory")` liefert Name, PID, CPU-Anteil und Arbeitsspeicher der auffälligsten Prozesse; `get_process_info(pidOrName)` liefert Pfad, Startzeit, Speicher, Threadzahl · ausschließlich lesend, keine Beendigung, keine Prioritätsänderung · benötigt `PluginPermission.Processes`; ohne Freigabe lokalisierter Fehlertext · Zugriff auf Prozesse ohne Rechte wird übersprungen statt die Liste abzubrechen · Ausgabe kompakt tabellarisch (max. 20 Zeilen) · Tests mit Fake-Provider für Sortierung, Limit und Rechte-Fehler grün | 
| BP.7 | Plugin `Notes`: kleines Gedächtnis über Sitzungen hinweg | ☐ | P3 | - | Kernel-Plugin `Notes` mit `remember(topic, text)` und `recall(topic?)` auf einer lokalen `notes.json` unter `%APPDATA%\AvaloniaAgentWorkspace\` (atomares Schreiben, `lock`) · `recall` ohne Thema liefert die letzten Einträge (max. 10, je 400 Zeichen, lokalisiert gekürzt); mit Thema Prefix-Suche, `IgnoreCase` · Einträge tragen Zeitstempel und optionale Agent-Id, damit Notizen zuordenbar bleiben; Löschen nur über die Datei, **kein** `forget`-Tool im ersten Schritt · benötigt `PluginPermission.FileSystem`; fehlt sie, Fehlertext · keine Sitzungs-, sondern bewusst nutzerweite Ablage (im Systemprompt-Hinweis klar benannt, lokalisiert) · Tests für Schreiben/Lesen, Kürzung, Themenfilter und defekte Datei grün | 
| BP.8 | Doku, Systemprompt-Hinweise und manuelle Verifikation | ☐ | P2 | BP.2, BP.3, BP.5 | `implemented.md`-Eintrag mit Datum, Dateien, Verifikation, Entscheidungen und Gotchas · `SKILL.md` um „welches Built-in-Plugin wofür, welche Kosten in Tokens" erweitert (Entscheidungshilfe Text → UI Automation → Screenshot) · die neuen Plugins werden in `BuiltInPlugins.Create` registriert und erscheinen im Plugin-Manager mit lokalisiertem Namen und Beschreibung · alle sichtbaren Texte über Resource-Keys (`Plugin.BuiltIn.*`) in beiden Sprachen · manueller Prüfablauf dokumentiert und durchgeführt (Freigabe erteilen/verweigern, Screenshot mit Vision- und Nicht-Vision-Modell, Suche im Repo) |

> **Festgelegte Entscheidungen:** Alle neuen Built-ins sind **read-only** mit Ausnahme von `write_clipboard` und `remember`; es gibt **keinen** Shell-/Kommando-Ausführer als Built-in · Screenshot ist die **letzte** Eskalationsstufe (erst `get_active_window`, dann `get_window_text`, dann `screenshot`) und nur mit Vision-Modell **und** Freigabestufe `Manual`/`AllowForSession` · Screenshots sind teuer (~1.000–2.000 Tokens) und werden vor dem Versand skaliert · Binaries/OCR/PDF/DOCX bleiben bewusst draußen (NuGet-Begründung nötig, eigener Task bei Bedarf) · Rechte werden **deklariert und geprüft** (Fehlertext statt Ausnahme), nicht stillschweigend vorausgesetzt · jede Obergrenze (Treffer, Zeichen, Zeilen, Bildkante) wird im **Host** durchgesetzt, nicht dem Plugin überlassen.

---

## ✅ Phase 7: CI/CD, Versionierung & Distribution

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 7.6 | Code-Signing vorbereiten (Secrets, optional aktivierbar) | ☐ | P2 | 7.4 | Signierte Binaries ohne Workflow-Änderung |

---

## ✅ Phase 8: Advanced Features (Post-MVP)

> **Verschoben:** Feature **8.3** (Trigger System) ist als **Phase TR** ausgeplant – inklusive Bestätigung per Toast und Start-Trigger.

| # | Feature | Priority | Notes |
|---|---------|----------|-------|
| 8.1 | Multi-Agent Workflows / Agent Swarm | P1 | Pipeline: Agent A → B → C (setzt auf **Phase SA** auf: Delegation und Anzeige existieren dann bereits) |
| 8.2 | Visual Graph Editor (NodeNetwork/PanAndZoom) | P2 | Drag-drop agent pipelines |
| 8.4 | Vector DB / RAG (Qdrant, Chroma, In-Memory) | P1 | Document memory for agents |
| 8.6 | Token & Cost Dashboard | P2 | Usage analytics |

---

## 🆕 Phase PB: Beispiel-Plugins (`src/Plugins/`)

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| PB.1 | Grundgerüst `src/Plugins/`: gemeinsame Build-Einstellungen, Deploy-Target in den Plugin-Ordner, Solution-Einträge | ☐ | P1 | - | `src/Plugins/` enthält alle nötigen Projektdateien · drei Beispielprojekte sind in `AvaloniaAgentWorkspace.slnx` eingetragen · ein Build legt das jeweilige Plugin unter `%APPDATA%\AvaloniaAgentWorkspace\plugins\{id}\{version}` ab (Ordner-ID kleingeschrieben, Version als gültige NuGet-Version) · im Plugin-Ordner liegt **keine** vom Host geteilte Assembly |
| PB.2 | Beispiel-Plugin „Uhrzeit" (nur Agent-Funktionen) | ☐ | P1 | PB.1 | Nach Aktivierung im Plugin-Manager sind die Uhrzeit-Funktionen als Kernel-Plugin registriert und werden im Chat aufgerufen · benötigt keine Rechte-Freigabe |
| PB.3 | Beispiel-Plugin „Rechner" (Agent-Funktionen + eigene UI-Seite) | ☐ | P1 | PB.1 | Rechenfunktionen im Chat nutzbar · eigene Navigationsseite erscheint nach Aktivierung mit lokalisiertem Titel, Icon und Sortierung und rechnet korrekt · Deaktivieren entfernt Seite und Funktionen |
| PB.4 | Beispiel-Plugin „Notizen" (UI-Seite + `FileSystem`-Freigabe) | ☐ | P1 | PB.1 | Plugin fordert `FileSystem` an · Aktivieren ohne Freigabe wird mit Rechte-Fehler abgelehnt · nach Freigabe speichert die Seite Notizen dauerhaft unter `%APPDATA%` und die Agent-Funktionen lesen sie |
| PB.5 | Doku und manuelle Verifikation nachziehen | ☐ | P2 | PB.2, PB.3, PB.4 | `implemented.md`-Eintrag mit Datum, Dateien, Verifikation, Entscheidungen und Gotchas · `SKILL.md` um Plugin-Autoren-Wissen erweitert · manueller Prüfablauf dokumentiert und durchgeführt (Build, Tests, Aktivieren/Deaktivieren) |

> **Festgelegte Entscheidungen:** Beispiel-Plugins liegen in `src/Plugins/` (eigene Projekte, **kein** Teil des App-/Core-Builds) · Auslieferung über ein Build-Target direkt in den Plugin-Ordner, geladen wird ausschließlich über den bestehenden Plugin-Manager (kein Auto-Load im Host) · Beispiele: Uhrzeit (Agent), Rechner (Agent + UI), Notizen (UI + Rechte-Demo) · **keine** automatisierten Tests, nur manuelle Verifikation.

---


## 🔁 Querschnittsanforderungen (gelten für JEDEN UI-Task)

1. Alle sichtbaren Texte über Resource-Keys – **kein Literal** in `.axaml`/`.cs` (siehe `.github/instructions/localization.instructions.md`).
2. Kompilierte Bindings (`x:DataType`) in jeder View.
3. Jede View hat ein ViewModel mit `[ObservableProperty]` / `[RelayCommand]` – keine Logik im Code-Behind.
4. Neue Sprache = **1 JSON-Datei** + 1 Eintrag in `LocalizationOptions`.
5. Task gilt erst als fertig, wenn `dotnet build` **und** `dotnet test` grün sind.
6. **UI-Bausteine kommen aus PleasantUI** (Theme, `NavigationView`, `ContentDialog`, `ProgressRing`, …) – Ausnahme sind Benachrichtigungen: die kommen aus Avalonia (`WindowNotificationManager`, siehe Phase TN). Keine eigenen Farb-, Radius- oder Schatten-Literale; Abweichungen nur mit Begründung im `implemented.md`-Eintrag.
7. **Neue Agent-Einstellungen sind selbstkonfigurierbar:** Jedes neue Feld, das das Verhalten eines Agenten steuert (Modell, Temperatur, Reasoning-Stufe, Vorlesen, Trigger-/Benachrichtigungsverhalten, …), wird in der Feld-Registry aus Task 4.9 registriert – dadurch erscheint es automatisch im Selbstkonfigurations-Plugin und im Bestätigungsdialog. Ausnahmen werden im `implemented.md`-Eintrag begründet.

---

## 🤖 LLM Implementation Prompts (Sequential)

> Use these prompts in order when implementing each phase.

### Prompt 1: Core Setup
```
Create a .NET 8 Avalonia solution (src/Core library + src/App UI host) with CommunityToolkit.Mvvm. Configure DI in App.axaml.cs. Implement SemanticKernelService connecting to LM Studio (http://localhost:1234/v1) via OpenAI-compatible connector. Create MainWindow with SplitView navigation and placeholder views. Define core models: AgentConfig, PluginMetadata, ChatMessageModel, PromptTemplate. Add localization infrastructure: ILocalizationService, JSON resources Lang/de.json + Lang/en.json, LocalizeExtension markup extension, runtime culture switching, and LocalizationCompletenessTests.
```

### Prompt 2: Native Plugins & MCP
```
Implement SK Core Plugins (FileIO, Time, Http). Create SystemInfoPlugin, UtcpBridgePlugin, WebScraperPlugin with [KernelFunction] attributes. Build LocalMcpAdapter that connects to MCP servers via stdio/SSE, discovers tools via JSON-RPC, and dynamically registers them as SK functions. Add UI for MCP server config (path or URL).
```

### Prompt 3: Dynamic NuGet Plugin Loader
```
Create DynamicPluginLoader using NuGet.Protocol. Search NuGet v3 API, download packages to /plugins/{id}/{version}, load target-framework DLLs into collectible AssemblyLoadContext, scan for [KernelFunction] attributes, register with SK Kernel. Implement Unload() for clean removal. Add permission system (FS, Network, System) and secure API key storage per plugin.
```

### Prompt 4: Agent Studio & Prompt Builder
```
Build AgentEditorView/ViewModel for creating/editing agent configs (system prompt, temperature, plugins) as JSON. Build PromptBuilderView/ViewModel with CO-STAR framework (Context, Objective, Style, Tone, Audience, Response) and live preview. Add variable injection ({{current_date}}, {{user_name}}, etc.). Implement Prompt Optimizer meta-agent. Add A/B testing workbench. Export/import Agent Cards.
```

### Prompt 5: Chat UI
```
Create ChatView/ViewModel with: real-time streaming from LM Studio, Markdown rendering, expandable tool execution logs (function, params, result), agent switcher dropdown. Add Tool Execution Inspector panel (raw JSON payloads). Implement system tray + global hotkey (Alt+Space) for overlay mode.
```

### Prompt 6: Plugin Marketplace
```
Build PluginMarketplaceView for searching/installing NuGet packages. Build PluginManagerView for managing loaded plugins (enable/disable/uninstall). Integrate with DynamicPluginLoader. Add per-plugin settings UI for API keys and permissions.
```

### Prompt 7: CI/CD & Distribution
```
Set up GitVersion.yml and GitVersion.MsBuild. Create .github/workflows/ci.yml running restore, build, test and a localization completeness check, uploading artifacts. Add Velopack packaging (vpk pack) and .github/workflows/release.yml triggered by tags that publishes installer + update feed to GitHub Releases. Add an in-app update check using Velopack's UpdateManager with localized UI strings.
```

### Prompt 8: Advanced Features
```
Implement Multi-Agent Workflows (pipeline A→B→C), Visual Graph Editor (NodeNetwork/PanAndZoom), Trigger System (Cron/File/Webhook), Vector DB/RAG, Adaptive Cards, Token Dashboard. Add localization of built-in default prompts and a CSV export/import tool for translation keys.
```

> **Pflicht bei jeder Implementierung:** Nach grünem Build/Test Task aus `plan.md` entfernen, in `implemented.md` eintragen und das Wissen in `.github/skills/avalonia-agent-workspace/SKILL.md` ergänzen (Regeln W1–W6).

---

## ❓ Clarifying Questions for Additional Features

Before implementing advanced features, please confirm:

### Core Scope
1. **Target Framework:** .NET 8 LTS or .NET 9 (current)? → **entschieden:** alle Projekte zielen auf `net10.0`; die Migration ist abgeschlossen.
2. **LM Studio Only?** → **entschieden:** nein, mehrere Provider als Profile (LM Studio, OpenRouter, Ollama, generisch OpenAI-kompatibel); Azure OpenAI bleibt vorerst außen vor (Phase MP).
3. **Plugin Isolation:** Is `AssemblyLoadContext` (collectible) sufficient, or need process isolation?

### Advanced Features Priority
| Feature | Include? | Priority | Notes |
|---------|----------|----------|-------|
| **Multi-Agent Workflows** (Pipeline A→B→C) | ☐ Yes / ☐ No | P1/P2 | Core orchestration |
| **Visual Graph Editor** (NodeNetwork) | ☐ Yes / ☐ No | P2 | Drag-drop pipelines |
| **Trigger System** (Cron/File/Webhook) | ☐ Yes / ☐ No | P2 | Background execution |
| **Vector DB / RAG** (Qdrant/Chroma/In-Memory) | ☐ Yes / ☐ No | P1 | Document memory |
| **Adaptive Cards** (Dynamic UI from Agent) | ☐ Yes / ☐ No | P2 | Structured responses |
| **Token/Cost Dashboard** | ☐ Yes / ☐ No | P2 | Usage analytics |

### Security & Distribution
4. **Plugin Signing:** Require signed packages? Verify signatures?
5. **Velopack Updates:** Public GitHub releases or private feed?
6. **Telemetry:** Opt-in usage analytics?

### 🌍 Mehrsprachigkeit (i18n)
| # | Frage | Vorschlag / Empfehlung |
|---|-------|------------------------|
| 7 | Welche Sprachen zum Start? | **Deutsch + Englisch** |
| 8 | Standardsprache? | Systemsprache, Fallback **Englisch** |
| 9 | Sprachwechsel zur Laufzeit (ohne Neustart)? | **Ja** |
| 10 | Woher kommen Übersetzungen? | Manuell + optional LLM-gestützt (lokales Modell) |
| 11 | Resource-Format? | **JSON** (diff-freundlich) statt `.resx` |
| 12 | Sollen eingebaute Prompt-Vorlagen ebenfalls lokalisiert werden? | Ja (Task 8.7) |
| 13 | Rechts-nach-links-Sprachen (z. B. Arabisch) geplant? | Nein → Layout bleibt LTR |

### Performance & Plattform
14. **Zielplattformen:** Windows-only oder auch Linux/macOS (Velopack-Support prüfen)?
15. **Offline-Betrieb:** Muss die App vollständig ohne Internet laufen (NuGet-Marketplace dann optional)?

### 📱 Telegram-Bot (Phase TG)
| # | Frage | Vorschlag / Empfehlung |
|---|-------|------------------------|
| 16 | Bot-Token vorhanden? | Nein – muss der Nutzer einmalig über **@BotFather** anlegen; die App nimmt ihn nur entgegen (Task TG.6) |
| 17 | Wer darf den Bot benutzen? | **Nur freigegebene Chat-Ids** (Allow-List, Pflicht) – der Bot steuert lokale Werkzeuge |
| 18 | Werkzeug-Freigabe auf dem Telefon? | Rückfrage **im Telegram-Chat** mit Inline-Tasten, Timeout ⇒ Ablehnung (TG.3) |
| 19 | Spracherkennung lokal oder über Provider? | Beides möglich (OpenAI-kompatibler Endpunkt); Default: **nicht konfiguriert** ⇒ Bot verweist auf Text |
| 20 | Antworten auch als Sprachnachricht? | **Optional** – nur wenn eine Stimme/Encoder verfügbar ist; Default: Text |

---

## 📝 Progress Tracking

- ☐ = Not Started · 🔄 = In Progress · ✅ = Done (→ danach nach `implemented.md` verschieben)

**Ablauf pro Task:**
1. Task in `plan.md` auf 🔄 setzen
2. Implementieren
3. `dotnet build` + `dotnet test` grün
4. Task-Zeile aus `plan.md` löschen
5. Eintrag in `implemented.md` (Format siehe W2)
6. Erkenntnisse in passende Skill-/Instruction-Datei schreiben (W4)

**Current Phase:** 1 | **Next Milestone:** Core App + i18n-Grundgerüst lauffähig mit LM Studio Chat
