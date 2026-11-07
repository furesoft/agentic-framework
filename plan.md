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
│   │       └── Shared/
│   └── App/                      # Avalonia UI-Host
│       ├── App.axaml(.cs)
│       ├── Program.cs
│       ├── Localization/         # LocalizeExtension ({loc:Localize …})
│       ├── ViewModels/
│       └── Views/
├── tests/
│   └── AvaloniaAgentWorkspace.Tests/   # inkl. LocalizationCompletenessTests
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

> **Ausgangslage:** `AppSettings` kennt nur ein flaches Tripel (`LlmEndpoint`/`LlmModel`/`LlmApiKey`) mit LM-Studio-Defaults; `SemanticKernelService` baut den Kernel fest über den OpenAI-kompatiblen Connector und setzt den Platzhalter-Key `lm-studio`.
> **Entscheidung:** Provider werden als **Profile** modelliert (Anzeigename, Kind, Endpoint, Modell, Key-Referenz, optionale HTTP-Header). Da LM Studio, Ollama und OpenRouter OpenAI-kompatibel sind, bleibt **ein** Connector ausreichend – kein zusätzliches Paket. **Azure OpenAI ist bewusst nicht Teil dieser Phase** (eigener Connector + Deployment-/`ApiVersion`-Semantik → separater Task bei Bedarf).
> **OpenRouter-Besonderheit:** benötigt echten API-Key; `HTTP-Referer`/`X-Title`-Header sind für die Attribution empfohlen.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| MP.1 | Provider-Abstraktion in Core (`ModelProviderKind`, `ModelProviderProfile`, `IModelProviderCatalog`) | ☐ | P0 | - | Provider wird ausschließlich aus Profil-Daten abgeleitet · keine hartcodierten LM-Studio-Werte mehr im Service · Unit-Tests grün |
| MP.2 | Settings auf Provider-Profile umstellen + Migration alter `appsettings.user.json` | ☐ | P0 | MP.1 | Bestehende Datei lädt verlustfrei als LM-Studio-Profil · Roundtrip-Test grün · unbekanntes/fehlendes Kind fällt auf LM Studio zurück |
| MP.3 | `SemanticKernelService` provider-agnostisch aufbauen (Endpoint, Key, Modell, Provider-Header) | ☐ | P0 | MP.1, MP.2 | Kernel entsteht aus dem aktiven Profil · OpenRouter-Header nachweislich gesetzt · Profilwechsel wirkt ohne App-Neustart |
| MP.4 | API-Keys verschlüsselt ablegen (DPAPI/`ProtectedData`) statt im Klartext | ☐ | P0 | MP.2 | Kein Klartext-Key in `appsettings.user.json` · Roundtrip-/Fallback-Test grün · Nicht-Windows-Verhalten dokumentiert |
| MP.5 | Modell-Katalog: verfügbare Modelle des aktiven Providers abrufen | ☐ | P1 | MP.3 | `GET {endpoint}/models` liefert Liste für LM Studio, Ollama und OpenRouter · leere Antwort/Fehler blockiert die App nicht |
| MP.6 | Settings-UI für Provider (Auswahl, Endpoint, Modell, API-Key, Verbindungstest) | ☐ | P0 | MP.3, MP.4, UI.2 | Alle Labels/Meldungen als Keys in `de.json` **und** `en.json` · kein Literal in `.axaml` · Auswahl und Key persistiert · Verbindungstest zeigt Ergebnis inline |
| MP.7 | Differenzierte Verbindungsdiagnose (`ConnectionTestResult` + lokalisierte Fehlermeldungen) | ☐ | P1 | MP.3, MP.6 | 401/403/404/Timeout/Nicht-erreichbar unterscheidbar · Meldungen lokalisiert · Tests grün |
| MP.8 | Provider pro Agent (Agent-Config referenziert Profil, optionaler Fallback) | ☐ | P2 | MP.3, 4.2 | Agent nutzt sein Profil statt des globalen · Fallback greift bei Provider-Fehler · Tests grün |
| MP.9 | Lokale Provider automatisch erkennen (LM Studio `:1234`, Ollama `:11434`) | ☐ | P2 | MP.5 | Erreichbare lokale Endpunkte werden im UI vorgeschlagen · App blockiert nicht, wenn keiner läuft |

