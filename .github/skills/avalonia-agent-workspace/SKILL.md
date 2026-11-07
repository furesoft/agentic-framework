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
| App-Icon | `src/App/Assets/app.ico`, **generiert** via `tools/New-AppIcon.ps1` – nicht von Hand editieren |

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
- `Plugins/BuiltIn/BuiltInPlugins` liefert die Standard-Plugins `Time`, `FileIO`, `Http`, `SystemInfo` (Registrierung im DI-Factory-Lambda von `AddCoreServices`)
- `INuGetPluginLoader`/`DynamicPluginLoader` laden Plugins in collectible `AssemblyLoadContext`
- `IMCPServerAdapter`/`LocalMcpAdapter` übersetzen MCP-Tools in SK-Funktionen (`CreateKernelPlugin`); Transport/Protokoll kommt aus dem `ModelContextProtocol`-SDK 2.4.0
- `Models/McpServerConfiguration` beschreibt Stdio- (Command/Arguments) und SSE-Server (Url/Headers) in einem JSON-serialisierbaren Objekt

## Gotchas (gesammelt)

<!-- Format: - **[Bereich]** Problem -> Lösung -->

- **[Localization]** Beim Sprachwechsel muss das UI neu binden; `LocalizeExtension` liefert eine `Binding` auf ein `LocalizedText`-Objekt (INPC), das auf `CultureChanged` hört.
- **[Localization]** `SetCulture` feuert zusätzlich `PropertyChanged("Item[]")` + `PropertyChanged(nameof(CurrentCulture))` – nötig für Indexer-/`CurrentCulture`-Bindings.
- **[Localization]** Sprachdateien sind `EmbeddedResource`; Prefix `AvaloniaAgentWorkspace.Core.Localization.Lang.` – neue Sprache = neue JSON-Datei, kein Code-Change.
- **[Localization]** `CultureChanged` ist ein **schwaches Event** (`WeakReference`-Liste) – sonst halten View-Instanzen am Singleton-Dienst fest (Leak). Beim Testen beachten: Handler ohne starke Referenz können wegfallen.
- **[Localization]** `LocalizationService.GetCatalog(culture)` liefert die Rohdaten einer Sprache (Tests, CSV-Export) – im Interface absichtlich nicht enthalten.
- **[Avalonia 12]** `IBinding`, `InstancedBinding`, `IAvaloniaObject` und `[MarkupExtensionReturnType]` existieren **nicht mehr** → MarkupExtension gibt `Avalonia.Data.Binding` (mit `Source`/`Mode`) zurück, kein eigenes `IBinding`.
- **[AXAML]** MarkupExtensions können keinen DI-Container auflösen → `LocalizationLocator.Current` (static, beim App-Start gesetzt, `null` im Designer ⇒ Key wird als Text angezeigt).
- **[AXAML]** `Design.DataContext` nur bei parameterlosen VM-Konstruktoren; DI-VMs (z. B. `MainViewModel`) dürfen dort nicht stehen.
- **[AXAML]** Symbol-Glyphen (Segoe Fluent Icons) brauchen `FontFamily="{StaticResource SymbolThemeFontFamily}"`.
- **[MVVM]** Seiten-Views werden vom `ViewLocator` per Namenskonvention erzeugt (`XxxViewModel` → `Views.XxxView`) → Views brauchen parameterlose Konstruktoren.
- **[DI]** `ServiceProvider` beim Beenden disposen: `desktop.ShutdownRequested += (_, _) => _services?.Dispose();`
- **[SemanticKernel]** `Kernel` ist teuer → lazy bauen und bei Settings-Änderung `ResetKernel()`.
- **[Plugins]** Kein `Microsoft.SemanticKernel.Plugins.Core`-Paket verwenden (experimentell/archiviert; `FileIOPlugin` dort hat **keine** Sandbox) → eigene Plugins unter `src/Core/Plugins/BuiltIn/` mit `[KernelFunction]`.
- **[Plugins]** `FileIOPlugin` ist auf `{DataDirectory}/workspace` begrenzt. `Path.Combine(root, absolutePfad)` liefert **den absoluten Pfad** statt zu werfen → Sandbox-Prüfung auf `Path.GetFullPath`-Ergebnis, `OrdinalIgnoreCase` auf Windows, `Ordinal` sonst.
- **[Plugins]** `TimeZoneInfo.FindSystemTimeZoneById` kennt Windows-IDs nur auf Windows und IANA-IDs nur auf Unix → `TryFindSystemTimeZoneById` (.NET 8+) + `TryConvertIanaIdToWindowsId`/`TryConvertWindowsIdToIanaId`; unbekannte Zone/Kultur wirft `ArgumentException` (kein stiller Fallback).
- **[Plugins]** SK-Plugins lassen sich **ohne LLM** testen: `Kernel.CreateBuilder().Build()` + `Plugins.AddFromObject(plugin, name)` + `InvokeAsync(name, function)`; nur Chat-Aufrufe brauchen einen Endpunkt.
- **[Plugins]** `SystemInfoPlugin` nutzt nur BCL (`RuntimeInformation`, `Environment`, `GC`) – **kein** WMI/`System.Management`/`PerformanceCounter` (nicht plattformfähig, Zusatzpaket). Rückgaben sind `sealed record`s aus `Core.Models`.
- **[C#]** `static`-Lambda darf keine lokalen Variablen capturen (CS8820) – bei `FirstOrDefault(static …)` aufpassen.
- **[C#]** Primary-Constructor-Parameter, die auch als Property initialisiert werden, erzeugen CS9124 → expliziten Konstruktor verwenden.
- **[PluginLoader]** Collectible `AssemblyLoadContext` entlädt nur, wenn keine Referenzen mehr existieren → `WeakReference`-Test für Unload.
- **[AXAML]** Views ohne `x:DataType` erzeugen Laufzeit-Bindungsfehler → kompilierte Bindings erzwingen.
- **[Assets]** App-Icon braucht **zwei** Stellen: `Icon="/Assets/app.ico"` am `Window` (Titelleiste/Taskleiste) **und** `<ApplicationIcon>Assets\app.ico</ApplicationIcon>` in der `.csproj` (Icon der `.exe`) – das eine ersetzt das andere nicht.
- **[Assets]** ICO generieren statt malen: `powershell -File tools/New-AppIcon.ps1`; Einträge ≥ 256 px brauchen Dimensions-Byte `0`, PNG-Codierung ist ab Vista erlaubt (9 Auflösungen ≈ 18 KB).
- **[Assets]** `System.Drawing.Icon.ToBitmap()` wirft bei PNG-codierten 256-px-Einträgen `ArgumentOutOfRangeException` → zur Vorschau den ICO-Container manuell parsen und den PNG-Frame extrahieren.
- **[PowerShell 5.1]** `$PSScriptRoot` ist leer, solange `param()`-Defaults ausgewertet werden → Default-Pfade im Skriptrumpf auflösen.
- **[MCP]** Semantic Kernel spricht **kein** MCP: `Microsoft.SemanticKernel.*` enthält keinen MCP-Namespace/Transport. Protokoll = `ModelContextProtocol.Core` (`McpClient`, `StdioClientTransport`, `HttpClientTransport`), Serverseite = `AddMcpServer` im Paket `ModelContextProtocol`.
- **[MCP]** Brücke zu SK ist eingebaut: `McpClientTool : Microsoft.Extensions.AI.AIFunction` + `AIFunctionExtensions.AsKernelFunction()` → `KernelPluginFactory.CreateFromFunctions(name, description, functions)`. **Kein** eigenes JSON-Argument-Binding schreiben.
- **[MCP]** `KernelPluginFactory` liegt in `Microsoft.SemanticKernel.Core`, nicht in `.Abstractions`; `KernelPluginCollection.Add` nimmt nur `KernelPlugin` (kein `McpClientTool`).
- **[MCP]** SK-Pluginnamen erlauben nur Buchstaben/Ziffern/`_` → Servernamen normalisieren (Leerzeichen/Bindestriche), sonst wirft `KernelPluginFactory`.
- **[MCP]** `Microsoft.Extensions.AI.Abstractions` 10.x enthält `HostedMcpServerTool`/`McpServerToolCallContent` – das ist die **serverseitige** Hosted-Variante, kein lokaler MCP-Client; nicht verwechseln.
- **[PowerShell 5.1]** Reflection über net9-Assemblies scheitert (`System.Runtime, Version=9.0.0.0` nicht gefunden) → temporäres `dotnet`-Konsolenprojekt für API-Probes, danach löschen.
- **[PleasantUI]** Paket-TFM und Avalonia-Version müssen zum Projekt passen: **5.2.2** = `net9.0` + Avalonia 12.0.0 (passt zu net9.0/Avalonia 12.1.5), **5.3.1** = `net10.0` + Avalonia 12.1.1 → erst nach der .NET-10-Migration heben. Vor jedem Bump `pleasantui.nuspec` prüfen. `PleasantUI.MaterialIcons` hat **keine** 5.3.x – letzte Version ist 5.2.2.
- **[PleasantUI]** Theme-Aktivierung: `PleasantTheme(IServiceProvider serviceProvider = null)` → `<pui:PleasantTheme />` funktioniert direkt in `App.axaml`, `null` ist zulässig. `FluentTheme` **entfernen** (PleasantUI ist ein vollständiges Theme). `PleasantUIToolKit` (`ResourceDictionary`) als `MergedDictionaries`-Eintrag in `Application.Resources`.
- **[PleasantUI]** Icon-Typ heißt `PleasantUI.MaterialIcons` (Klasse `MaterialIcons` im Namespace `PleasantUI`) → Alias `using Icons = PleasantUI.MaterialIcons;`. `PleasantUI.MaterialIcons.MaterialIcons` gibt es nicht (`CS0426`). ~7450 statische `Geometry`-Felder, keine XAML-Ressourcen → nur `x:Static` oder C#.
- **[PleasantUI]** Icons in XAML immer als `PathIcon` (erbt `Foreground`, bekommt Theme-Hover/Selection) – **nie** Glyph-Strings mit `SymbolThemeFontFamily` und nie eigene `Fill`-Literale.
- **[PleasantUI]** Fenster-Root ist `PleasantUI.Controls.PleasantWindow` (`: PleasantWindowBase : Window`) – liefert Titelleiste, Caption-Buttons, `TitleContent`, `Subtitle`, `SplashScreen`, `SnackbarQueueManager`, `ModalWindows`. Ein `PleasantTitleBar`-Control existiert **nicht**; nicht selbst nachbauen.
- **[PleasantUI]** Navigation: `NavigationView` (`: TreeView`) + `NavigationViewItem` (`: TreeViewItem`) statt `SplitView` + `ListBox`.
  - `NavigationViewItem` hat **`Title`** (object), **nicht** `Header` – `Header` kommt von `TreeViewItem` und wird nicht gerendert. (master-Version hat `Header` → beim Bump prüfen.)
  - `NavigationViewItem` nutzt **`IsOpen`**, nicht `IsExpanded`.
  - `NavigationView` selektiert in `OnLoaded` automatisch das **erste** Item → Item-Reihenfolge bestimmt die Startseite, keine Vorauswahl im ViewModel nötig.
  - `SelectedContent` hat keinen öffentlichen Setter; das Control setzt es aus `item.Content`. Eigene `Content`-Bindings werden überschrieben → Seiten als Properties am ViewModel exponieren und an `NavigationViewItem.Content` binden.
  - `NavigationView` bringt **kein Padding** für den Content → Views brauchen eigenes `Margin`/`Padding`.
  - `BindWindowSettings="True"` koppelt Pane-Breite/-Zustand an die Fenstergröße; `AlwaysOpen`/`IsOpen` steuern die Pane direkt.
- **[PleasantUI]** Theming: `PleasantSettings.Theme` kennt nur `System`/`Custom`/`VGUI` → **explizite Hell/Dunkel-Wahl** über `Application.Current.RequestedThemeVariant` (Avalonia-Ebene), nicht über PleasantSettings.
- **[PleasantUI]** Akzentfarbe: `PleasantSettings.Current.NumericalAccentColor` (uint, **ARGB**) + `PreferUserAccentColor` (`false` = eigene Farbe, `true` = Plattformakzent). Setzen wirkt sofort auf die Ressourcen-Dictionaries; PleasantUI persistiert selbst. `NumericalAccentColor` nicht mit `Color.ToUInt32()` befüllen (liefert BGRA → Rot/Blau vertauscht) – eigene Pack-Hilfe nutzen.
- **[Avalonia]** Systemakzent: `Application.Current.PlatformSettings.GetColorValues().AccentColor1`; kann plattformabhängig fehlen (`A == 0`) → Fallback-Farbe nötig.
- **[AXAML]** `ComboBox.ItemTemplate` braucht `x:DataType` (kompilierte Bindings), sonst Compile-Fehler im Template.
- **[MVVM]** `ComboBox` setzt `SelectedItem` beim Leeren auf `null` → `partial void OnXxxChanged` muss `null` abfangen, bevor gespeichert wird.

## Offene Fragen / zu verifizieren

- Velopack-Support für Linux/macOS im Ziel-Setup
- Ob MCP-SSE-Transport zusätzliche NuGet-Pakete erfordert
