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

---

## ✅ Phase 4: Agent Builder & Prompt Builder

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 4.7 | Prompt A/B Testing Workbench | ☐ | P2 | 4.2 | Compare 2 agents side-by-side |
| 4.9 | Selbstkonfiguration: Agent ändert seine eigene Konfiguration per Semantic-Kernel-Plugin – nur nach Bestätigung | ☐ | P1 | 4.2, 5.4 | Das eingebaute Kernel-Plugin `AgentConfig` stellt dem Modell Funktionen wie `get_configuration`, `propose_change` und `apply_change` bereit (Name/Beschreibung, System-Prompt, Modell, Temperatur, MaxTokens, aktivierte Plugins) · **jede** Änderung läuft über einen Bestätigungsdialog (`PleasantUI` `ContentDialog`) und wird **erst nach Zustimmung** gespeichert – ohne Zustimmung bleibt das Profil unverändert und das Modell erhält ein Ergebnisfeld „vom Benutzer abgelehnt" statt einer Ausnahme · der Dialog zeigt eine **Vorher/Nachher-Gegenüberstellung nur der geänderten Felder** samt Agent-Name, mit den Aktionen *Übernehmen* und *Verwerfen* · das Plugin kennt das Ziel ausschließlich über das aktuell im Chat gewählte Agent-Profil (kein Agent-Id-Parameter im Funktionsaufruf), Änderungsversuche ohne gewählten Agenten werden mit lokalisierter Fehlermeldung abgewiesen · Wertgrenzen werden geprüft (Temperatur 0–2, MaxTokens > 0, Modellname nicht leer, unbekannte Plugin-Namen werden gemeldet statt still übernommen) · die Änderung ist sofort wirksam (Ablauf über `IAgentConfigStore.Save` + `AgentsChanged`) und der Chat nutzt beim nächsten Request das aktualisierte Profil · Änderungen werden pro Sitzung protokolliert (Werkzeugname, Feld, alt → neu, Entscheidung) als Datenquelle für 5.4 · `Core` bleibt UI-frei: das Plugin hängt an einer Core-Schnittstelle, die `ContentDialog`-Implementierung liegt in `src/App` und wird per DI aufgelöst; ein Host ohne Dialog bekommt eine `Null`-Umsetzung, die jede Änderung ablehnt · alle Texte lokalisiert (neue `AgentConfig.*`/`AgentSelfEdit.*`-Keys) · Tests für Vorschlagserstellung, Grenzwertprüfung, Ablehnung/Akzeptanz und Persistenz grün |

---

## 🆕 Phase PK: Eigene Plugin-Berechtigungen

> **Ausgangslage 3.9 (erledigt):** `PluginPermission` ist ein festes `[Flags]`-Enum (`None`/`FileSystem`/`Network`/`System`), `IPluginPermissions.Permissions` deklariert es, `AppSettings.PluginPermissions` speichert je Paket-ID den Text `"FileSystem, Network"`, der `DynamicPluginLoader` verweigert die Aktivierung ohne Freigabe (`PluginPermissionDeniedException`) und `InstalledPluginItemViewModel` zeigt dafür genau drei fest verdrahtete Checkboxen. Plugins können heute **keine eigenen** Fähigkeiten anmelden.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 3.10 | Eigene Plugin-Berechtigungen: Pakete deklarieren eigene Fähigkeiten, Freigabe bei Installation und Verwaltung per ContentDialog | ☐ | P1 | 3.9, 6.5 | Neuer MEF-Vertrag `IPluginCustomPermissions` in `src/Core/Plugins/Contracts` liefert `IReadOnlyList<PluginCustomPermission>` (Wertetyp mit `Id`, `DisplayName`, `Description`, `IsDestructive`); die `Id` muss mit der Plugin-`Id` beginnen (Format `{pluginId}/{name}`), sonst wird die Deklaration ignoriert und als ungültig gemeldet – so kann kein Paket die Fähigkeit eines anderen überschreiben · Fähigkeiten eines Pakets = Vereinigung der Enum-Flags **und** aller Custom-IDs seiner Beitragenden · Persistenz in `AppSettings.PluginCustomPermissions` (`Dictionary<string, List<string>>`); beim Laden unbekannte bzw. nicht mehr deklarierte IDs still verwerfen, damit eine handbearbeitete Datei nie ein Recht vergibt · `IPluginPermissionService` erweitert um `GetGrantedCustom`/`IsCustomGranted`/`SetGrantedCustom`; `Revoke` entfernt Enum- **und** Custom-Freigaben; `PermissionsChanged` feuert in allen Fällen · `DynamicPluginLoader` prüft nach der Komposition beide Mengen und verweigert die Aktivierung bei fehlender Freigabe; `PluginPermissionDeniedException` trägt zusätzlich die fehlenden IDs und `MarketplacePackageItemViewModel` nennt sie im Consent-Panel mit Anzeigename · im Plugin-Manager öffnet ein Klick auf einen Eintrag einen `ContentDialog` (PleasantUI, `Content` + `BottomPanelContent`, kein `Title`) mit Name/Autor/Version/Beschreibung und einer Zeile pro Recht: eingebaute Flags lokalisiert, Custom-Rechte mit dem vom Paket gelieferten Text und ausdrücklichem Hinweis, dass dieser Text nicht übersetzt wird, destruktive Rechte hervorgehoben · Aktionen *Übernehmen*, *Abbrechen* (stellt den vorherigen Stand wieder her) und *Alle entziehen*; Änderungen werden erst bei *Übernehmen* persistiert, nicht pro Klick · die Liste der Schalter wird vollständig aus der Deklaration erzeugt (keine fest verdrahteten drei Checkboxen mehr), das Inline-Panel bleibt als Schnellzugriff bestehen · `Core` bleibt UI-frei, Dialog-ViewModel liegt in `src/App` · Host-Texte lokalisiert (`Plugin.Permission.Dialog.*` in `de.json`/`en.json`) · Tests für Deklarationslesen (gültig/fremd/doppelt), Persistenz-Roundtrip, Grant/Revoke/`SetGrantedCustom`, Loader-Verweigerung bei fehlendem Custom-Recht und die Dialog-Zustände (offene Änderungen, Abbrechen, Übernehmen) grün |