---

## ✅ Phase UI: PleasantUI-Theme & Design-Grundlagen

> **Entscheidung:** Das UI wird auf **PleasantUI** aufgebaut (Theme + eigene Controls: `NavigationView`, `PleasantTabView`, `ProgressRing`, `PleasantSnackbar`, `ContentDialog`, `InformationBlock`, Theme-Editor).
> **Version:** **5.2.2** – letzte Version mit `net9.0`-Target und `Avalonia 12.0.0`-Abhängigkeit (kompatibel mit Avalonia 12.1.5). **5.3.1** zielt auf `net10.0`/Avalonia 12.1.1 → erst nach Phase 9 heben.
> **Voraussetzung:** Alle UI-Tasks (Phase 4–8) bauen auf dieser Phase auf und dürfen **keine** eigenen Farb-/Style-Literale einführen.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| UI.5 | Neue UI-Strings vollständig lokalisieren | ☐ | P0 | UI.2 | Alle Keys in `de.json` **und** `en.json` · `LocalizationTests` grün |

---

## ✅ Phase 3: Dynamic NuGet Plugin Loader

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 3.1 | Create `INuGetPluginLoader` interface | ☐ | P0 | - | Defines search/load/unload contract |
| 3.2 | Implement `DynamicPluginLoader` with `NuGet.Protocol` | ☐ | P0 | 3.1 | Searches NuGet v3 API |
| 3.3 | Download & extract packages to `/plugins/{id}/{version}` | ☐ | P0 | 3.2 | Files on disk, versioned |
| 3.4 | Load DLLs into isolated `AssemblyLoadContext` (collectible) | ☐ | P0 | 3.3 | Plugins load without polluting main context |
| 3.5 | Scan for `[KernelFunction]` attributes & register with SK Kernel | ☐ | P0 | 3.4 | Functions invokable via SK |
| 3.6 | Implement `Unload()` for clean plugin removal | ☐ | P0 | 3.4 | Memory released, no restart needed |
| 3.7 | Plugin Sandbox: Permission system (FS, Network, System) | ☐ | P1 | 3.5 | User sees permissions before enabling |
| 3.8 | Secure API Key storage per plugin (DPAPI/ProtectedData) | ☐ | P1 | 3.7 | Keys encrypted at rest |

---

## ✅ Phase 4: Agent Builder & Prompt Builder

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 4.1 | Create `AgentEditorView` + `AgentEditorViewModel` | ☐ | P0 | - | CRUD for agent configs |
| 4.2 | Implement Agent Config JSON serialization (prompt, temp, plugins) | ☐ | P0 | 4.1 | Save/load works |
| 4.3 | Create `PromptBuilderView` + `PromptBuilderViewModel` | ☐ | P0 | - | CO-STAR framework UI |
| 4.4 | Implement CO-STAR Prompt Generator (Context, Objective, Style, Tone, Audience, Response) | ☐ | P0 | 4.3 | Generates structured prompts |
| 4.5 | Variable Injection: `{{current_date}}`, `{{user_name}}`, `{{clipboard}}`, `{{installed_plugins}}` | ☐ | P1 | 4.4 | Placeholders resolve at runtime |
| 4.6 | Prompt Optimizer Agent (meta-agent for best practices) | ☐ | P2 | 4.4 | Improves prompts with guardrails, examples |
| 4.7 | Prompt A/B Testing Workbench | ☐ | P2 | 4.2 | Compare 2 agents side-by-side |
| 4.8 | Export/Import Agent Cards (.json/.zip with plugins) | ☐ | P1 | 4.2 | Shareable agent packages |

