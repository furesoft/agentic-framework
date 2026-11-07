# Master-Implementierungsplan: Avalonia AI-Agent Workspace

**Target:** C# .NET 8/9, Avalonia UI, Semantic Kernel, mehrere Modell-Provider (LM Studio, OpenRouter, Ollama, OpenAI-kompatibel) → siehe *Phase MP*
**Geplantes Upgrade:** .NET 10 LTS → siehe *Zurückgestellt: .NET 10 Migration* (Phase 9)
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

## ✅ Phase 2: Native Plugins & MCP Adapter

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 2.7 | MCP Auto-Discovery UI (config path/URL input) | ☐ | P1 | 2.6 | User can add MCP servers, tools auto-discovered |

---

## ✅ Phase MP: Modell-Provider (LM Studio, OpenRouter, weitere)

> **Ausgangslage:** Provider sind als **Profile** modelliert (`ModelProviderKind`, `ModelProviderProfile`, `IModelProviderCatalog`, siehe MP.1–MP.3 in `implemented.md`); der Kernel wird aus dem aktiven Profil gebaut. Offen sind Diagnose, agent-spezifische Auswahl und die Kostenanzeige.
> **Zurückgestellt (bewusst übersprungen):** **MP.4** (API-Keys per DPAPI verschlüsselt ablegen) → Profil hat bereits `ApiKeyProtected`, `ApiKey` ist `[JsonIgnore]`; Keys werden heute **gar nicht persistiert** und müssen nach jedem Start neu eingegeben werden. Siehe `implemented.md`.
> **Entscheidung:** Da LM Studio, Ollama und OpenRouter OpenAI-kompatibel sind, bleibt **ein** Connector ausreichend – kein zusätzliches Paket. **Azure OpenAI ist bewusst nicht Teil dieser Phase** (eigener Connector + Deployment-/`ApiVersion`-Semantik → separater Task bei Bedarf).
> **OpenRouter-Besonderheit:** benötigt echten API-Key; `HTTP-Referer`/`X-Title`-Header sind für die Attribution empfohlen (seit MP.3 automatisch gesetzt).
> **Modell-Katalog (MP.5, erledigt):** `IModelCatalogService.GetModelsAsync` liefert Id/Caption/Owner; **Token-Preise** werden mitgelesen, aber nur OpenRouter publiziert sie (`pricing.prompt`/`completion`/`request` pro Token) – LM Studio und Ollama liefern **keine** Preise, dort bleibt `Pricing` `null` (= unbekannt, nicht 0).

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| MP.7 | Differenzierte Verbindungsdiagnose (`ConnectionTestResult` + lokalisierte Fehlermeldungen) | ☐ | P1 | MP.3, MP.6 | 401/403/404/Timeout/Nicht-erreichbar unterscheidbar · Meldungen lokalisiert · Tests grün |
| MP.8 | Provider pro Agent (Agent-Config referenziert Profil, optionaler Fallback) | ☐ | P2 | MP.3, 4.2 | Agent nutzt sein Profil statt des globalen · Fallback greift bei Provider-Fehler · Tests grün |
| MP.10 | Token-Kosten anzeigen und pro Antwort mitschreiben | ☐ | P2 | MP.5 | Modellliste zeigt Preis pro 1 Mio. Tokens, wenn der Provider Preise publiziert · lokale Modelle zeigen „lokal (keine Kostenangabe)“ statt eines Preises · Kosten einer Antwort = `ModelPricing.EstimateCost(prompt, completion)` aus den gemeldeten Token-Zahlen · Summe pro Session in der UI sichtbar · Preise/Schätzung als solche gekennzeichnet · Tests grün |

---

## ✅ Phase 4: Agent Builder & Prompt Builder

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 4.6 | Prompt Optimizer Agent (meta-agent for best practices) | ☐ | P2 | 4.4 | Improves prompts with guardrails, examples |
| 4.7 | Prompt A/B Testing Workbench | ☐ | P2 | 4.2 | Compare 2 agents side-by-side |

---

## ✅ Phase 5: Chat UI & Tool Execution

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 5.4 | Tool Execution Logs (expandable accordions per call) | ☐ | P0 | - | Shows function, params, result |
| 5.6 | Tool Execution Inspector (DevTools panel) | ☐ | P1 | 5.4 | Shows raw JSON payloads |
| 5.7 | Tray-Ausbau: Global Hotkey (Alt+Space) + Minimieren in den Tray | ☐ | P2 | - | Overlay per Hotkey erreichbar, Fenster-✕ legt die App in den Tray |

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