---

## ✅ Phase 5: Chat UI & Tool Execution

> **Ausgangslage 5.10 (belegt an einer gespeicherten Antwort in `%APPDATA%\AvaloniaAgentWorkspace\chat-sessions.json`):** Das Modell liefert die Karte als ```` ```json ````-Block mit `"$schema": "https://adaptivecards.net/v1.5/schema/card.json"`, `"type": "card"` und einem zusätzlichen `"title"`. `AdaptiveCardParser.LooksLikeCard` verlangt aber exakt `"type": "AdaptiveCard"` → Karte wird verworfen, der Block bleibt im Markdown und erscheint als JSON-Codeblock.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 5.4 | Tool Execution Logs (expandable accordions per call) | ☐ | P0 | - | Shows function, params, result |
| 5.6 | Tool Execution Inspector (DevTools panel) | ☐ | P1 | 5.4 | Shows raw JSON payloads |
| 5.10 | Adaptive Cards: tolerante Erkennung statt JSON-Codeblock | ☐ | P0 | 5.8 | Karte mit `"type": "card"`/`"type": "adaptivecard"` (case-insensitive), falschem oder fehlendem `$schema` und/oder fehlender `version` wird gerendert und der Block aus dem Markdown entfernt · `type` wird vor dem Deserialisieren auf `AdaptiveCard` normalisiert, unbekannte Top-Level-Felder (z. B. `title`) werden ignoriert, fehlende `version` erhält einen Default · Karte wird auch ohne Fence im Fließtext erkannt · mehrere Karten plus Text bleiben in Dokumentreihenfolge · ungültiges JSON bleibt als Codeblock sichtbar (kein stiller Verlust) · der echte Modellfall ist als Regressionstest in `AdaptiveCardParserTests` verankert |
| 5.12 | Berechtigungsstufe für Tool-Aufrufe (Auswahl unter dem Chatfenster, Vorbild GitHub Copilot) | ☐ | P0 | 5.4 | Unter dem Eingabefeld lässt sich eine von drei Stufen wählen: **Autopilot** (Tool-Aufrufe laufen automatisch), **Manuell** (jeder Aufruf wird zur Freigabe angehalten) und **In dieser Sitzung erlauben** (einmal erlaubt, danach ohne Rückfrage) · die Stufe gehört zur Chat-Sitzung, wird mit ihr gespeichert und beim Wiederöffnen wiederhergestellt · im Modus **Manuell** zeigt ein Dialog Funktionsname und Parameter mit den Aktionen *Erlauben*, *Ablehnen* und *Für diese Sitzung erlauben* · Ablehnen führt dem Modell ein Fehlerergebnis zu, statt die Antwort abzubrechen · **Autopilot** und **In dieser Sitzung erlauben** rufen ohne Dialog auf · jede Entscheidung wird pro Sitzung protokolliert und ist die Datenquelle für 5.4 · Stufenbezeichnungen und Dialogtexte sind lokalisiert · Tests grün |
| 5.13 | Anhänge im Chat (Button, horizontale Liste, Drag & Drop) | ☐ | P0 | 5.11 | Anhang-Funktion wird **nur angeboten, wenn das aktuell gewählte Modell Anhänge unterstützt** (`SupportsVision` aus den Modellfähigkeiten): Button, Drop-Ziel und Liste sind sonst ausgeblendet und ein Modellwechsel ohne Anhang-Unterstützung entfernt vorhandene Anhänge mit lokalisierter Meldung · ein Button unter dem Eingabefeld öffnet die Dateiauswahl (Mehrfachauswahl) · angehängte Dateien erscheinen **horizontal neben dem Button** als Chips mit Symbol, Dateiname und Entfernen-Aktion · Dateien lassen sich per **Drag & Drop** auf Eingabefeld bzw. Chatfläche ziehen und werden identisch angehängt · Bilder gehen als Bildinhalt, Textdateien als Textblock an das Modell · nicht unterstützte oder unlesbare Dateien werden mit lokalisierter Meldung abgelehnt statt still verworfen · nach dem Senden werden die Anhänge geleert und die Anzahl/Größe pro Nachricht ist begrenzt · alle Texte lokalisiert · Tests für Dateierkennung und -umwandlung grün |
| 5.14 | Bilder einfügen und in der Chat-Blase rendern | ☐ | P0 | 5.13 | Bilder lassen sich zusätzlich per **Clipboard-Paste** (Strg+V) und Dateiauswahl einfügen – nur wenn das Modell Bilder als Eingabe akzeptiert, sonst ausgeblendet mit lokalisierter Begründung · Bild-Anhänge erscheinen als Vorschau-Chip und können vor dem Senden entfernt werden · **gesendete Bilder werden in der eigenen Chat-Blase als Vorschaubild gerendert** (skaliert, Klick öffnet Großansicht), nicht nur als Dateiname · im Verlauf werden Bildinhalte aus der Sitzung dauerhaft nachgeladen, sodass sie nach einem Neustart weiterhin sichtbar sind · nicht unterstützte Formate/Größen werden mit lokalisierter Meldung abgelehnt · lokalisierte Fehlertexte · Tests für Format-Erkennung, Skalierung und Persistenz grün |
| 5.15 | Nachrichten-Warteschlange während laufender Antwort | ☐ | P0 | 5.11 | Während das Modell arbeitet, kann der Nutzer eine neue Nachricht eingeben und absenden · die Nachricht wird **nicht abgebrochen, sondern in eine sichtbare Warteschlange** unter dem Eingabefeld gelegt (Chips mit Reihenfolge und Entfernen-Aktion) · nach Abschluss der laufenden Antwort wird die nächste Nachricht automatisch gesendet, die restliche Warteschlange bleibt erhalten · mehrere Nachrichten sind nacheinander möglich · Warteschlangeneinträge lassen sich vor dem Senden entfernen bzw. umsortieren · eine Warteschlange überlebt einen Sitzungswechsel (gespeichert mit der Chat-Sitzung) · Abbrechen (Stop) leert die Warteschlange **nicht** · alle Texte lokalisiert · Tests für Einreihen/Abarbeiten/Entfernen grün |
| 5.16 | Slash-Commands im Chat (`/compact`, `/new`, `/model`, `/agent`, `/help`) mit Vorschlagsliste | ☐ | P1 | 5.11, MP.3 | Tippt der Nutzer am Zeilenanfang `/`, öffnet sich eine **Vorschlagsliste** (Name, Kurzbeschreibung, Tastenkürzel) und lässt sich per Pfeiltasten/Tab/Enter auswählen; Filterung nach Eingabe · `/compact` fasst den bisherigen Verlauf per LLM zusammen und ersetzt ihn durch eine kompakte Zusammenfassung (Kontextfenster verkleinern), mit Rückmeldung wie viele Nachrichten ersetzt wurden · `/new` startet eine leere Sitzung, `/clear` leert die aktuelle Sitzung, `/model` und `/agent` wechseln Modell bzw. Agenten (Auswahl-Dialog), `/help` zeigt alle Commands · unbekannte Commands zeigen eine lokalisierte Fehlermeldung und werden nicht gesendet · Command-Namen, Beschreibungen und Dialoge sind lokalisiert · die Command-Registry ist erweiterbar (neue Commands ohne UI-Änderung) · Tests für Parsing, Filterung und `/compact`-Zusammenfassung grün |

---

## ✅ Phase 7: CI/CD, Versionierung & Distribution

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 7.6 | Code-Signing vorbereiten (Secrets, optional aktivierbar) | ☐ | P2 | 7.4 | Signierte Binaries ohne Workflow-Änderung |

---

## ✅ Phase 8: Advanced Features (Post-MVP)

| # | Feature | Priority | Notes |
|---|---------|----------|-------|
| 8.1 | Multi-Agent Workflows / Agent Swarm | P1 | Pipeline: Agent A → B → C |
| 8.2 | Visual Graph Editor (NodeNetwork/PanAndZoom) | P2 | Drag-drop agent pipelines |
| 8.3 | Trigger System: Cron, File Watcher, Webhooks | P2 | Background task execution |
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
6. **UI-Bausteine kommen aus PleasantUI** (Theme, `NavigationView`, `ContentDialog`, `PleasantSnackbar`, `ProgressRing`, …). Keine eigenen Farb-, Radius- oder Schatten-Literale; Abweichungen nur mit Begründung im `implemented.md`-Eintrag.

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