---

## ✅ Phase 5: Chat UI & Tool Execution

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 5.1 | Create `ChatView` + `ChatViewModel` | ☐ | P0 | - | Basic chat UI renders |
| 5.2 | Real-time streaming from LM Studio | ☐ | P0 | 5.1 | Tokens appear as generated |
| 5.3 | Markdown rendering with syntax highlighting | ☐ | P0 | 5.1 | Code blocks, tables render |
| 5.4 | Tool Execution Logs (expandable accordions per call) | ☐ | P0 | 5.1 | Shows function, params, result |
| 5.5 | Agent Switcher in Chat (dropdown to change active agent) | ☐ | P0 | 4.2, 5.1 | Switches config mid-session |
| 5.6 | Tool Execution Inspector (DevTools panel) | ☐ | P1 | 5.4 | Shows raw JSON payloads |
| 5.7 | System Tray + Global Hotkey (Alt+Space overlay) | ☐ | P2 | 5.1 | App hides to tray, opens overlay |

---

## ✅ Phase 6: Plugin Marketplace & Management

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 6.1 | Create `PluginMarketplaceView` + ViewModel | ☐ | P0 | 3.1 | Search NuGet packages |
| 6.2 | Install button → triggers DynamicPluginLoader | ☐ | P0 | 3.2, 6.1 | One-click install |
| 6.3 | Create `PluginManagerView` + ViewModel | ☐ | P0 | 3.5 | List loaded plugins |
| 6.4 | Enable/Disable/Uninstall plugins | ☐ | P0 | 3.6, 6.3 | Runtime toggle |
| 6.5 | Plugin Settings UI (API keys, permissions) | ☐ | P1 | 3.7, 3.8 | Per-plugin config |
| 6.6 | `SettingsView` + ViewModel: Sprache, Theme, LM-Studio-Endpoint, Datenverzeichnis | ☐ | P0 | - | Einstellungen werden persistiert & sofort angewendet |

---

## ✅ Phase 7: CI/CD, Versionierung & Distribution

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 7.1 | `GitVersion.yml` + `GitVersion.MsBuild` (ContinuousDeployment, Branch-Config) | ☐ | P0 | - | SemVer in AssemblyInfo & Build-Artefakten |
| 7.2 | `.github/workflows/ci.yml`: restore → build → test → Localization-Check → Artefakte | ☐ | P0 | 7.1 | Workflow grün auf PR & main |
| 7.3 | Velopack-Setup: `vpk`-Tool, `vpk pack`, Update-Feed-Konfiguration | ☐ | P0 | 7.2 | Setup-Installer + Update-Pakete erzeugt |
| 7.4 | `.github/workflows/release.yml`: Tag → Velopack-Paket → GitHub Release + Feed | ☐ | P0 | 7.3 | Neues Release installierbar, Update erkannt |
| 7.5 | Auto-Update-Check in App (`UpdateManager`) + lokalisierter UI-Hinweis | ☐ | P1 | 7.3, 6.6 | Update-Dialog erscheint, Strings lokalisiert |
| 7.6 | Code-Signing vorbereiten (Secrets, optional aktivierbar) | ☐ | P2 | 7.4 | Signierte Binaries ohne Workflow-Änderung |

---

## ✅ Phase 8: Advanced Features (Post-MVP)

| # | Feature | Priority | Notes |
|---|---------|----------|-------|
| 8.1 | Multi-Agent Workflows / Agent Swarm | P1 | Pipeline: Agent A → B → C |
| 8.2 | Visual Graph Editor (NodeNetwork/PanAndZoom) | P2 | Drag-drop agent pipelines |
| 8.3 | Trigger System: Cron, File Watcher, Webhooks | P2 | Background task execution |
| 8.4 | Vector DB / RAG (Qdrant, Chroma, In-Memory) | P1 | Document memory for agents |
| 8.5 | Adaptive Cards / Dynamic UI from Agent | P2 | Structured UI responses |
| 8.6 | Token & Cost Dashboard | P2 | Usage analytics |
| 8.7 | Lokalisierung der eingebauten Default-Prompts (CO-STAR-Vorlagen, Optimizer-Meta-Prompt) | P1 | Resource-Keys `Prompts.*` |
| 8.8 | Übersetzungs-Workflow: Export/Import von Keys (CSV) für externe Übersetzer | P2 | Skript in `tools/` |

