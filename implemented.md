# Implementierte Features

> Historie aller abgeschlossenen Tasks. Quelle der offenen Arbeit: [`plan.md`](./plan.md).
> **Regel W2:** Jeder Eintrag enthält Datum · Task-ID · Titel · geänderte Dateien · Verifikation · Entscheidungen & Gotchas.

**Legende:** ✅ verifiziert (Build + Test grün) · 🧪 nur manuell geprüft · ⚠️ mit offenen Nacharbeiten

---

## Übersicht

| Datum | ID | Titel | Status |
|-------|----|-------|--------|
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

### [2026-11-07] 1.3/1.6/1.7/1.9/1.10/1.11 – App-Shell, Navigation, i18n im UI
- **Status:** ✅
- **Dateien:**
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

### [2026-11-07] 1.5 – Core-Modelle
- **Status:** ✅
- **Dateien:** `src/Core/Models/AgentConfig.cs`, `PluginMetadata.cs`, `ChatMessageModel.cs`, `PromptTemplate.cs`
- **Verifikation:** `dotnet build` ✅
- **Entscheidungen:** Alle Modelle `sealed`, mutable Properties (JSON-Roundtrip, Bindings) · `ChatRole`/`PluginSource` als Enums statt Strings · `ToolCallRecord` als `record` (immutable Wertobjekt)

### [2026-11-07] 1.8 – Lokalisierungs-Grundgerüst
- **Status:** ✅
- **Dateien:** `src/Core/Interfaces/ILocalizationService.cs`, `src/Core/Localization/{LocalizationService,LocalizationOptions,LocalizationLocator}.cs`, `src/Core/Localization/Lang/{de,en}.json`, `src/Core/Settings/AppSettings.cs`, `src/Core/Services/AppSettingsService.cs`
- **Verifikation:** `dotnet build` ✅; Sprachtests folgen mit 1.11
- **Entscheidungen:** **JSON** statt `.resx` (diff-freundlich, kein Designer, Override-Verzeichnis für Nutzer-Übersetzungen) · Ressourcen als `EmbeddedResource` mit Prefix `AvaloniaAgentWorkspace.Core.Localization.Lang.` · Key-Schema `Area.SubArea.Key` · Fallback-Kette gespeicherte Sprache → System → `en` · `SetCulture` feuert `PropertyChanged("Item[]")`, damit Avalonia-Indexer-Bindings neu auswerten
- **Gotchas:** Statische Anonyme Funktionen dürfen keine lokalen Variablen capturen (CS8820) – bei `FirstOrDefault(...)` auf `static` achten · `LocalizationLocator` ist die Brücke für die spätere `LocalizeExtension` (kein DI im MarkupExtension-Konstruktor)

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
