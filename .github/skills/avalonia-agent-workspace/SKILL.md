---
name: avalonia-agent-workspace
description: 'Architektur-, Build- und Gotcha-Wissen für das Avalonia AI-Agent Workspace Projekt (Semantic Kernel, DynamicPluginLoader, MCP, Localization, Velopack). Verwende dieses Skill bevor du Code durchsuchst oder neue Services/Views implementierst, um Tokens zu sparen.'
---

# Avalonia Agent Workspace – Wissensbasis

> **Wächst mit dem Projekt.** Nach jedem abgeschlossenen Task hier die nicht-offensichtlichen Fakten ergänzen (max. 1–2 Zeilen pro Erkenntnis). Keine Code-Dumps.

## Basis-Fakten

| Thema | Fakt |
|-------|------|
| LLM-Endpoint | LM Studio, OpenAI-kompatibel: `http://localhost:1234/v1` |
| DI | `ServiceCollection` in `App.axaml.cs`, Konstruktor-Injection |
| i18n | JSON-Resources `Core/Localization/Lang/{de,en}.json`, `{loc:Localize Key}` |
| Versionierung | GitVersion (`GitVersion.yml`), ContinuousDeployment |
| Packaging | Velopack (`vpk pack`), Update-Feed über GitHub Releases |
| Tests | `tests/AvaloniaAgentWorkspace.Tests` inkl. `LocalizationCompletenessTests` |

## Build & Verifikation

```bash
dotnet build AvaloniaAgentWorkspace.sln
dotnet test  AvaloniaAgentWorkspace.sln
dotnet run   --project src/App
```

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
- **[PluginLoader]** Collectible `AssemblyLoadContext` entlädt nur, wenn keine Referenzen mehr existieren → `WeakReference`-Test für Unload.
- **[AXAML]** Views ohne `x:DataType` erzeugen Laufzeit-Bindungsfehler → kompilierte Bindings erzwingen.

## Offene Fragen / zu verifizieren

- Velopack-Support für Linux/macOS im Ziel-Setup
- Ob MCP-SSE-Transport zusätzliche NuGet-Pakete erfordert