---

## ⏸️ Zurückgestellt: .NET 10 Migration (Phase 9)

> **Status:** geplant für später – noch nicht begonnen.
> **Ausgangslage (Stand 2026-11-07):** 3 Projekte (`src/Core`, `src/App`, `tests/…Tests`) auf `net9.0` · SDK 10.0.403 installiert · Avalonia 12.1.5 / Semantic Kernel 1.82.0 / CommunityToolkit.Mvvm 8.4.2 sind `net10.0`-kompatibel · 1 veraltetes Paket (`xunit` 2.9.2, nur Tests) · 0 Vulnerabilities · 3 verhaltensrelevante API-Hinweise (`Api.0003`, advisory) in `src/Core`.
> **Blocker:** Der Plan-Parser der VS-Code-Upgrade-Extension (Upgrade-MCP) konnte `.github/upgrades/scenarios/dotnet-version-upgrade/plan.md` nicht in Tasks zerlegen – `start_task` schlug reproduzierbar fehl, weil der interne LLM-Client der Extension nicht verfügbar ist. Das Szenario bleibt unter `.github/upgrades/scenarios/dotnet-version-upgrade/` (Assessment + Plan) erhalten; die Tasks unten werden **manuell** umgesetzt, sobald der Blocker behoben ist oder bewusst ohne das Szenario-Tooling gearbeitet wird.

| # | Task | Status | Priority | Dependencies | Acceptance Criteria |
|---|------|--------|----------|--------------|---------------------|
| 9.1 | .NET-10-Toolchain prüfen und `net9.0`-Baseline erfassen | ☐ | P1 | - | `dotnet --list-sdks` zeigt ein 10.0-SDK · `global.json`-Entscheidung dokumentiert · Baseline-Build + -Test grün mit festgehaltener Testanzahl |
| 9.2 | Alle drei Projekte auf `net10.0` umstellen und veraltete Pakete heben | ☐ | P1 | 9.1 | Alle drei `.csproj` deklarieren **`net10.0`** ohne Plattform-Suffix und ohne `UseWindowsForms`/`UseWPF`/`SupportedOSPlatformVersion` · `xunit` auf aktuelle Version · Build 0 Fehler **0 Warnungen** · Testsuite grün · Commit `build(repo)!` |
| 9.3 | Doku und Skills auf .NET 10 nachziehen | ☐ | P2 | 9.2 | Kein veraltetes `net9.0` mehr in Doku, Skills und CI · `implemented.md`-Eintrag inkl. Entscheidung gegen `net10.0-windows` · Central-Package-Management-Empfehlung dokumentiert |
| 9.4 | PleasantUI auf 5.3.1 heben | ☐ | P2 | 9.2 | `PleasantUI` 5.3.1 (net10.0, Avalonia 12.1.1) gebunden · Build 0 Warnungen · UI unverändert funktionsfähig |

> **Festgelegte Entscheidungen:** Ziel ist **`net10.0` (LTS)** für alle Projekte · **kein** `net10.0-windows` und **kein** Multi-Targeting (die App ist Avalonia, nicht WPF/WinForms – die Assessment-Empfehlung dazu ist ein False Positive) · `.slnx` bleibt · Avalonia/SemanticKernel/Mvvm dürfen **nicht** zurückgestuft werden · Central Package Management wird bewusst **nach** der Migration erwogen (dann ohne `VersionOverride`-Friktion).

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