## 🆕 Phase PC: Chat-Bubbles, Chat-Sessions & Modellauswahl

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| PC.1 | Chat-Bubbles links/rechts (User rechts, Assistent links) inkl. eigener Bubbles-Styles | ☐ | P0 | - | Jede Nachricht erscheint in einer Blase; Benutzer-Blasen sind rechtsbündig, Assistenten-Blasen linksbündig · Blasen haben eine maximale Breite (ca. 75 %), damit lange Texte nicht über die ganze Seite laufen · Adaptive Cards, Markdown und Tool-Logs bleiben in der jeweiligen Blase funktionsfähig · Farben/Radius/Schatten ausschließlich aus PleasantUI-Theme-Ressourcen (keine Literale) |
| PC.2 | Zwei Kopier-Aktionen pro Blase bei Hover: Nachrichtentext und Markdown | ☐ | P1 | PC.1 | Beim Überfahren einer Blase erscheinen zwei Kopier-Buttons (MaterialIcons): „Text kopieren“ und „Markdown kopieren“ · Text-Aktion kopiert den sichtbaren Nachrichtentext ohne Markdown-Zeichen, ohne Adaptive-Card-JSON und ohne Tool-Logs · Markdown-Aktion kopiert den rohen Markdown-Quelltext inkl. Codeblöcken, aber ohne Adaptive-Card-JSON · Kopieren läuft über den bestehenden Clipboard-Service · Buttons verschwinden beim Verlassen der Blase · beide Tooltips und die Fehlermeldung lokalisiert |
| PC.3 | Chat-Session-Modell + Persistenz (`IChatSessionStore`, JSON im Datenverzeichnis) | ☐ | P0 | - | Sessions werden als JSON im Datenverzeichnis gespeichert (analog `agents.json`) · eine Session enthält Id, Titel, Agent-Id, optionalen Modell-Override, Zeitstempel und die Nachrichtenliste · Laden/Speichern ist fehlertolerant (defekte Datei ⇒ leere Liste, kein Crash) · `ChatMessageModel` bleibt als Nachrichten-Format wiederverwendet · Schreibt nur, wenn sich der Inhalt tatsächlich geändert hat |
| PC.4 | Session-Verwaltung im ViewModel (neu, umbenennen, löschen, wechseln) | ☐ | P0 | PC.3 | Beim Start wird die letzte aktive Session geladen, sonst eine leere angelegt · „Neue Session" erzeugt eine leere Session und aktiviert sie · Umbenennen und Löschen sind verfügbar (Löschen der letzten Session legt eine leere neue an) · Session-Titel wird automatisch aus der ersten Benutzernachricht abgeleitet, solange er nicht manuell gesetzt wurde · Wechseln einer Session lädt deren Nachrichten und bricht einen laufenden Stream ab |
| PC.5 | Session-Liste in der Chat-UI (Seitenleiste, sortiert nach letzter Aktivität) | ☐ | P1 | PC.4 | Die Chat-Seite zeigt eine links eingeblendete Session-Liste mit Titel und Zeitpunkt · aktive Session ist hervorgehoben · pro Eintrag sind Umbenennen und Löschen erreichbar · Liste ist ein-/ausblendbar und bleibt auf schmalen Fenstern bedienbar · alle Texte lokalisiert (DE/EN), Datums-/Zeitformat über die aktuelle Kultur |
| PC.6 | Modellauswahl-Combobox über der Eingabe | ☐ | P1 | PC.3 | Über dem Eingabefeld steht eine Combobox mit den Modellen aus `IModelCatalogService` (Caption = `DisplayName` bzw. `Id`) · Vorbelegung ist der Session-Override, sonst das Modell des gewählten Agents · die Auswahl gilt nur für die aktuelle Session und wird mit ihr gespeichert, `AgentConfig.Model` bleibt unverändert · ein nicht mehr verfügbares Modell bleibt als Eintrag sichtbar und wird als „nicht verfügbar" markiert statt still zu verschwinden · Combobox ist während eines laufenden Streams deaktiviert · Zurücksetzen auf das Agent-Modell ist möglich |
| PC.7 | Doku und manuelle Verifikation nachziehen | ☐ | P2 | PC.2, PC.5, PC.6 | `implemented.md`-Eintrag mit Datum, Dateien, Verifikation, Entscheidungen und Gotchas · `SKILL.md` um Session-/Bubble-Wissen ergänzt · manueller Prüfablauf dokumentiert und durchgeführt (Build, Tests, Sprache DE/EN, Session-Neustart-Persistenz, Kopieren, Modellwechsel) |

> **Festgelegte Entscheidungen:** Chat-Bubbles bleiben in `ChatView.axaml` (keine neue View) · pro Blase **zwei** Kopier-Aktionen (Nachrichtentext **und** Markdown), nur bei Hover sichtbar, über den vorhandenen Clipboard-Service · Sessions werden lokal unter `%APPDATA%\AvaloniaAgentWorkspace` als JSON persistiert (kein Server, keine DB) · Session-Liste als ein-/ausblendbare Sidebar in der Chat-Seite · die Modellauswahl ist ein **Session-Override** und verändert `AgentConfig.Model` nicht · `ChatMessageModel` wird als Nachrichten-Format wiederverwendet, damit der Kernel-Aufruf unverändert bleibt.
> **Offene Punkte (vor PC.1 zu klären):** Umgang mit Tool-/System-Nachrichten in der Bubble-Darstellung · maximale Anzahl persistierter Sessions bzw. Autotitel-Regel · Verhalten der Kopier-Aktionen bei noch laufendem Stream.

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
1. **Target Framework:** .NET 8 LTS or .NET 9 (current)? → **entschieden:** `net9.0` bleibt vorerst, Migration auf **.NET 10 LTS** ist als Phase 9 eingeplant.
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