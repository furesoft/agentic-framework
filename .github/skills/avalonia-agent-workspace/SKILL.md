---
name: avalonia-agent-workspace
description: 'Architektur-, Build- und Gotcha-Wissen für das Avalonia AI-Agent Workspace Projekt (Semantic Kernel, DynamicPluginLoader, MCP, Localization, Velopack). Verwende dieses Skill bevor du Code durchsuchst oder neue Services/Views implementierst, um Tokens zu sparen.'
---

# Avalonia Agent Workspace – Wissensbasis

> **Wächst mit dem Projekt.** Nach jedem abgeschlossenen Task hier die nicht-offensichtlichen Fakten ergänzen (max. 1–2 Zeilen pro Erkenntnis). Keine Code-Dumps.

## Basis-Fakten

| Thema | Fakt |
|-------|------|
| Solution | `AvaloniaAgentWorkspace.slnx` (neues XML-Format, SDK 10) – **nicht** `.sln` |
| Target | `net9.0`, SDK 10.0.4xx installiert |
| Avalonia | 12.1.5 (Templates: `dotnet new install Avalonia.Templates`) |
| LLM-Endpoint | LM Studio, OpenAI-kompatibel: `http://localhost:1234/v1` |
| DI | `AddCoreServices()` in `Core/DependencyInjection`, Verbrauch in `App.axaml.cs` |
| i18n | JSON-Resources `Core/Localization/Lang/{de,en}.json` (EmbeddedResource), `{loc:Localize Key}` |
| Einstellungen | `%APPDATA%\AvaloniaAgentWorkspace\appsettings.user.json` via `IAppSettingsService` |
| Versionierung | GitVersion (`GitVersion.yml`), ContinuousDeployment |
| Packaging | Velopack (`vpk pack`), Update-Feed über GitHub Releases |
| Tests | `tests/AvaloniaAgentWorkspace.Tests` inkl. `LocalizationCompletenessTests` |

## Build & Verifikation

```bash
dotnet build AvaloniaAgentWorkspace.slnx
dotnet test  AvaloniaAgentWorkspace.slnx
dotnet run   --project src/App/AvaloniaAgentWorkspace.App.csproj
```

**Commit-Regel:** pro Feature ein Conventional Commit (`feat(core): …`) – Details in `.github/copilot-instructions.md`.

## Architektur-Kurzüberblick

```text
src/Core   -> UI-frei: Models, Interfaces, Services, Localization, Plugins
src/App    -> Avalonia: Views, ViewModels, DI-Setup
```

- `ISemanticKernelService` kapselt Kernel + Chat-History + Streaming
- `INuGetPluginLoader`/`DynamicPluginLoader` laden Plugins in collectible `AssemblyLoadContext`
- `IMCPServerAdapter`/`LocalMcpAdapter` übersetzen MCP-Tools in SK-Funktionen

## Gotchas (gesammelt)

<!-- Format: - **[Bereich]** Problem -> Lösung -->

- **[Localization]** Beim Sprachwechsel muss das UI neu binden; `LocalizeExtension` allein aktualisiert statische Texte nicht → Bindung an Culture-Property nötig.
- **[Localization]** `SetCulture` feuert `PropertyChanged("Item[]")` – nur dann werten Avalonia-Indexer-Bindings (`{loc:Localize …}`) neu aus.
- **[Localization]** Sprachdateien sind `EmbeddedResource`; Prefix `AvaloniaAgentWorkspace.Core.Localization.Lang.` – neue Sprache = neue JSON-Datei, kein Code-Change.
- **[SemanticKernel]** `Kernel` ist teuer → lazy bauen und bei Settings-Änderung `ResetKernel()`.
- **[C#]** `static`-Lambda darf keine lokalen Variablen capturen (CS8820) – bei `FirstOrDefault(static …)` aufpassen.
- **[PluginLoader]** Collectible `AssemblyLoadContext` entlädt nur, wenn keine Referenzen mehr existieren → `WeakReference`-Test für Unload.
- **[AXAML]** Views ohne `x:DataType` erzeugen Laufzeit-Bindungsfehler → kompilierte Bindings erzwingen.

## Offene Fragen / zu verifizieren

- Velopack-Support für Linux/macOS im Ziel-Setup
- Ob MCP-SSE-Transport zusätzliche NuGet-Pakete erfordert
