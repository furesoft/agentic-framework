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
| Packaging | Velopack 1.2.161 (`tools/Pack-Release.ps1` → `vpk pack`), Update-Feed als statisches `releases.win.json` |
| Tests | `tests/AvaloniaAgentWorkspace.Tests` inkl. `LocalizationTests` (Key-Parität, keine leeren Werte) |
| App-Icon | `src/App/Assets/app.ico`, **generiert** via `tools/New-AppIcon.ps1` – nicht von Hand editieren |

## Build & Verifikation

```bash
dotnet build AvaloniaAgentWorkspace.slnx
dotnet test  AvaloniaAgentWorkspace.slnx
dotnet run   --project src/App/AvaloniaAgentWorkspace.App.csproj
```

**Commit-Regel:** pro Feature ein Conventional Commit (`feat(core): …`) – Details in `.github/copilot-instructions.md`.

## CI (`.github/workflows/ci.yml`)

Ein Job, **`ubuntu-latest`**: Checkout mit `fetch-depth: 0` → .NET **9.0.x + 10.0.x** → `restore` → `build -c Release --no-restore -warnaserror` → `test --no-build` (TRX nach `artifacts/test-results`) → `pwsh tools/Test-Localization.ps1` → `publish` nach `artifacts/publish` → `upload-artifact`.

- **Zwei SDKs** sind Pflicht: das `.slnx`-Format baut nur das .NET-10-SDK, die Tests laufen aber auf der 9.0-Runtime.
- **Nur `ubuntu-latest` existiert:** das Projekt liegt auf `git.furesoft.de` (Forgejo Actions). Ein `windows-latest`-Job bleibt mit „Kein passender Runner online mit Label: windows-latest“ hängen – Jobs müssen also POSIX sein (`"$SOLUTION"`, nicht `$env:SOLUTION`) und dürfen sich nicht auf Windows-Pfade/Tools verlassen.
- **Localization-Gate:** `tools/Test-Localization.ps1` prüft Katalog-Parität, Duplikate, leere Werte **und** jeden aus XAML/C# referenzierten Schlüssel (`{loc:Localize Key}`, `.Get("Key"`, `.GetLocalized("Key"`, `_localization["Key"]`). Unreferenzierte Schlüssel sind nur `INFO` (dynamisch gebildete Keys wie `Plugins.{id}.Description`).

## Release (`.github/workflows/release.yml`)

Ein Job, **`ubuntu-latest`** (der einzige verfügbare Runner), Trigger `push` auf Tags `v*` plus `workflow_dispatch` mit Pflicht-Input `version`: Checkout mit `fetch-depth: 0` → .NET **9.0.x + 10.0.x** → `dotnet tool install --global vpk --version 1.2.161` → Version auflösen → `restore` → `build -c Release -warnaserror` → `vpk download github` (Vorgänger-Pakete) → `pwsh tools/Pack-Release.ps1` → `vpk upload github --merge --publish` → `upload-artifact` (14 Tage).

- **`ubuntu-latest` ist ausreichend:** `vpk` ist ein .NET-Tool; `vpk pack --runtime win-x64` erzeugt Windows-Pakete (Setup.exe, `*-full.nupkg`) plattformübergreifend. Nur **MSI**-Installer verlangen Windows.
- **Version kommt aus dem Tag** (nicht aus GitVersion), wird per SemVer-Regex geprüft und als `PACK_VERSION`/`RELEASE_TAG` nach `$GITHUB_ENV` geschrieben; ein `-`-Suffix setzt `--pre` (Pre-Release). Lokal weiterhin GitVersion.
- **`vpk download github` vor `vpk pack`** liefert die Vorgänger-Pakete nach `artifacts/releases`: nötig für Delta-Pakete und dafür, dass `releases.win.json` **alle** Remote-Pakete spiegelt. Erstes Release → `continue-on-error: true` + Warnung.
- **`--merge` ist Pflicht**, sobald ein Release existiert; ohne das Flag ersetzt der Upload die Assets und der Feed verliert ältere Einträge.
- **Feed-Kopplung:** `UpdateFeedSettings.DefaultFeedUrl` muss auf den Host zeigen, auf den der Workflow hochlädt (GitHub-Variante: `https://github.com/{owner}/{repo}/releases/latest/download`).
- **Kein GitHub-Remote:** der Workflow ist vorbereitet, läuft hier aber nicht (siehe CI-Abschnitt).

## Packaging (Velopack)

`src/App` referenziert `Velopack` **1.2.161**; `Program.Main` beginnt mit `VelopackApp.Build().Run()` (vor jeder Avalonia-Initialisierung). Paketiert wird über `tools/Pack-Release.ps1`:

```powershell
./tools/Pack-Release.ps1                                   # Publish win-x64 (self-contained) + vpk pack
./tools/Pack-Release.ps1 -PackVersion 1.0.0                 # Version überschreiben
./tools/Pack-Release.ps1 -FrameworkDependent -SkipPublish   # kleiner / ohne erneuten Publish
```

- **Ablauf:** `dotnet publish src/App -c Release -r win-x64 --self-contained true -o artifacts/publish` → `vpk pack --packId AvaloniaAgentWorkspace --packVersion <GitVersion.FullSemVer> --packDir … --mainExe AvaloniaAgentWorkspace.App.exe --runtime win-x64 --channel win --outputDir artifacts/releases`.
- **Artefakte** (in `artifacts/releases`, gitignored): `AvaloniaAgentWorkspace-<version>-full.nupkg`, `AvaloniaAgentWorkspace-win-Setup.exe`, `releases.win.json`, `assets.win.json`.
- **Update-Feed:** `src/Core/Updates/UpdateFeedSettings.cs` hält `PackId`, `Channel` (`win`) und `FeedUrl` (statischer Feed, Basis-URL zu `releases.{channel}.json`). Diese Werte **müssen** mit den `vpk`-Argumenten übereinstimmen, sonst sucht die App auf einem nicht existierenden Feed.
- **Signing** fehlt bewusst noch (Task 7.6) – `vpk` warnt bei jedem Lauf über „No signing parameters provided“.

## Updates (Update-Check zur Laufzeit)

Schichten: `IUpdateInstaller` (Port zum Paketierer) → `UpdateService` (Fassade) → UI. `Velopack` selbst kennt **nur** `src/App`.

- **Core:** `UpdateCheckResult` (`NotChecked`/`UpdateAvailable`/`UpToDate`/`Unsupported`/`Failed`), `UpdateApplyResult`, `UpdateVersion.Read(assembly)` (Informational Version ohne `+metadata`), `NullUpdateInstaller` (meldet `Unsupported`) und `UpdateService` (serialisiert über `SemaphoreSlim`, wandelt Exceptions in `Failed`, publiziert `StateChanged`).
- **DI:** `AddCoreServices()` registriert `TryAddSingleton<IUpdateInstaller>` (No-op) und `AddSingleton<IUpdateService>`; `App.ConfigureServices()` überschreibt den Installer mit `VelopackUpdateInstaller` (letzte Registrierung gewinnt).
- **App-Adapter:** `VelopackUpdateInstaller` baut den `UpdateManager` in einem `Lazy<UpdateManager?>` – der Konstruktor liest den lokalen Installationszustand und darf nicht zur DI-Zeit laufen. Fehlt die Installation (`IsInstalled == false` / `NotInstalledException`), wird `null` geliefert und alles zu `Unsupported` degradiert.
- **Startprüfung:** `App.OnFrameworkInitializationCompleted` startet `_ = CheckForUpdatesAsync()` parallel zum LLM-Check; nur bei `IsUpdateAvailable` wird der transiente `UpdateDialogWindow` über `Dispatcher.UIThread` auf einem sichtbaren Owner geöffnet (`Show()` als Fallback).
- **Manuell:** Settings-Abschnitt „Updates“ mit `CurrentVersionText`, `CheckForUpdatesCommand` und Statuszeile (Schlüssel + Argumente, damit `CultureChanged` neu rendern kann).

Gotchas:
- `dotnet run` ist **kein** Velopack-Build → kein Dialog, keine Exception. Der Update-Dialog lässt sich nur mit einem paketierten Build wirklich verifizieren.
- `manager.ApplyUpdatesAndRestart(...)` beendet den Prozess sofort; nach dem Aufruf läuft kein Code mehr.
- `UpdateFeedSettings` (`PackId`, `Channel`, `FeedUrl`) muss exakt zu den `vpk pack`-Argumenten passen.
- `ShowDialog` braucht einen **sichtbaren** Owner, sonst `Show()`.
- Im Dialog-Fenster `DataContext` **vor** `InitializeComponent()` setzen (gleiches Muster wie `ChatOverlayWindow`).

## Versionierung (GitVersion)

Alle Projekte bekommen ihre Version aus `GitVersion.yml` (Repo-Root) über `Directory.Build.props` → `GitVersion.MsBuild` **6.8.2** (`PrivateAssets="all"`). Kein `<Version>` in den `.csproj`!

- **Workflow:** `GitHubFlow/v1` (ein `main` + kurzlebige Feature-/PR-Branches). `mode` gibt es in GitVersion 6 **nicht** mehr; ehemaliges `ContinuousDeployment` = leeres Label auf `main` + Commit-Anzahl in der Pre-Release-Nummer → z. B. `0.1.0-54`.
- **Inkremente** kommen aus Conventional Commits: `!`/`BREAKING CHANGE` → Major, `feat:` → Minor, `fix:`/`perf:`/`refactor:` → Patch. Sie greifen erst **ab dem ersten Tag** (Version-Source); ohne Tag bleibt die Basis `0.1.0`.
- **Kontrolle:** `src/*/obj/gitversion.json` enthält alle Variablen (`SemVer`, `FullSemVer`, `AssemblySemVer`, `InformationalVersion`, …); die generierten Attribute stehen in `obj/Release/net9.0/*.AssemblyInfo.cs`.
- **Test:** `AssemblyVersionTests` (4 Tests) prüft gültiges SemVer, dass **nicht** der SDK-Default `1.0.0` gestempelt ist, die Übereinstimmung von `AssemblyVersion` und Informationsversion und dass Core- und Test-Assembly dieselbe Version tragen.

## Architektur-Kurzüberblick

```text
src/Core   -> UI-frei: Models, Interfaces, Services, Localization, Plugins
src/App    -> Avalonia: Views, ViewModels, DI-Setup
```

- `ISemanticKernelService` kapselt Kernel + Chat-History + Streaming
- `Plugins/BuiltIn/BuiltInPlugins` liefert die Standard-Plugins `Time`, `FileIO`, `Http`, `SystemInfo`, `WebScraper` **plus** `UtcpBridge` (Registrierung im DI-Factory-Lambda von `AddCoreServices`)
- `Plugins/BuiltIn/UtcpBridgePlugin` ist eine **JSON-RPC-2.0-Brücke** über alle anderen Plugins (`FromPlugins(...)` wrappt sie) → Methoden `tools/list`, `tools/call`, `rpc.discover` + direkter Toolname; Modelle in `Core/Models/JsonRpc*` und `UtcpToolDescriptor`
- `Plugins/BuiltIn/WebScraperPlugin` lädt Seiten (`scrape_page` → `WebPageContent`, `scrape_text` → nur Text); HTML-Reduktion in `Plugins/BuiltIn/HtmlTextExtractor` (regex-basiert, **kein** Parser-Paket), URL-Validierung gemeinsam in `Plugins/BuiltIn/HttpUri`
- **Plugin-System (Entscheidung 2026-11-07):** **MEF** (`System.ComponentModel.Composition`) ist das langfristige Modell – ein Plugin kommt aus NuGet/lokaler DLL und liefert **Agent-Fähigkeiten und/oder UI-Beiträge**. Kontrakte gehören UI-frei nach `Core/Plugins/Contracts`; ein UI-Beitrag übergibt den **ViewModel-`Type`**, aufgelöst über den `ViewLocator` der App (Core bleibt Avalonia-frei). Komposition läuft pro Plugin in einem collectible `AssemblyLoadContext`.
- `INuGetPluginLoader` + `NullNuGetPluginLoader` (Headless-Fallback) in `Core/Interfaces`/`Core/Services`. Default ist `DynamicPluginLoader` (`Plugins/Marketplace`, `NuGet.Protocol`): v3-Suche/-Versionen, `LoadAsync` (`install → compose → Kernel-Funktionen registrieren → UI-Seiten registrieren`), `UnloadAsync` (Kernel abmelden, Seiten entfernen, ALC entsorgen) und `UninstallAsync` (entladen + **alle** Versionen von Platte löschen) sind **implementiert**; Download/Extraktion liegen in `IPluginPackageManager`, die Komposition in `IPluginCompositionService`.
- MEF-Kontrakte **vorhanden** (`Plugins/Contracts`): `IAgentWorkspacePlugin` (Id/Name/Version/Author/Description), `IAgentPlugin.AgentFunctions` (`object` mit `[KernelFunction]`-Methoden), `IUiPlugin.Views` (`PluginViewContribution` mit `NavigationKey` + `ViewModelType`). **Kein** MEF-Attribut in Core – `[Export]` gehört ins Plugin.
- **MEF-Komposition vorhanden** (`Plugins/Composition`, `System.ComponentModel.Composition` 10.0.14 = MEF1, weil MEF2 kein `DirectoryCatalog` hat): `IPluginCompositionService.Compose(InstalledPluginPackage)` → `ComposedPlugin`. Ablauf: `PluginLoadContext` (collectible, `isCollectible: true`, Probe-Map `*.dll` rekursiv) → Assemblies laden → `AggregateCatalog(AssemblyCatalog je Datei)` → `CompositionContainer` → Exports dedupliziert nach `GetType()` → `ComposedPlugin` (`AgentPlugins`/`UiPlugins` gefiltert, `Dispose()` = Container weg + ALC `Unload()`). `HostSharedAssemblies` ist die **Präfix-Allow-List** (`AvaloniaAgentWorkspace`, `Avalonia`, `PleasantUI`, `Microsoft.SemanticKernel`, `Microsoft.Extensions.`, `ModelContextProtocol`, `System.ComponentModel.Composition`) – diese Assemblies liefert immer der Host, sonst wäre `IAgentWorkspacePlugin` ein anderer Typ.
- `IPluginPackageManager`/`PluginPackageManager` (`Plugins/Marketplace`) besitzt die **Dateiebene**: `{DataDirectory}/plugins/{id}/{version}` (alles kleingeschrieben), Installieren, Deinstallieren, `GetInstalledPackages`. Pfadregel ist eine **reine Methode** (`GetInstallDirectory`) – ohne Disk/Netz testbar; `IsInstalled` verlangt ≥1 DLL. Installation läuft über ein **Staging-Verzeichnis** + `Directory.Move` (atomar). `.nupkg` ist ein ZIP → `ZipFile.ExtractToDirectory`; `CopyNupkgToStreamAsync` liefert **`false`** statt zu werfen.
- `IMCPServerAdapter`/`LocalMcpAdapter` übersetzen MCP-Tools in SK-Funktionen (`CreateKernelPlugin`); Transport/Protokoll kommt aus dem `ModelContextProtocol`-SDK 2.4.0
- `Models/McpServerConfiguration` beschreibt Stdio- (Command/Arguments) und SSE-Server (Url/Headers) in einem JSON-serialisierbaren Objekt

## PleasantUI-Controls – Kurzreferenz

> Quelle: `PleasantUI.xml` (XML-Doku) + Reflection über `PleasantUI.dll` **5.2.2**. Property-Namen sind verifiziert – bei einem Bump gegenprüfen.
> Namespace für XAML: `xmlns:pui="using:PleasantUI.Controls"` (+ Unter-Namespaces `PleasantUI.Controls.Flyout`, `.Docking`, `.Chrome`).

### Fenster, Shell & Layout

| Control | Wofür | Wichtige Properties |
|---------|-------|---------------------|
| `PleasantWindow` | Fenster-Root mit Titelleiste/Caption-Buttons | `TitleContent`, `LeftTitleBarContent`, `Subtitle`, `DisplayIcon`, `CaptionButtons`, `EnableBlur`, `EnableCustomTitleBar`, `ExtendsContentIntoTitleBar`, `TitleBarHeight`, `SplashScreen`, `IsCloseButtonVisible`/`IsMinimizeButtonVisible`/`IsRestoreButtonVisible`/`IsFullScreenButtonVisible` |
| `PleasantWindowBase` | Basis von `PleasantWindow` | `ModalWindows`, `SnackbarQueueManager` – **hier** holt man Dialog-/Toast-Ziele ab |
| `PleasantView` | Shell-Inhalt **innerhalb** des Fensters | `ModalWindows`, `SnackbarQueueManager` (dasselbe Paar, aber ohne Fenster) |
| `PleasantMiniWindow` | Kleines Hilfsfenster (Tool/Palette) | `EnableBlur`, `ShowPinButton`, `ShowHiddenButton` |
| `PleasantBorder` | Karten-/Flächen-Container | `BackgroundLevel` (Abstufung der Flächenfarbe), `StyleKeyOverride` |
| `PleasantPopupElement` | Basis von `ContentDialog`/`PleasantSnackbar` | nur `Content` – keine eigenen Properties |
| `ModalWindowHost` | Host für modale Overlays | wird von der Shell gesetzt, nicht selbst instanziieren |

### Navigation

| Control | Wofür | Wichtige Properties |
|---------|-------|---------------------|
| `NavigationView` | Hauptnavigation (`: TreeView`) | `TopItems`, `BottomItems`, `SelectedContent` (**read-only**), `SelectedContentTemplate` (nur für VM-Content), `ShowBackButton`, `BackButtonCommand`, `IsOpen`, `AlwaysOpen`, `CompactPaneLength`, `OpenPaneLength`, `Position`, `DynamicDisplayMode`, `BindWindowSettings`, `ItemsAsStrings`, `TransitionAnimation` |
| `NavigationViewItem` | Ein Navigationspunkt | `Header` (**Pane-Label** + Tooltip bei geschlossener Pane), `Title` (Überschrift im Inhaltsbereich), `Icon` (Geometry), `Content`, `IsOpen` (**nicht** `IsExpanded`), `IsSubMenuOpen`, `ClickMode`, `SelectOnClose` |
| `NavigationViewSubMenuControl` | Untermenü-Container | – |
| `BreadcrumbBar` / `BreadcrumbBarItem` | Pfad-/Hierarchie-Navigation | `IsLastItemClickEnabled`; Item: `BreadcrumbBarItemClickedEventArgs` |
| `PleasantTabView` / `PleasantTabItem` | Tab-Leiste (ersetzt `TabControl`) | TabView: `AdderButtonIsVisible`, `MarginType`, `ItemsMargin`, `MaxWidthOfItemsPresenter`, `SecondaryBackground`; Item: `IsClosable`, `IsEditedIndicator`, `IsClosing` |

### Dialoge, Popups & Benachrichtigungen

| Control | Wofür | API / Wichtige Properties |
|---------|-------|---------------------------|
| `ContentDialog` | Modaler Dialog | `Content` + `BottomPanelContent` (Button-Leiste). **Kein `Title`** → Überschrift in `Content` legen. `ShowAsync()` / `ShowAsync<T>()` (Rückgabewert via `CloseAsync(object)`), Overloads für `TopLevel`/`Window`/`IPleasantWindow`; `IsClosed`, `IsClosing` |
| `PleasantSnackbar` | Toast-Benachrichtigung | **static** `PleasantSnackbar.Show(PleasantSnackbarOptions)` (+ Overloads mit `TopLevel`/`Window`/`IPleasantWindow`) → nicht selbst instanziieren |
| `PleasantSnackbarOptions` | Toast-Konfiguration | `new PleasantSnackbarOptions(string message)`; `Title`, `Icon`, `NotificationType`, `TimeSpan`, `IsClosable`, `ButtonText`, `ButtonAction`, `ActionButton`, `Closed`/`Closing` |
| `PleasantDrawer` | Seiten-/Randpanel | `Position` (`DrawerPosition.Left/Right/Top/Bottom`), `PanelWidth`, `PanelHeight`, `Title`, `FooterContent`, `IsModal`, `CanLightDismiss` |
| `PopConfirm` | Bestätigung direkt am Button | `PopupHeader`, `PopupContent`, `ConfirmCommand`, `CancelCommand`, `Icon`, `TriggerMode`, `Placement`, `IsDropdownOpen` |
| `PleasantFlyout` / `PleasantMenuFlyout` | Gestylte Flyouts | Presenter: `PleasantFlyoutPresenter`, `PleasantMenuFlyoutPresenter` |
| `PleasantMenu` | Launcher-/Kachelmenü | `PleasantMenuItem` (großer Icon-Button im Grid), `PleasantMenuFooterItem` (kleiner Footer-Button) |
| `PleasantTrayPopup` | Tray-/Statusfenster | Struktur: Header, Status-Zeile, Content, Footer – alle einzeln ausblendbar |

### Eingabe & Auswahl

| Control | Wofür | Wichtige Properties |
|---------|-------|---------------------|
| `MarkedTextBox` / `MarkedNumericUpDown` | Eingabefeld mit hervorgehobener „Mark"/Einheit | `Mark` |
| `PathPicker` | Datei-/Ordnerauswahl über Platform-Picker | `Mode` (`PathPickerMode`), `SelectedPaths`, `SelectedPathsText`, `AllowMultiple`, `FileFilter`, `DefaultFileExtension`, `SuggestedFileName`, `SuggestedStartPath`, `Title`, `ButtonContent`, `UseCustomPicker`, `Command`, `IsClearSelectionOnCancel`, `IsOmitCommandOnCancel` |
| `PleasantFileChooser` | Eigener Datei-Browser (statt Platform-Dialog) | `CurrentPath`, `Items`, `SelectedItems`, `Filters`, `FilterText`, `QuickLinks`, `FileName`, `CanGoBack/Forward/Up`, `IsLoading`; dazu `PleasantFileChooserOptions`, `PleasantFileChooserFilter`, `PleasantFileChooserItem` |
| `PinCode` | Code-Eingabe in Zellen | `Digits`, `StyleKeyOverride`; `PinCodeCompleteEventArgs`, `PinCodeMode` (erlaubte Zeichen) |
| `PleasantDatePicker` | Gestylter DatePicker | Template braucht **`PART_ClickArea`** (sichtbarer Container) + **`PART_FlyoutButton`** (versteckter 0-Größen-Button für Avalonia-Verdrahtung) |

### Datenanzeige & Listen

| Control | Wofür | Wichtige Properties |
|---------|-------|---------------------|
| `ItemListPanel` | Listen-/Such-Panel mit Leerzustand | `ItemsSource`, `ItemTemplate`, `SearchText`, `SearchWatermark`, `IsMultiSelectMode`, `SelectedItem`, `SelectedCount`, `IsLoading`, `LoadingTitle`/`LoadingSubtitle`, `EmptyStateTitle`/`EmptyStateSubtitle`, `BulkActionsContent`, `FooterContent` |
| `SelectionList` / `SelectionListItem` | Auswahl-Liste (`: ListBox`) mit Titel/Untertitel/Bild | `TitleMemberBinding`, `SubtitleMemberBinding`, `TimestampMemberBinding`, `ImageMemberBinding`, `ImageTemplate`, `Orientation`, `EmptyMessage` |
| `PropertyGrid` / `PropertyRow` | Label/Wert-Tabelle | Grid: `Rows`, `LabelColumnWidth`, `RowSpacing`; Row: `Label`, `Value`, `ValueKind` (`Text`/`Link`/`Status`/`Custom`), `ValueBrush`, `ValueTemplate`, `LinkCommand`, `LinkCommandParameter`, `ToolTipText` |
| `Timeline` / `TimelineItem` | Ereignis-Zeitleiste | `TimeMemberBinding`, `HeaderMemberBinding`, `ContentMemberBinding`, `IconMemberBinding`, `IconTemplate`, `DescriptionTemplate`, `Mode`, `TimeFormat`; Item: `Type` (`Default`/`Ongoing`/`Success`/`Warning`/`Error`), `Position`, `Time`, `Icon`, `LeftWidth`/`RightWidth`, `IconWidth` |
| `DashboardCard` | Karte mit Kopf/Inhalt/Footer | `HeaderContent`, `Subtitle`, `ToolbarItems`, `FooterContent`, `ContentPadding`, `ShowScrollViewer` (+ `Content`) |
| `InformationBlock` | Hinweis-Box (`: ContentControl`) | nur `Icon` – Text kommt über `Content` |
| `ProgressRing` | Lade-/Fortschrittsanzeige | `IsIndeterminate`, `ValueAngle`, `StartAngle`, `EndAngle`, `Thickness`, `PreserveAspect` |
| `SmoothScrollViewer` | ScrollViewer mit weichem Scrollen | `SmoothScrollDuration`, `SmoothScrollEasing`, `AllowAutoHide`, `IsScrollChainingEnabled`, `IsExpanded` |
| `CommandBar` / `CommandBarButton` | Aktionsleiste mit Overflow | `PrimaryCommands`, `SecondaryCommands`, `OverflowButtonVisibility`, `IsDynamicOverflowEnabled`, `ClosedDisplayMode`, `DefaultLabelPosition`, `ItemsAlignment`; Button: `Icon`, `Label`, `KeyboardAcceleratorText`, `DynamicOverflowOrder`, `IsCompact`; dazu `CommandBarSeparator`, `CommandBarToggleButton`, `ICommandBarElement` |
| `TreeViewPanel` / `TreeViewSection` | Durchsuchbarer Baum | Panel: `Sections`, `FilterText`, `FilterWatermark`, `SelectedItem`, `SelectedSection`, `ShowCollapseButton`/`ShowExpandButton`; Section: `SectionIcon`, `IconBackground`, `IconForeground`, `IsExpanded`, `IsLoading`, `LoadingText`, `FilterText`, `MaxListHeight`, `SelectedItem` |
| `StatusItem` | Statusanzeige (Icon + Text) | – |
| `OptionsDisplayItem` | Einstellungs-Zeile | `Header`, `Description`, `Icon`, `Content`, `ActionButton`, `Navigates`, `NavigationCommand`, `Expands`, `IsExpanded` |
| `VirtualizingWrapPanel` | Umbruch-Panel mit Virtualisierung | ersetzt `WrapPanel` in langen Listen |
| `Ripple` / `RippleEffect` / `RippleHandler` | Klick-Welleneffekt | an Buttons/Items anhängen |

### Docking, Wizard, Startup

| Control | Wofür | Wichtige Properties |
|---------|-------|---------------------|
| `ReDock` | Drei-Spalten-Docking (links/Mitte/rechts) | Panels kollabieren sauber, wenn sie versteckt werden; dazu `ReDockHost`, `DockArea`, `SideBar`, `SideBarButton` |
| `InstallWizard` / `WizardStep` | Installer-/Setup-Ablauf | `AppName`, `AppIcon`, `Steps`, `CurrentStepIndex`, `CurrentStep`, `Progress`, `StatusMessage`, `ShowProgressBar`, `ShowCancelButton`, `NextButtonText`, `BackButtonText`, `CancelButtonText`, `SystemInfo`, `FooterText`; Step: `Header`, `Description`, `Content`, `StepNumber`, `IsActive`, `IsCompleted`, `CompletionState` |
| `PleasantSplashScreen` | Start-Overlay | **nicht** instanziieren – wird aus `PleasantWindow.SplashScreen` befüllt (`IPleasantSplashScreen`) |
| `ThemePreviewVariantScope` | Theme-Vorschau | erzwingt die korrekte Darstellung der aktuellen Theme-Variante |

### Merkregeln

- **Vor jedem Eigenbau zuerst hier nachsehen** – für Liste+Suche (`ItemListPanel`), Label/Wert (`PropertyGrid`), Zeitleiste (`Timeline`), Pfadauswahl (`PathPicker`), Tabs (`PleasantTabView`), Bestätigung (`PopConfirm`/`ContentDialog`), Hinweis (`InformationBlock`), Toast (`PleasantSnackbar`) gibt es fertige Controls.
- **`PleasantSnackbar` und `ContentDialog` werden gezeigt, nicht eingebettet**: `PleasantSnackbar.Show(...)` (static) bzw. `dialog.ShowAsync(...)`. Die Snackbar-Queue hängt am `TopLevel` (`WindowHelper.GetSnackbarQueueManager`).
- Enums leben teils außerhalb von PleasantUI: `NotificationType` = `Avalonia.Controls.Notifications.NotificationType` (`Information`, `Success`, `Warning`, `Error`).
- Konkrete Fallstricke (Navigation, Theming, Akzent, Icons) stehen im Abschnitt **Gotchas** – dort ist die Wahrheit gepflegt, hier nur der Katalog.

## Gotchas (gesammelt)

<!-- Format: - **[Bereich]** Problem -> Lösung -->

- **[CI]** „Kein passender Runner online mit Label: windows-latest“ (Forgejo Actions) heißt nur, dass es dieses Label auf `git.furesoft.de` nicht gibt – verfügbar ist `ubuntu-latest`. Der Label-Wechsel allein bricht den Job trotzdem, weil die Windows-Fassung PowerShell-Syntax in `run:` nutzt (`$env:SOLUTION`); unter Bash gilt `"$SOLUTION"`, und `shell: pwsh` gehört nur an Schritte, die wirklich ein `.ps1` aufrufen.
- **[Tray]** `TrayIcon` gehört **nicht** in den visuellen Baum: anlegen im Code und über das attached Property registrieren – `TrayIcon.SetIcons(this, new TrayIcons { trayIcon })` in `OnFrameworkInitializationCompleted`, sonst erscheint kein Symbol. Typen (`TrayIcon`, `TrayIcons`, `NativeMenuItem`, `NativeMenuItemSeparator`, `WindowIcon`) liegen in `Avalonia.Controls`; die `ref/net8.0`-Assemblies geben sie über Reflection nicht preis – `lib/net8.0`-XML-Doku bzw. String-Scan der DLL sind die verlässliche Quelle.
- **[Tray]** Natives Menü kennt keine Bindings: `ToolTipText` und die `Header` der `NativeMenuItem`s müssen bei `CultureChanged` neu gesetzt werden (`Dispatcher.UIThread.Post`), und `TrayIcon.Dispose()` gehört in `ShutdownRequested` (sonst bleibt ein Geister-Symbol zurück).
- **[Tray]** Icon-Uri braucht den **Assembly-Namen**: `avares://AvaloniaAgentWorkspace.App/Assets/app.ico` (Projektname `AvaloniaAgentWorkspace.App`, kein `AssemblyName`-Override).
- **[Overlay]** Schwebendes Overlay: zweite View-Instanz auf demselben Singleton-ViewModel (gemeinsamer Verlauf) + `ShowInTaskbar="False"`, `Topmost="True"`. Fenster **transient** registrieren und beim `Closed`-Event die Referenz im Host löschen – sonst wirft `Show()` auf einem geschlossenen Fenster. `Esc` → `Hide()` (Zustand bleibt), ✕ → wirklich schließen.
- **[Overlay]** Ecke unten rechts: `Screens.ScreenFromWindow(this) ?? Screens.Primary`, `Bounds` sind **DIPs**, `WorkingArea` ist in **Pixel** – `Position` nur mit `* screen.Scaling` berechnen, sonst sitzt das Fenster bei 125 %/150 % außerhalb.
- **[Release]** `vpk upload github` ohne `--merge` überschreibt die Assets des Releases, statt sie zu ergänzen – der Feed verliert dann alle älteren Einträge. `vpk pack` ohne vorheriges `vpk download` erzeugt weder Delta-Pakete noch einen vollständigen Feed.
- **[Release]** Feed-URL und Upload-Ziel sind **eine** Entscheidung: `UpdateFeedSettings.DefaultFeedUrl` (aktuell `git.furesoft.de`) muss zum publizierenden Host passen, sonst prüft die App (Task 7.5) gegen einen toten Feed.
- **[Velopack]** Paketversion muss beim Upload **höher** sein als die zuletzt veröffentlichte – GitVersion (`0.1.0-56`) erledigt das lokal, im Release-Workflow kommt sie aus dem Tag.
- **[Localization]** Beim Sprachwechsel muss das UI neu binden; `LocalizeExtension` liefert eine `Binding` auf ein `LocalizedText`-Objekt (INPC), das auf `CultureChanged` hört.
- **[Localization]** `SetCulture` feuert zusätzlich `PropertyChanged("Item[]")` + `PropertyChanged(nameof(CurrentCulture))` – nötig für Indexer-/`CurrentCulture`-Bindings.
- **[Localization]** Sprachdateien sind `EmbeddedResource`; Prefix `AvaloniaAgentWorkspace.Core.Localization.Lang.` – neue Sprache = neue JSON-Datei, kein Code-Change.
- **[Localization]** `CultureChanged` ist ein **schwaches Event** (`WeakReference`-Liste) – sonst halten View-Instanzen am Singleton-Dienst fest (Leak). Beim Testen beachten: Handler ohne starke Referenz können wegfallen.
- **[Localization]** `LocalizationService.GetCatalog(culture)` liefert die Rohdaten einer Sprache (Tests, CSV-Export) – im Interface absichtlich nicht enthalten.
- **[Localization]** Sprachnamen im UI kommen aus dem Katalog (`Language.{culture.Name}`), nicht aus `CultureInfo.DisplayName` – sonst zeigt die Liste OS-Sprache statt UI-Sprache und wechselt nicht live mit. Muster: `CultureOption` (analog `AccentOption`) mit `RefreshName` im `CultureChanged`-Handler.
- **[Localization]** Listen-Items mit lokalisiertem Text brauchen einen Refresh im `CultureChanged`-Handler (`RefreshCultureNames`/`RefreshAccentNames`) **und** ein `OnPropertyChanged` für alle lokalisierten Properties – `{loc:Localize}`-Bindings aktualisieren sich selbst, VM-Properties (`=> _localization[...]`) nicht.
- **[Avalonia 12]** `IBinding`, `InstancedBinding`, `IAvaloniaObject` und `[MarkupExtensionReturnType]` existieren **nicht mehr** → MarkupExtension gibt `Avalonia.Data.Binding` (mit `Source`/`Mode`) zurück, kein eigenes `IBinding`.
- **[AXAML]** MarkupExtensions können keinen DI-Container auflösen → `LocalizationLocator.Current` (static, beim App-Start gesetzt, `null` im Designer ⇒ Key wird als Text angezeigt).
- **[AXAML]** `Design.DataContext` nur bei parameterlosen VM-Konstruktoren; DI-VMs (z. B. `MainViewModel`) dürfen dort nicht stehen.
- **[AXAML]** Symbol-Glyphen (Segoe Fluent Icons) brauchen `FontFamily="{StaticResource SymbolThemeFontFamily}"`.
- **[MVVM]** Seiten-Views werden vom `ViewLocator` per Namenskonvention erzeugt (`XxxViewModel` → `Views.XxxView`) → Views brauchen parameterlose Konstruktoren.
- **[MVVM]** `ViewLocator.Build` darf **kein** Literal rendern (Regel W6): Fallback über `LocalizationLocator.Current.Get("Errors.ViewNotFound", typeName)`; im Designer (`Current == null`) bleibt der Typname.
- **[MVVM]** `ViewLocator.Match` prüft `data is ViewModelBase` → **jede** Seite, die der Locator rendern soll, muss von `ViewModelBase` erben (nicht direkt `ObservableObject`), sonst bleibt der Inhaltsbereich leer.
- **[Navigation]** `NavigationView` ist ein `TreeView`: `SelectedContent` wird **nur** beim Wechsel von `SelectedItem` aus `NavigationViewItem.Content` neu aufgelöst. Beim Attach ans Logical Tree wird `Items[0]` automatisch selektiert – ist `Content` da noch `null` (DataContext fehlt), bricht `ChangeNavigationContent` ab und der Inhalt bleibt dauerhaft leer. Lösung: `DataContext` **vor** `InitializeComponent()` setzen **und** in `OnLoaded` die Auswahl einmal neu setzen (`SelectedItem = null` → zurück), wenn `SelectedContent` noch `null` ist.
- **[Navigation]** Ein `NavigationViewItem.Content` als **View-Instanz** ist der stabile Weg (`<pui:NavigationViewItem.Content><views:ChatView DataContext="{Binding ChatPage}"/></pui:NavigationViewItem.Content>`): `OnSelectedItemChanged` → `FindContentInHierarchy` gibt `item.Content` unverändert zurück und der `ContentPresenter` (Template-Part `PART_SelectedContentPresenter`) hostet das Control direkt.
- **[Navigation]** `SelectedContentTemplate` (kein Default) **nicht** auf einen `ViewLocator` setzen, wenn `Content` bereits ein `Control` ist: der Presenter baut das Template blind, der Locator macht daraus per Namenskonvention ein **neues** View (`ChatView` → `ChatView` ohne DataContext) bzw. landet für Framework-Typen im `Errors.ViewNotFound`-Fallback – sichtbar als roher Typname (z. B. `Avalonia.Controls.Border`) im Inhaltsbereich. `SelectedContent` ist eine **read-only** `DirectProperty` (kein Setter, kein `SetValue`).
- **[Navigation]** Das in der PleasantUI-Doku gezeigte `Content="{x:Type views:HomeView}"` funktioniert nicht (im Control gibt es keine Typ-Auflösung).
- **[Navigation]** Dynamische Einträge (Plugin-Seiten) gehören dem **UI-Thread**: `NavigationView.Items` ist eine `ItemCollection`, kein `ObservableCollection`-Binding – Einträge im Code-behind per `Items.Add(...)` verwalten und den Aufruf über `Dispatcher.UIThread.Post` marshallen, wenn die Änderung aus einem Hintergrund-Ladevorgang kommt. Einträge in einem `Dictionary<string, NavigationViewItem>` halten, damit ein erneutes Registrieren den Titel aktualisiert statt zu duplizieren.
- **[Plugins]** `NavigationViewItem.Icon` ist eine **`Geometry`** (nicht `string`/`ImageSource`) → `PluginIconResolver` löst den `IconKey` per Reflection gegen `PleasantUI.MaterialIcons` (statische Properties, `IgnoreCase`) auf, Fallback `MaterialIcons.PuzzleOutline`.
- **[Plugins]** Plugin-Seiten laufen **nicht** durch `ViewLocator.Match` (der prüft `data is ViewModelBase`), weil Plugin-VMs von fremden Assemblies kommen → `PluginViewFactory` ruft `ViewLocator.ResolveViewType(type)` direkt auf, erzeugt die View per `Activator` und setzt `DataContext` selbst. Ausnahmen abfangen: ein kaputtes Plugin darf die Shell nicht beenden.
- **[Plugins]** `IPluginUiRegistry` ist die Entkopplung Loader → Shell (`Pages` + `PagesChanged`); Seiten tragen den **ViewModel-Typ** statt einer Instanz, die Shell entscheidet über die Instanziierung. Beim `Unload`/`DisposeAsync` des Loaders `Clear()` aufrufen, sonst zeigen Einträge auf Typen aus entladenen Assemblies.
- **[Provider]** `ModelProviderProfile.ApiKey` ist `[JsonIgnore]` und bleibt **Laufzeit-only** (MP.4 bewusst übersprungen). Ein Provider-Wechsel schreibt Endpoint/Modell über `IModelProviderCatalog.Save(profile)`, den Key aber nur ins Profil + `NotifyChanged()` – der Kernel zieht ihn sofort, die Platte nie.
- **[Provider]** `IModelProviderCatalog.Save`/`SetActive` feuern `Changed`, und `SemanticKernelService` verwirft daraufhin den Kernel. Ein eigenes `ResetKernel()` im UI ist **überflüssig** – genau deshalb braucht das `SettingsViewModel` gar keinen `ISemanticKernelService`.
- **[Provider]** `ModelProviderDescriptor.DisplayNameKey` zeigt auf `Providers.{Kind}.Name`; fehlt der Key im Katalog, fällt `ProviderOption.RefreshName` auf `DisplayNameOrKind` zurück und man sieht den Enum-Namen. Beim Anlegen eines Provider-Kinds immer **beide** Kataloge ergänzen.
- **[Provider]** `ILlmConnectionProbe.ProbeAsync(profile)` prüft ein **beliebiges** Profil (nicht nur das aktive) – so lässt sich ein Anbieter testen, bevor man ihn aktiviert. `IModelCatalogService.GetModelsAsync(profile)` bietet dieselbe Overload.
- **[Settings-UI]** Re-Entrancy-Sperre: beim Befüllen der Felder aus einem Profil (`ApplyProfileToFields`) ein `_isApplyingProfile`-Flag setzen, sonst schreiben die `OnXChanged`-Handler die Werte des **neuen** Profils sofort in dieses zurück. Die `SelectedProvider`-Property im Konstruktor über das Backing-Feld zuweisen, damit kein Handler während der Initialisierung feuert.
- **[Settings-UI]** Statuszeilen, die aus einem Key + Argumenten bestehen, müssen den Key **merken** (`_connectionStatusKey`/`_connectionStatusArguments`) und im `CultureChanged`-Handler neu rendern – sonst bleibt die Meldung nach einem Sprachwechsel in der alten Sprache stehen.
- **[Provider]** Lokale Anbieter werden über `ILocalProviderDiscoveryService` gefunden: Kandidaten sind `ModelProviderDefaults.All.Where(d => d.IsLocal)`, geprüft wird mit `IModelCatalogService.GetModelsAsync(ModelProviderProfile.CreateFor(kind), ct)` – also dieselbe Anfrage, die die Settings-Seite später stellt. Kein eigener HTTP-Code, und die Discovery nie über `ILlmAvailabilityService` bauen (der prüft nur das **aktive** Profil).
- **[Provider]** `DiscoverAsync` läuft in `Task.WhenAll` mit einer **gemeinsamen** 2-s-Deadline (`DefaultDiscoveryTimeout`), weil der Katalog-Timeout 10 s beträgt und die UI das nicht abwarten soll. Ein Provider, der antwortet aber 0 Modelle meldet, ist trotzdem ein Treffer (`IsSuccess` zählt, nicht `Models.Count`).
- **[Settings-UI]** Beim Anwenden eines Discovery-Treffers **zuerst** `SelectedProvider` setzen, **dann** Endpoint und Modell: `OnSelectedProviderChanged` ruft `ApplyProfileToFields` und würde die Werte sonst überschreiben.
- **[Plugins]** Plugin-Konfiguration ist **host-verwaltet**: ein Paket deklariert kein Settings-Schema, deshalb speichert `PluginSettingsService` eine opake Schlüssel/Wert-Liste pro (normalisierter) Paket-ID in `AppSettings.PluginSettings`. `GetSettings` gibt eine **Kopie** mit `StringComparer.OrdinalIgnoreCase` zurück – sonst könnte der Aufrufer den persistierten Zustand versehentlich verändern. Schlüssel werden getrimmt und case-insensitive verglichen (ein anders geschriebener Schlüssel aktualisiert den bestehenden Eintrag, statt einen zweiten anzulegen). Wird der letzte Wert entfernt, verschwindet auch der Paket-Eintrag, sonst bleiben leere Hüllen in der Datei. `Set` speichert und feuert `SettingsChanged` nur bei echter Änderung.
- **[Plugins]** Werte liegen im **Klartext** in `appsettings.user.json` → die UI lehnt geheimnisverdächtige Schlüssel (`apikey`/`password`/`secret`/`token`, Leerzeichen entfernt, `OrdinalIgnoreCase`) mit lokalisierter Meldung ab und verweist auf die verschlüsselte Profilverwaltung (Phase MP). Diese Entscheidung gehört nach `IPluginSettingsService`- und `PluginSettingsService`-Doku.
- **[Plugins]** Ein Einstellungs-Panel mit Bearbeitungsfeldern schreibt beim **Fokusverlust** (`UpdateSourceTrigger=LostFocus`), nicht pro Tastendruck – sonst löst jeder Buchstabe `IAppSettingsService.Save()` aus. Für das Freigabe-UI ersetzt `IPluginPermissionService.SetGranted(packageId, capabilities)` die Freigaben eines Pakets durch genau die übergebene Menge (Union/Differenz im VM gerechnet); die alten Grant/Revoke-Kurzbefehle nur noch zeigen, solange das Panel geschlossen ist, sonst gibt es zwei Bedienflächen für denselben Zustand.
- **[Plugins]** Konstruktoren von Item-ViewModels wachsen mit jedem neuen Dienst (`InstalledPluginItemViewModel` hat jetzt `IPluginSettingsService`) – **alle** Aufrufstellen anpassen; instanziiert wird der Typ ausschließlich in `PluginManagerViewModel.ReloadInstalledPackages`.
- **[AXAML]** `TextBox.Watermark` ist in Avalonia 12 **obsolet** (`AVLN5001`) → `PlaceholderText` verwenden. Beim Migrieren von Code-Snippets aus älteren Avalonia-11-Beispielen immer gegenprüfen.
- **[PleasantUI]** `ProgressRing` (PleasantUI) hat **kein** `IsActive` → `AVLN2000`. Für Beschäftigung `ProgressBar IsIndeterminate="True"` mit `IsVisible` an das Busy-Flag binden.
- **[AXAML]** `{x:Static ObjectConverters.IsNotNull}` ist ohne eigenes `xmlns` für `Avalonia.Data.Converters` nicht erreichbar – im Projekt stattdessen ein `bool`-Property (`HasApiKeyStatus`) an `IsVisible` binden.
- **[Adaptive Cards]** Parsen und Rendern strikt trennen: `AdaptiveCards` 3.1.0 (offizielles Paket, Objektmodell + `AdaptiveCard.FromJson`) gehört in **Core**, gerendert wird ausschließlich in **App** durch `Iciclecreek.AdaptiveCards.Rendering.Avalonia` – Core bleibt Avalonia-frei.
- **[Adaptive Cards]** **Laufzeit-XAML-Renderer brauchen einen Loader in der App-Version.** `Iciclecreek.AdaptiveCards.Rendering.Avalonia` 1.0.4 baut seine Controls über `AvaloniaRuntimeXamlLoader.Parse` und verlangt `Avalonia.Markup.Xaml.Loader` *mindestens* 11.1.1. Ohne direkte Referenz löst NuGet auf die **niedrigste** passende Version (11.1.1) auf, während die App Avalonia 12 fährt – dann wirft `RenderCard` `XamlTypeSystemException: Unable to resolve type Avalonia.Data.IBinding`, das Control fängt sie und lässt `Content` auf `null`: die Karte bleibt **stillschweigend leer**. Fix ist eine direkte Referenz `<PackageReference Include="Avalonia.Markup.Xaml.Loader" Version="12.1.5" />`; da 12.1.5 die Mindestanforderung erfüllt, entsteht **keine** NU1608-Warnung. Das gilt analog für jedes Paket, das `AvaloniaRuntimeXamlLoader` benutzt.
- **[Adaptive Cards]** Seit Task **5.8** ist der Eigenbau gelöscht; Karten rendert das NuGet-Paket im `DataTemplate` direkt (`<ac:AdaptiveCardView Card="{Binding}" Action="OnAdaptiveCardAction" />`). Ein eigener Wrapper um `AdaptiveCardRenderer.RenderCard` ist **nicht** nötig und wäre doppelter Code. `HostConfig` bleibt Standard (Theme-Angleichung ist ein eigener Kandidat, kein Teil von 5.8).
- **[Adaptive Cards]** Core-Namespace für eigene Kartentypen **niemals** `...AdaptiveCards` nennen – er verdeckt den Bibliotheks-Namespace und erzeugt `CS0234` in jeder Datei, die `using AdaptiveCards;` braucht. Im Projekt daher `AvaloniaAgentWorkspace.Core.Cards`.
- **[Adaptive Cards]** `AdaptiveCard.FromJson` wirft mehr als `JsonException` (z. B. bei fehlenden Pflichtfeldern) → immer `catch (Exception)` und `null` zurückgeben; eine kaputte Karte darf keine Antwort zerstören.
- **[Adaptive Cards]** **Modelle halten das Schema nicht ein:** in einer echten Antwort stand `"$schema": "https://adaptivecards.net/v1.5/schema/card.json"` und `"type": "card"` (plus `"title"`). `LooksLikeCard` prüfte auf `"type": "AdaptiveCard"` → Karte verworfen, JSON blieb als Codeblock im Markdown. Erkennung deshalb tolerant halten: `type` case-insensitive gegen `AdaptiveCard`/`card` prüfen, `type` vor `FromJson` auf `AdaptiveCard` normalisieren, fehlende `version` defaulten, unbekannte Felder ignorieren. Nicht das Modell „erziehen“ – Anweisungen im System-Prompt reichen dafür nicht.
- **[Adaptive Cards]** Rohen Antworttext und Karten-freien Text getrennt halten (`Content` vs. `MarkdownContent`): `Content` geht in die Modell-Historie, `MarkdownContent` in die Markdown-Ansicht. Extraktion **einmal nach dem Stream** (`ApplyAdaptiveCards()`), nie in `OnContentChanged` – sonst wird pro Token der ganze Text neu geparst (O(n²)).
- **[Adaptive Cards]** `AdaptiveCards` 3.1.0 API-Eigenheiten: Enums sind **`Adaptive`-präfixiert** (`AdaptiveTextSize`, `AdaptiveTextWeight`, `AdaptiveTextColor`, `AdaptiveContainerStyle`, `AdaptiveHorizontalAlignment`) – die kurzen Namen ergeben `CS0246`. `AdaptiveRichTextBlock` hat **`Inlines`** (kein `Paragraphs`). `AdaptiveTextRun` kennt **kein `Bold`** (Fett = `Weight` → `AdaptiveTextWeight.Bolder`), **kein `Opacity`** und **kein `Strikethrough`-Ersatz**. Für `AdaptiveAction.Style` gibt es **keinen benannten Typ** → `action.Style.ToString()` gegen `"Positive"`/`"Destructive"` vergleichen. `AdaptiveCards.HostConfig` existiert nicht öffentlich.
- **[Adaptive Cards]** Binden per `ItemsControl` + `DataTemplate` und `Action="OnAdaptiveCardAction"` in derselben `x:Class`-Datei behandeln; das Paket meldet die Aktion mit `RoutedAdaptiveActionEventArgs` (`Action`, `Handled` im Namespace `AdaptiveCards.Rendering.Avalonia`), der Handler öffnet `AdaptiveOpenUrlAction` per `Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true })` und setzt `e.Handled = true`.
- **[Adaptive Cards]** `AdaptiveCardRenderer.RenderCard` nimmt **genau ein** Argument (`RenderCard(card)`, kein `(card, hostConfig)`); das Ergebnis ist `RenderedAdaptiveCard.Control`.
- **[AXAML]** **Nie einen `null`-Brush an `Foreground` zuweisen.** `Foreground = irgendeinBrush` im Objekt-Initializer setzt auch dann einen *lokalen* Wert, wenn der Brush `null` ist; das hebelt die Vererbung von `TextElement.Foreground` aus. Ergebnis: Der Text wird korrekt **vermessen** (Platz und Umbruch stimmen), aber **nicht gezeichnet** – das Control sieht leer aus. Farb-Overrides immer nur bedingt setzen (`if (brush is not null) control.Foreground = brush;`).
- **[Built-In Agents]** Agenten-Vorlagen liegen als `BuiltInAgentDefinition` (`src/Core/Agents/`) mit **Lokalisierungsschlüsseln** statt Texten in `BuiltInAgentCatalog.All` – eine neue Vorlage braucht nur eine Katalogzeile + drei Keys in `de.json`/`en.json`. Beim Anlegen wird eine **Kopie** materialisiert (`CreateFromDefinition`), nie die Definition selbst bearbeitet; das Erststart-Seeding läuft über denselben Katalog.
- **[Built-In Agents]** Picker-Bindings: ComboBox braucht `SelectedItem="{Binding …, Mode=TwoWay}"`, und der Add-Button braucht `[NotifyCanExecuteChangedFor(nameof(AddBuiltInAgentCommand))]` am `[ObservableProperty]`-Feld – ohne beides bleibt er dauerhaft deaktiviert. Lokalisierte Options-Listen (wie `LocalProviderOption`/`BuiltInAgentOption`) müssen bei `CultureChanged` per `Refresh()` neu aufgelöst werden.
- **[UI-Debugging]** Unsichtbare Controls **niemals** durch XAML-Lesen diagnostizieren: ein temporäres Headless-Projekt (`Avalonia.Headless`, gleiche Avalonia-Version wie die App) bauen, Control instanziieren und `DesiredSize` / `GetVisualChildren()` / `GetLogicalChildren()` / Textinhalte ausgeben. Ein leeres `ContentPresenter` mit `DESIRED_SIZE=y, 0` beweist einen inkompatiblen Renderer, während der Code korrekt aussieht. Ein Ausnahmefall landet sonst **nirgends**: `RenderCard` direkt aufrufen und die Exception ausgeben – die steckt oft im `InnerException` eines `TargetInvocationException`. Nach dem Diagnose-Tool das Projekt wieder löschen und `git status` prüfen – `dotnet run --project` in einer `.slnx`-Solution trägt das Projekt sonst in die Solution-Datei ein.
- **[UI-Debugging]** Eine Probe darf **nie** ihre eigene Erfolgsmeldung drucken („RENDER OK“) – solche Zeilen haben schon eine kaputte Karte als funktionierend gemeldet und eine ganze Task-Iteration gekostet. Die Probe muss auf Fakten prüfen: `Content` nicht `null`, `DesiredSize` > 0, erwartete Texte im visuellen Baum.
- **[UI-Debugging]** Für Controls, die beim Setzen einer Property rendern: Headless führt den meist per `Dispatcher.UIThread.Post` eingereihten Render-Job **nicht** aus. Nach `view.Card = card` `Dispatcher.UIThread.RunJobs()` aufrufen und dann erneut `Measure`/`Arrange` – sonst bleibt `Content` `null`, obwohl in der laufenden App alles funktioniert.
- **[NuGet-API]** Unbekannte Typ-/Member-Namen aus der **XML-Doku** des Pakets greppen (`Select-String` auf `lib\netstandard2.0\<Paket>.xml`), **nicht** per PowerShell-Reflection: `Assembly.LoadFrom` + `GetTypes()` wirft auf Multi-Target-DLLs `ReflectionTypeLoadException`.
- **[Busy-Indikator]** „Drei Punkte“-Animation rein deklarativ: drei `Ellipse`-Klassen mit phasenverschobenen `Opacity`-Keyframes (`Duration="0:0:1.2"`, `IterationCount="INFINITE"`, `Easing="SineEaseInOut"`), Sichtbarkeit an `IsBusy`. Kein Timer, kein Code-Behind, kein i18n-Key (der Indikator trägt keinen Text). `ProgressRing` aus PleasantUI hat kein `IsActive`.
- **[SemanticKernel]** `Kernel` ist teuer → lazy bauen und bei Settings-Änderung `ResetKernel()`.
- **[Plugins]** Kein `Microsoft.SemanticKernel.Plugins.Core`-Paket verwenden (experimentell/archiviert; `FileIOPlugin` dort hat **keine** Sandbox) → eigene Plugins unter `src/Core/Plugins/BuiltIn/` mit `[KernelFunction]`.
- **[Plugins]** `FileIOPlugin` ist auf `{DataDirectory}/workspace` begrenzt. `Path.Combine(root, absolutePfad)` liefert **den absoluten Pfad** statt zu werfen → Sandbox-Prüfung auf `Path.GetFullPath`-Ergebnis, `OrdinalIgnoreCase` auf Windows, `Ordinal` sonst.
- **[Plugins]** `TimeZoneInfo.FindSystemTimeZoneById` kennt Windows-IDs nur auf Windows und IANA-IDs nur auf Unix → `TryFindSystemTimeZoneById` (.NET 8+) + `TryConvertIanaIdToWindowsId`/`TryConvertWindowsIdToIanaId`; unbekannte Zone/Kultur wirft `ArgumentException` (kein stiller Fallback).
- **[Plugins]** SK-Plugins lassen sich **ohne LLM** testen: `Kernel.CreateBuilder().Build()` + `Plugins.AddFromObject(plugin, name)` + `InvokeAsync(name, function)`; nur Chat-Aufrufe brauchen einen Endpunkt.
- **[Plugins]** `SystemInfoPlugin` nutzt nur BCL (`RuntimeInformation`, `Environment`, `GC`) – **kein** WMI/`System.Management`/`PerformanceCounter` (nicht plattformfähig, Zusatzpaket). Rückgaben sind `sealed record`s aus `Core.Models`.
- **[MEF]** MEF instanziiert eine Klasse mit **mehreren `[Export]`** einmal **pro Kontrakt** → Exports vor dem Sammeln nach `GetType()` deduplizieren, sonst steht dasselbe Plugin doppelt in der Liste.
- **[MEF]** Kontraktidentität ist der **vollständige Typname des Kontrakts**: ein Plugin, das nur `IAgentWorkspacePlugin` exportiert, ist über `GetExports<IAgentPlugin>()` **nicht** erreichbar. Fähigkeiten deshalb per `is`/`OfType<T>` auf der Instanz prüfen, nie über den Kontrakt.
- **[MEF]** Im `PluginLoadContext` (Basis von `AssemblyLoadContext`) muss `ArgumentException.ThrowIfNullOrWhiteSpace` in der statischen Hilfsmethode für den Namen stehen: `base(CreateName(dir))` läuft **vor** dem Konstruktor-Rumpf, ein Guard dort greift zu spät.
- **[MEF]** NuGet-Abhängigkeiten eines Plugin-Pakets werden **nicht** mit restauriert (`IPluginPackageManager` kopiert nur das `.nupkg`-ZIP) → Plugins müssen self-contained sein oder ausschließlich Host-geteilte Assemblies (`HostSharedAssemblies`) nutzen.
- **[MEF]** Host-Services, die ein Plugin per `[Import]` erwartet, müssen **vor** `Compose` im Container liegen – der `CompositionContainer` wird pro Plugin neu aufgebaut und nicht geteilt.
- **[MEF]** `ComposedPlugin` **muss** in einer Sammlung (z. B. `DynamicPluginLoader._compositions`) gehalten werden: der Zustand für die UI (`LoadedNuGetPlugin`) enthält weder Container noch ALC. Ohne die zweite Referenz sammelt der GC das collectible ALC ein und die MEF-Instanzen sind tot.
- **[PluginLoader]** Die Plugin-Namen für den Kernel müssen eindeutig sein: zwei Plugins mit gleicher `Id` aus verschiedenen Paketen überschreiben sich in `Kernel.Plugins`. `CreatePluginName` hängt `_2`, `_3` … an (Mengen-Tracking per `HashSet(OrdinalIgnoreCase)`), und `[KernelFunction]`-Namen erlauben nur Buchstaben/Ziffern/`_` → alles andere ersetzen.
- **[PluginLoader]** `KernelPluginFactory.CreateFromObject` wirft **`ArgumentException`**, nicht `KernelException`, wenn die Instanz keine `[KernelFunction]`-Methoden hat. Beim Fangen beider Fälle `catch (Exception e) when (e is KernelException or ArgumentException)` verwenden.
- **[PluginLoader]** Fehlende Kernel-Funktionen **pro Contributor** überspringen (reines UI-Plugin bleibt ladbar), aber **im ganzen Paket** als `InvalidOperationException` behandeln – sonst bliebe `FunctionNames` leer und der Nutzer sieht ein „geladenes“ Plugin ohne Fähigkeiten.
- **[PluginLoader]** `LoadAsync`-Fehler nach `Compose` **müssen** `composition.Dispose()` auslösen (`try/catch` um alles nach dem Komponieren) – sonst bleibt das ALC geladen und die Plugin-DLLs sind dauerhaft gesperrt.
- **[PluginLoader]** `KernelPluginCollection` hat **kein** `Remove(string)` – nur `Remove(KernelPlugin)` und `TryGetPlugin(name, out plugin)`. Abmelden also per `if (kernel.Plugins.TryGetPlugin(name, out var existing)) kernel.Plugins.Remove(existing);`. `AddFromObject` mit einem **bereits vergebenen Namen wirft** `ArgumentException` → `RegisterPlugin` muss vorher `RemoveKernelPlugin` aufrufen, sonst scheitert jedes Neuladen nach dem Entladen.
- **[PluginLoader]** Zum Entladen reicht **ein** gemerkter Kernel-Name nicht: ein Paket kann mehrere `IAgentPlugin`-Exports haben. `LoadedNuGetPlugin.PluginNames` hält deshalb **alle** Namen (`PluginName` ist nur noch die berechnete Anzeige = erster Eintrag), `UiPluginIds` hält die `IUiPlugin.Id`s – `IPluginUiRegistry.Unregister` schlüsselt auf der **Plugin-Id**, nicht auf der Paket-Id.
- **[PluginLoader]** `UnloadAsync` löscht **keine** Dateien (Deaktivieren), `UninstallAsync` entlädt **zuerst** und löscht dann über `GetInstalledPackages()` **jede** installierte Version – `IPluginPackageManager.UninstallAsync` kennt nur `(id, version)`. Löschen vor dem Entladen scheitert unter Windows, weil der ALC die DLLs sperrt.
- **[PluginLoader]** `composition.Dispose()` **außerhalb** von `lock (_sync)` – Container-/ALC-Abbau darf keinen parallelen Ladevorgang blockieren (gleiche Regel wie in `DisposeAsync`). `UnloadAsync` bleibt absichtlich nicht-`async` (`Task.FromResult`) → vermeidet CS1998.
- **[PluginLoader]** `PluginCompositionService` wirft `DirectoryNotFoundException`, wenn `InstallDirectory` fehlt → Test-Fakes für den Loader brauchen ein existierendes Verzeichnis (z. B. `AppContext.BaseDirectory`), sonst scheitert die echte Komposition.
- **[PluginLoader]** Die DI-Registrierung von `INuGetPluginLoader` braucht `IAppSettingsService`, `IPluginPackageManager`, `IPluginCompositionService`, `ISemanticKernelService` und `ILogger<DynamicPluginLoader>` → als Factory registrieren (nicht als Typ), sonst würde ein Host ohne Logging-Registrierung beim Auflösen werfen.
- **[Scraper]** HTML-Reduktion **ohne** Paket (kein AngleSharp/HtmlAgilityPack): `[GeneratedRegex]` in `internal static partial class`. Reihenfolge ist entscheidend: Kommentare/`head`/`script`/`style` verwerfen → Queltext-Whitespace `[ \t\r\n\f\v\u00A0]+` → `" "` → **dann** Block-Tags → `"\n"` → übrige Tags → `" "` → `HtmlDecode` → normalisieren. Andere Reihenfolge zerlegt Sätze oder frisst aus `&lt;` entstandene Pseudo-Tags.
- **[Scraper]** `WhitespaceRegex().Replace(...)` muss **vor** dem Block-Tag-Replace laufen — sonst werden Quelltext-Umbrüche zu echten Zeilenumbrüchen im Fließtext.
- **[Scraper]** Ein-Zeilen-Felder (`title`, `meta description`) mit `keepLineBreaks: false` normalisieren; Fließtext mit `true`.
- **[Scraper]** Attribut-Parsing über eine Regex mit **drei** Alternativen auf derselben benannten Gruppe `value` (doppelte/einfache Anführungszeichen/unbeschränkt) — `name` steht nicht immer vor `content`.
- **[Scraper]** Relative Links gegen `response.RequestMessage?.RequestUri` auflösen (finale URL nach Redirects), nicht gegen die angefragte; Fragmente via `GetLeftPart(UriPartial.Query)` entfernen, Duplikate per `HashSet(OrdinalIgnoreCase)`.
- **[UTCP]** `UtcpBridgePlugin.FromPlugins` muss in `BuiltInPlugins.Create` **zuletzt** laufen – die Bridge wrappt die bereits erzeugten Plugins; sie nach vorne zu ziehen lässt sie leer starten.
- **[UTCP]** `JsonNode` darf nur **einen** Parent haben → jedes Tool im Manifest mit `DeepClone()` einhängen, sonst wirft der **zweite** `tools/list`-Aufruf eine `InvalidOperationException`.
- **[UTCP]** `JsonElement`-Werte leben nur innerhalb des `using (JsonDocument)` → Argumente mit `.Clone()` ablösen und die Antwort noch im `using`-Block serialisieren.
- **[UTCP]** Notifications = fehlendes `id` → niemals eine Antwort erzeugen (auch nicht im Batch). Ein **leerer** Batch (`[]`) ist laut Spezifikation ungültig und liefert `-32600`.
- **[UTCP]** An der Protokollgrenze ist `catch (Exception)` **beabsichtigt** (JSON-RPC verlangt ein Fehlerobjekt statt einer fliegenden Exception) → `ArgumentException` → `-32602`, alles andere → `-32000`; `OperationCanceledException` wird durchgereicht.
- **[UTCP]** `MapJsonSchemaType` muss `string` **vor** `IEnumerable` prüfen – `string` implementiert `IEnumerable<char>` und würde sonst als `array` gemappt.
- **[UTCP]** Argument-Schema kommt aus `KernelFunctionMetadata.Parameters`; `CancellationToken`-Parameter überspringen und `required` nur setzen, wenn es nicht leer ist.
- **[UTCP]** `result.GetValue<object>()` liefert bei `null`-Rückgabe `null` → auf `string.Empty` normalisieren, sonst enthält der Content-Envelope `text: null`.
- **[UTCP]** Werkzeug-Namen sind `{PluginName}.{FunctionName}`; ein Kurzname ohne Punkt wird nur bei **eindeutigem** Treffer aufgelöst (`Take(2)`-Trick statt `SingleOrDefault`).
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
- **[PleasantUI]** Theme-Aktivierung: `PleasantTheme(IServiceProvider serviceProvider = null)` → `<pui:PleasantTheme />` funktioniert direkt in `App.axaml`, `null` ist zulässig. `FluentTheme` **entfernen** (PleasantUI ist ein vollständiges Theme). `PleasantUIToolKit` (`ResourceDictionary`) wird als `MergedDictionaries`-Eintrag in `Application.Resources` gemerged – Quell-URI `avares://PleasantUI.ToolKit/PleasantUIToolKit.axaml` (so macht es die PleasantUI-Sample-App). Aktuell **nicht** gemerged, weil noch kein ToolKit-Control im Einsatz ist; ohne den Eintrag bleiben ToolKit-Controls ungestylt → **vor** dem ersten ToolKit-Control wieder aufnehmen und `xmlns:puikit="using:PleasantUI.ToolKit"` ergänzen.
- **[PleasantUI]** Icon-Typ heißt `PleasantUI.MaterialIcons` (Klasse `MaterialIcons` im Namespace `PleasantUI`) → Alias `using Icons = PleasantUI.MaterialIcons;`. `PleasantUI.MaterialIcons.MaterialIcons` gibt es nicht (`CS0426`). ~7450 statische `Geometry`-Felder, keine XAML-Ressourcen → nur `x:Static` oder C#.
- **[PleasantUI]** Icons in XAML immer als `PathIcon` (erbt `Foreground`, bekommt Theme-Hover/Selection) – **nie** Glyph-Strings mit `SymbolThemeFontFamily` und nie eigene `Fill`-Literale.
- **[PleasantUI]** Fenster-Root ist `PleasantUI.Controls.PleasantWindow` (`: PleasantWindowBase : Window`) – liefert Titelleiste, Caption-Buttons, `TitleContent`, `Subtitle`, `SplashScreen`, `SnackbarQueueManager`, `ModalWindows`. Ein `PleasantTitleBar`-Control existiert **nicht**; nicht selbst nachbauen.
- **[PleasantUI]** Navigation: `NavigationView` (`: TreeView`) + `NavigationViewItem` (`: TreeViewItem`) statt `SplitView` + `ListBox`.
  - Im Pane steht das **`Header`** (`: TreeViewItem`), **nicht** `Title`: das ControlTheme bindet `ContentPresenter.Content` an `Header`; `Header` ist auch der Tooltip bei geschlossener Pane. `Title` (object) ist die Überschrift des Inhaltsbereichs. **Beides setzen** – nur `Title` gesetzt ⇒ Icons im Pane ohne Beschriftung.
  - `NavigationViewItem` nutzt **`IsOpen`**, nicht `IsExpanded`. Das Item-Style bindet `IsOpen` an `$parent[NavigationView].IsOpen`; die Label-Breite animiert auf `ExternalLength` (`OpenPaneLength` − `CompactPaneLength`, max. Höhe 40 mit `ClipToBounds`).
  - Template im PleasantUI-Source: `src/PleasantUI/Styling/ControlThemes/PleasantControls/NavigationViewItem.axaml` (Styles liegen **nicht** unter `Styles/`; XML-Docs der DLL dokumentieren `Title`/`Header` nicht → bei Property-Zweifeln das ControlTheme lesen).
  - `NavigationView` selektiert in `OnLoaded` automatisch das **erste** Item → Item-Reihenfolge bestimmt die Startseite, keine Vorauswahl im ViewModel nötig.
  - `SelectedContent` hat keinen öffentlichen Setter; das Control setzt es aus `item.Content`. Eigene `Content`-Bindings werden überschrieben → Seiten als Properties am ViewModel exponieren und das View im `NavigationViewItem.Content` mit `DataContext="{Binding ...}"` anbinden.
  - `NavigationView` bringt **kein Padding** für den Content → Views brauchen eigenes `Margin`/`Padding`.
  - `BindWindowSettings="True"` koppelt Pane-Breite/-Zustand an die Fenstergröße; `AlwaysOpen`/`IsOpen` steuern die Pane direkt.
- **[PleasantUI]** Theming: `PleasantSettings.Theme` kennt nur `System`/`Custom`/`VGUI` → **explizite Hell/Dunkel-Wahl** über `Application.Current.RequestedThemeVariant` (Avalonia-Ebene), nicht über PleasantSettings.
- **[PleasantUI]** Akzentfarbe: `PleasantSettings.Current.NumericalAccentColor` (uint, **ARGB**) + `PreferUserAccentColor` (`false` = eigene Farbe, `true` = Plattformakzent). Setzen wirkt sofort auf die Ressourcen-Dictionaries; PleasantUI persistiert selbst. `NumericalAccentColor` nicht mit `Color.ToUInt32()` befüllen (liefert BGRA → Rot/Blau vertauscht) – eigene Pack-Hilfe nutzen.
- **[Avalonia]** Systemakzent: `Application.Current.PlatformSettings.GetColorValues().AccentColor1`; kann plattformabhängig fehlen (`A == 0`) → Fallback-Farbe nötig.
- **[AXAML]** `ComboBox.ItemTemplate` braucht `x:DataType` (kompilierte Bindings), sonst Compile-Fehler im Template.
- **[AXAML]** `ComboBox` hat in Avalonia 12 **`PlaceholderText`** (kein `Watermark` – das ist ein `[Obsolete]`-Alias).
- **[MVVM]** `ComboBox` setzt `SelectedItem` beim Leeren auf `null` → `partial void OnXxxChanged` muss `null` abfangen, bevor gespeichert wird.
- **[MVVM]** Preset-Auswahl (Vorlage belegt Felder vor): beim Anwenden das gewählte Objekt in einem Feld `_appliedTemplate` merken und in `OnSelectedTemplateChanged` per `ReferenceEquals` abbrechen, wenn das ViewModel die Auswahl selbst neu zuweist – sonst überschreibt ein `CultureChanged` die Nutzereingaben. Neu anwenden nur, solange die Felder noch exakt die Preset-Werte enthalten (`MatchesAppliedTemplate`).
- **[PleasantUI]** `ContentDialog` hat **kein** `Title` und **keine** Button-Properties → Überschrift in `Content` legen, Buttons in `BottomPanelContent`; Ergebnis mit `ShowAsync<T>()` + `CloseAsync(object)` abholen. `PleasantSnackbar.Show(...)` ist **static** (kein Control instanziieren), `NotificationType` kommt aus `Avalonia.Controls.Notifications`.
- **[Avalonia 12]** `IClipboard` hat **kein** `GetTextAsync` mehr (nur `SetDataAsync`/`TryGetDataAsync`/`ClearAsync`/`FlushAsync`) → Text über `ClipboardExtensions.TryGetTextAsync(this IClipboard)` (Namespace `Avalonia.Input.Platform`), `SetTextAsync` analog. Rückgabe `string?`.
- **[Avalonia]** Clipboard gibt es nur am Fenster: `desktop.MainWindow?.Clipboard`; vor dem Anzeigen ist sie `null` → Lesevorgang in `OnLoaded` der View anstoßen, nicht im Konstruktor. Für Core/Test ohne UI: `NullClipboardReader` per `TryAddSingleton<IClipboardReader, …>()`, App überschreibt die Registrierung.
- **[Prompt]** Laufzeit-Platzhalter (`{{current_date}}` etc.) synchron auflösen und den asynchronen Teil (Clipboard) in `RefreshAsync` **cachen** – nur so bleibt eine Live-Vorschau ohne `async`-Binding möglich. Unbekannte Tokens stehen lassen, sonst zerstört man Platzhalter aus Prompt-Templates.
- **[C#]** `{{` in einem interpolierten String ist ein Escape für `{` → `$"{{topic}}"` ergibt `{topic}`. Beim Testen von Platzhalter-Texten (z. B. `{{user_name}}`) Erwartungen per Konkatenation bauen.
- **[Persistenz]** JSON-Dateien immer über `.tmp` + `File.Move(tmp, path, overwrite: true)` schreiben – ein Absturz mitten im Schreiben darf die vorhandene Datei nicht zerstören.
- **[Persistenz]** Autosave braucht eine **No-Op-Unterdrückung**: serialisiertes JSON mit dem zuletzt geschriebenen String vergleichen und bei Gleichheit nicht schreiben, sonst erzeugt jede Tasteneingabe Schreiblast. Test dafür ohne `Task.Delay`: `File.SetLastWriteTimeUtc` auf ein Fixdatum setzen und prüfen, dass es unverändert bleibt.
- **[Persistenz]** Laden/Seeding in ein `_isLoading`-Flag kapseln: `ObservableCollection.Clear()`/`Add` lösen sonst sofort einen Speichervorgang aus, der die gerade gelesene Datei überschreibt.
- **[Persistenz]** Autosave an `CollectionChanged` **und** `PropertyChanged` der Elemente hängen (Abo/Abmelden beim Hinzufügen/Entfernen). Bei `Clear()` ist `e.OldItems` `null` (`Reset`) – dort nie `e.OldItems!` dereferenzieren.
- **[Persistenz]** JSON-Dokumente versioniert in einem Umschlag (`{ "version": 1, "agents": [ … ] }`) speichern statt als nackte Liste; beim Lesen `null`/fehlende Felder normalisieren (leere Strings, leere Listen, neue `Id`), damit die UI nicht verteidigen muss. `JsonSerializerOptions` einmal statisch halten: camelCase, `WriteIndented`, `WhenWritingNull`, `PropertyNameCaseInsensitive`.
- **[Persistenz]** Lesen ist fehlertolerant (`IOException`/`JsonException`/`UnauthorizedAccessException` → leere Liste + Log); eine kaputte Datei darf den App-Start nicht verhindern.
- **[Persistenz]** `AppSettings.DataDirectory` ist die einzige Quelle für den Datenpfad; leer → `AppSettingsService.DefaultDataDirectory` als Fallback verwenden.
- **[Seeding]** Beispieldaten nur anlegen, wenn Liste leer **und** Datei nicht vorhanden (`StoreExists == false`) – sonst kehrt ein gelöschter Eintrag nach jedem Neustart zurück.
- **[Avalonia 12]** Es gibt in `Avalonia.Themes.Fluent` 12.1.5 **keine** verifizierbare Fehler-Pinsel-Ressource (kein `*Error*Brush`) → Fehlertexte fett/umbrechend ohne eigenes `Foreground` gestalten statt eine Resource zu erfinden.
- **[IO]** Datei-Dialoge nie im ViewModel: `IFilePickerService` im Core deklarieren (ohne Avalonia-Typen), `NullFilePickerService` als headless-Fallback per `TryAddSingleton` registrieren und in der App durch eine Implementierung über `desktop.MainWindow?.StorageProvider` ersetzen. Dateiendungen/Suchmuster als Konstanten **auf dem Interface** ablegen, damit die App-Schicht keinen Verweis auf `Core.Services` braucht.
- **[IO]** Endung → Format: ein `Import(path)` mit `Path.GetExtension`-Weiche (`.json` = Einzelkarte, `.zip` = Paket) ist besser als zwei Methoden, weil die UI das Format dann nicht kennen muss. Beim Öffnen-Dialog **beide** Muster angeben, sonst sind Pakete unsichtbar.
- **[IO]** ZIP ohne Zusatzpaket: `System.IO.Compression.ZipArchive` liegt in der BCL. Beim Lesen `GetEntry(name) ?? Fallback` – ein optionales Manifest darf den Import nicht scheitern lassen; fehlt die Agentendatei selbst, `InvalidDataException`.
- **[MVVM]** `init`-only Properties am Item-ViewModel (z. B. `Id`) lassen sich nach `FromModel` nicht mehr ändern → Kollisionen am **Model** auflösen, bevor projiziert wird.
- **[MVVM]** Massen-Import: `_isLoading` setzen, alle Elemente einfügen, **einmal** persistieren. Ein `CollectionChanged`-Abo pro Element würde N Schreibvorgänge auslösen.
- **[i18n]** Auch der Dateinamens-Vorschlag im Speichern-Dialog muss lokalisiert sein (Fallback-Name als Key), sonst steht ein sichtbarer String als Literal im Code.
- **[SK 1.82]** Agent-Overrides **pro Anfrage** statt pro Kernel: `SendAsync`/`StreamAsync` nehmen ein optionales `AgentConfig?` und setzen `OpenAIPromptExecutionSettings.ModelId`, `MaxTokens`, `Temperature`. Ein Kernel-Neuaufbau pro Agentenwechsel würde die Werkzeugregistrierung jedes Mal wiederholen – `ModelId` macht das überflüssig.
- **[SK 1.82]** Werkzeug-Auswahl pro Anfrage: `FunctionChoiceBehavior.Auto(IEnumerable<KernelFunction> functions, autoInvoke: true)`. `KernelPlugin` ist über seinen Enumerator selbst eine `IEnumerable<KernelFunction>` → `functions.AddRange(plugin)` je aktiviertem Plugin. **Fallback beachten:** ohne Agent *oder* ohne aktivierte Plugins `Auto(autoInvoke: true)` verwenden, sonst bekommt ein Agent ohne Plugin-Auswahl stillschweigend keine Werkzeuge.
- **[SK/Core]** Agent-System-Prompt nur **voranstellen**, wenn der Verlauf noch keine `AuthorRole.System`-Nachricht enthält – ein explizit mitgegebener System-Prompt hat Vorrang vor dem Agenten-Default.
- **[Store]** Änderungs-Ereignis statt Polling: `IAgentConfigStore.AgentsChanged` (Typ `EventHandler`) wird **nach** erfolgreichem Schreiben ausgelöst; Listen-Konsumenten abonnieren es im Konstruktor und halten den Handler in einem `readonly`-Feld (sonst GC). Beim Neuladen die Auswahl über die `Id` beibehalten und das Nachziehen mit einem `_isReloading`-Flag von der Statusmeldung ausnehmen.
- **[Test]** `GC.GetTotalMemory(false)` kann **0** zurückgeben, solange der Heap leer ist → Tests, die `ManagedHeapBytes > 0` prüfen, müssen vorher allokieren und das Objekt mit `GC.KeepAlive` am Leben halten (sonst sporadisch rot im vollen Testlauf).
- **[Plugins]** `PluginPermission` ist ein **Einwilligungsmodell, keine Sandbox**: Plugins laufen im App-Prozess. Wer echte Isolation braucht, braucht einen eigenen Prozess – nicht in die XML-Doku „Sandbox“ schreiben.
- **[Plugins]** Consent-Gate **zwischen** `Compose` und der Registrierung (Kernel/UI) platzieren. Bei Ablehnung `composition.Dispose()` **vor** dem `throw` – sonst bleibt ein `AssemblyLoadContext` samt Writern im Speicher und `Unload` findet ihn nie wieder.
- **[Plugins]** Rechte-Aggregation fail-safe: wirft ein `IPluginPermissions`-Beitrag, gilt `PluginPermission.All` (mehr anzeigen ist besser als zu wenig).
- **[Flags/JSON]** `Enum.IsDefined` akzeptiert **keine** kombinierten Flags-Werte (`"FileSystem, Network"`) → Bits prüfen: `(parsed & ~PluginPermission.All) == PluginPermission.None`. Ungültiges parst zu `None`, nie zu einer Freigabe.
- **[Settings]** `Dictionary<string,X>` in `AppSettings`: `OrdinalIgnoreCase` geht bei System.Text.Json verloren → IDs selbst normalisieren (klein, getrimmt) und Strings als Flag-Namen (`permissions.ToString()`) speichern.
- **[Plugins]** Rechte eines **nicht** geladenen Pakets ermitteln: installieren → komponieren → lesen → `finally { composition.Dispose(); }`. Ist das Paket schon aktiv, die aktive Komposition melden statt neu zu laden.
- **[AXAML/i18n]** `{loc:Localize Key}` funktioniert **auch in `DataTemplate`**: die Extension liefert ein `Binding` auf `LocalizedText.Value`, das bei `CultureChanged` neu feuert – kein Code-Behind nötig. Beim Sprachwechsel trotzdem die berechneten Strings (`RequiredText`, `StatusText`, `CountText`) im ViewModel benachrichtigen, sonst bleiben formatierte Texte stehen.
- **[MVVM]** `[RelayCommand]` mit `CanExecute` und `IsVisible`-Bindings doppelt absichern: `NotifyCanExecuteChanged` **und** `PropertyChanged` für das `CanXxx`-Flag, sonst verschwindet ein Button nicht, wenn er unzulässig wird.
- **[Marketplace]** Suche = **latest wins**: das neue `CancellationTokenSource` per `Interlocked.Exchange` tauschen und das vorherige `Cancel()`en – aber **nicht** `Dispose()`en, sonst kann der noch laufende `await` auf einem entsorgten Token/Callback laufen. `IsBusy` im `finally` nur zurücksetzen, wenn `ReferenceEquals(Volatile.Read(ref _searchCancellation), cancellation)` gilt; sonst löscht eine überholte Suche die Anzeige der aktuellen.
- **[Marketplace]** **Kein Netzwerkaufruf im ViewModel-Konstruktor**: der Start bleibt offline, die Seite zeigt eine Einladung zur Suche. Eine leer abgeschickte Suche ist gültig und sucht die Ökosystem-Marker (`semantickernel`, `agentic-framework`), Seitengröße 25.
- **[Marketplace]** **Ökosystem-Filter gehört in den Loader**, nicht ins ViewModel: `DynamicPluginLoader.SearchAsync` gibt ausschließlich Pakete zurück, die `PluginPackageRelevance.IsRelevant` akzeptiert (Tag/Id enthält `semantickernel` oder `agenticframework`, Beschreibung enthält `semantickernel`). Vergleich läuft über `Normalize` (nur ASCII-Buchstaben/-Ziffern, klein) – damit sind `semantic-kernel`, `SemanticKernel` und `semantic_kernel` gleich. `sk` ist **kein** Marker.
- **[Marketplace]** Der Filter verwirft Treffer, deshalb **nachblättern**: `CollectMatchesAsync` liest bis zu 4 Seiten à `Math.Max(take, 20)` je Suchbegriff, dedupliziert per `HashSet<string>(OrdinalIgnoreCase)` auf der Paket-Id und bricht bei `take` oder einer leeren Seite ab. Ohne das ist die Trefferliste fast leer.
- **[Marketplace]** `IPackageSearchMetadata.Tags` existiert in `NuGet.Protocol` 7.9.0 (leerzeichengetrennter String), steht aber **nicht** in der XML-Doku – nicht danach suchen, einfach benutzen. Auf Leerzeichen, Komma **und** Semikolon trennen (`SplitTags`).
- **[Marketplace]** Enter in der Suche = `<TextBox.KeyBindings><KeyBinding Gesture="Enter" Command="{Binding SearchCommand}" /></TextBox.KeyBindings>` (funktioniert mit kompilierten Bindings, gleiches Muster wie `ChatView`).
- **[MVVM]** Drei Zustände brauchen **drei** Flags: `ShowEmptyState` (noch nie gesucht), `ShowNoResults` (`HasSearched && !HasResults`) und `HasResults`. Mit nur `!HasResults` steht nach einer erfolglosen Suche weiter „Suchbegriff eingeben“. Beide Flags zusätzlich um `!HasError` einschränken, damit kein Hinweis neben der Fehlermeldung erscheint, und sie in `OnHasSearchedChanged`/`OnErrorTextChanged`/`CollectionChanged` benachrichtigen.
- **[AXAML]** `{Binding !HasResults}` (Negation) ist in Avalonia-Bindings gültig – ein `IsVisible` auf ein „nicht“-Flag braucht kein Konverter-Control.
- **[PleasantUI]** Pinselnamen nicht raten: `PleasantSystem*Brush` ist **nicht** verifiziert (im Repo gibt es keine `DynamicResource`-Pinsel-Referenz). Fehlertexte fett/umbrechend ohne `Foreground`, Badges mit einem Hex-Literal als `Background` (`#33808080`) gestalten – ein falscher Ressourcenname fällt erst zur Laufzeit auf, der Build bleibt grün.
- **[Aktivierung]** `INuGetPluginLoader.LoadAsync(id, version)` **installiert und aktiviert** in einem Schritt (`IPluginPackageManager.InstallAsync` → `Compose` → Rechte-Gate → Kernel/UI-Registrierung). Für „ein Klick installieren“ genügt dieser Aufruf; `GetRequiredPermissionsAsync` vorher bedeutet ein zweites Komponieren.
- **[Consent]** Es gibt **keinen Dialog-Service** in der App. Einwilligungen deshalb inline im betroffenen Eintrag rendern (Text + „Freigeben und installieren“/„Abbrechen“), Freigabe via `IPluginPermissionService.Grant(id, required)` und danach `LoadAsync` erneut – das Paket ist dann bereits entpackt.
- **[Consent]** `PluginPermissionDeniedException` (Eigenschaften `Required`/`Granted`/`Missing`) erbt von `InvalidOperationException` → der spezifische `catch` muss **vor** `catch (Exception)` stehen, sonst wird die Einwilligung zum Fehlertext.
- **[Plugins]** Ein Treffer-ViewModel darf `IsInstalling`/`IsActive` als normale Properties mit einem `RefreshInstallState()`-Helfer führen (statt `[ObservableProperty]`), damit Label, `CanExecute`-Flags und Sichtbarkeiten in einem Zug benachrichtigt werden; `IsActive` initial aus `INuGetPluginLoader.LoadedPlugins` (case-insensitive auf `PackageId`) lesen.
- **[Aktivierung]** `LoadedPluginsChanged` **nur einmal** in der Seiten-VM abonnieren, nie pro Eintrag: die Liste wird bei jedem Wechsel neu aufgebaut, per-Item-Handler bleiben sonst als Leak zurück. Die Seite ruft `RefreshState()` auf allen Einträgen; der Eintrag liest `IsActive` frisch aus `LoadedPlugins`.
- **[Plugins]** Deinstallation braucht eine Bestätigung, aber es gibt keinen Dialog-Service → Inline-Zustand im Eintrag (`ShowUninstallConfirm`) mit „Entfernen“/„Abbrechen“, und `IsVisible="{Binding !ShowUninstallConfirm}"` auf dem Auslöser-Button, damit er nicht doppelt erscheint.
- **[Plugins]** Aktionen zur Laufzeit sperren: ein `IsBusy`-Flag, aus dem `CanToggle`/`CanUninstall` abgeleitet werden, plus `NotifyCanExecuteChanged()` nach **jedem** Lauf (auch im `catch`) – sonst bleibt der Button nach einem Fehler dauerhaft deaktiviert.
- **[LLM-Check]** Erreichbarkeit mit `GET {endpoint}/models` prüfen, **nicht** mit `ISemanticKernelService.TestConnectionAsync` (das schickt einen echten Chat-Ping und kostet Tokens/Modell-Ladezeit). `LlmConnectionProbe` läuft mit 6 s Deadline und `HttpCompletionOption.ResponseHeadersRead`.
- **[LLM-Check]** Die Prüfung darf **nicht** im ViewModel-Konstruktor laufen: Start in `App.OnFrameworkInitializationCompleted` (`_ = …RefreshAsync();`, ohne auf das Ergebnis zu warten) und Verteilung über `ILlmAvailabilityService.AvailabilityChanged`. Der Chat-ViewModel abonniert mit einem Feld-Handler (wie beim Lokalisierungs-Handler).
- **[LLM-Check]** `IsAvailable` ist `true`, solange **kein** Ergebnis vorliegt – ein unbekannter Zustand darf das Chat-Fenster nicht sperren. Gesperrt wird nur bei einem fehlgeschlagenen Ergebnis.
- **[LLM-Check]** `IsChecking` **vor** dem Auslösen von `AvailabilityChanged` zurücksetzen: Subscriber rufen dort `NotifyCanExecuteChanged()` auf, und ein noch gesetztes Flag würde den Wiederholen-Button dauerhaft deaktivieren. Parallele Prüfungen (Start + Wiederholen) per `SemaphoreSlim` serialisieren.
- **[LLM-Check]** `LlmConnectionResult` trägt den geprüften `Endpoint` selbst – so kann die Fehlermeldung die Adresse nennen, ohne dass das ViewModel zusätzlich `IAppSettingsService` bekommt. `src/App` hat explizite Usings: `LlmConnectionFailureKind` kommt aus `AvaloniaAgentWorkspace.Core.Models`.
- **[Markdown]** Markdig statt Handparser: Im Namespace `AvaloniaAgentWorkspace.Core.Markdown` löst `Markdown.Parse` auf den **Namespace** auf → immer `Markdig.Markdown.Parse(...)` schreiben. Der Autolink-Typ heißt `AutolinkInline` (kleines `l`).
- **[Markdown]** ColorCodes `ScopeName`-Member sind `static readonly`-Felder, keine `const` → taugen nicht als `case`-Muster; Mapping über ein `Dictionary<string, SyntaxTokenKind>` mit Indexer-Initialisierung.
- **[Markdown]** `TextBlock.Inlines`/`Span.Inlines` sind nullable (`InlineCollection?`) → Helfer mit nullable Parameter + Null-Guard, sonst CS8604/CS8602. Und: ein `Control`-Rückgabetyp verhindert `TextAlignment`/`FontWeight` am Ergebnis, deshalb liefert der Textblock-Builder `SelectableTextBlock`.
- **[Markdown]** Rendering liegt in `src/App/Controls/MarkdownView.cs` (Code-only `ContentControl`, kein XAML): Token-Farben sind Mid-Tone-Hex-Literale, weil im Projekt **keine** Theme-Brush-Keys verifiziert sind; Codeblöcke bleiben ohne Hintergrund (nur 1px-Rahmen), damit sie in Hell und Dunkel lesbar sind.
- **[GitVersion]** `next-version` ist in **6.8.2 defekt**: jeder Wert (`0.1.0`, `'1.2.3'`) bricht den Build mit `Failed to parse <wert> into a Semantic Version` (Strict-Format) → `MSB3073` beim Aufruf von `gitversion.dll`. Schlüssel weglassen und die Basisversion über **Tags** steuern.
- **[GitVersion]** Fehlerbild: GitVersion schreibt `INFO`/`WARN`-Zeilen mitten in die Build-Ausgabe, ein Konfigurationsfehler erscheint als `MSB3073` („Der Befehl … wurde mit dem Code 1 beendet"), nicht als Compilerfehler. Die Variablen stehen danach in `obj/gitversion.json`.
- **[GitVersion]** Ohne Tag ist `VersionSourceSemVer` = `0.0.0` und `VersionSourceIncrement` = `None` → Conventional-Commit-Inkremente bleiben folgenlos, bis der erste Tag existiert. In CI `actions/checkout` mit `fetch-depth: 0` (flacher Klon = keine Commits/Tags = falsche Version).
- **[Build]** Verwaister `testhost`-Prozess hält `…Tests.dll` → `MSB3026/MSB3027` (Retry-Warnungen, Build „erfolgreich" mit 1 Warnung). Vor dem Prüfen eines warnungsfreien Builds `Get-Process testhost | Stop-Process -Force`.

- **[CI]** `$PSScriptRoot` ist in PowerShell-Parameter-Defaults **leer** (PS 5.1) → Repo-Pfad nach dem `param`-Block auflösen, nicht als Default.
- **[CI]** `$error` ist in PowerShell eine schreibgeschützte automatische Variable → nie als Schleifenvariable verwenden.
- **[CI]** Beim Scannen nach Lokalisierungs-Keys `["…"]` **nicht** pauschal matchen: das trifft auch fremde Dictionaries (Sprach-Alias `"vb.net"` im `SyntaxHighlighter`) → Muster auf `_localization["Key"]` einschränken.
- **[CI]** `ConvertFrom-Json` verwirft doppelte Schlüssel still → Duplikate im Katalog nur per Regex auf dem Rohtext erkennen.
- **[CI]** GitHub Actions braucht `fetch-depth: 0`, sonst liefert GitVersion `VersionSourceSemVer=0.0.0`.

- **[Velopack]** `VelopackApp.Build().Run()` muss die **erste** Anweisung in `Program.Main` sein (vor `AppBuilder`/DI). Fehlt sie, meldet `vpk pack` die App als nicht Velopack-fähig und die Installer-Hooks (`--veloapp-install`) laufen ins Leere.
- **[Velopack]** `vpk pack` ohne `--runtime` warnt „defaulting to x86“ und baut dann ein 32-Bit-Paket, obwohl `win-x64` publiziert wurde → `--runtime` immer explizit setzen (macht `tools/Pack-Release.ps1`).
- **[Velopack]** Die Paketversion muss ein gültiges SemVer sein und **aus dem Build** kommen (`src/App/obj/gitversion.json` → `FullSemVer`); ohne vorherigen `dotnet build` existiert die Datei nicht.
- **[Velopack]** `--packId`/`--channel` im Skript und `UpdateFeedSettings.PackId`/`Channel` in Core sind **gekoppelt**; eine einseitige Änderung führt zu einem Update-Check gegen einen nicht existierenden Feed.
- **[Velopack]** Laufzeit ~1 Minute pro Paket (270 Dateien im self-contained Publish) und ohne Signing-Parameter warnt jeder Lauf – erwartet, bis Task 7.6 Signing ergänzt.

- **[Provider]** Endpoint/Modell/Key liegen **nicht** mehr in `AppSettings.LlmEndpoint` & Co., sondern in `ProviderProfiles`; die alten Felder sind nur noch Migrations-Eingang und werden von `EnsureProviderProfiles()` ausgelesen und auf `null` gesetzt. Code und Tests immer über `IModelProviderCatalog.ActiveProfile` bzw. `settings.ResolveActiveProvider()` anbinden.
- **[Provider]** `SemanticKernelService` cached den Kernel per `ModelProviderProfile.Fingerprint` (Kind, Endpoint, Modell, Key, Header). Wer ein Profil ändert, muss nichts benachrichtigen – aber ein **Test**, der einen neuen Endpoint erwartet, braucht davor ein geändertes Profil, sonst greift der Cache.
- **[Provider]** Der OpenAI-Connector hat keinen Header-Hook: Provider-Header (`HTTP-Referer`/`X-Title` für OpenRouter) laufen über einen eigens gebauten `HttpClient`. `DefaultRequestHeaders` ist nach dem ersten Request eingefroren → Client pro Fingerprint neu erzeugen, nicht wiederverwenden.
- **[Provider]** `ModelProviderKind` deserialisiert über einen eigenen Converter, der bei unbekannten/fehlenden Werten auf `LmStudio` fällt; ohne diesen Fallback scheitert eine handgeschriebene `appsettings.user.json` an der ganzen Datei.
- **[Provider]** `ModelProviderCatalog.Save` legt neue Profile als `Clone()` ab (UI-Entwurf bleibt unabhängig) und aktualisiert bestehende per `CopyFrom` – deshalb ist `Assert.Same` auf ein neu gespeichertes Profil falsch.
- **[Provider]** `GET /models` ist bei LM Studio, Ollama (`/v1`) und OpenRouter gleich aufgebaut, aber die Nutz-Id steckt nicht überall im selben Feld: `id` (LM Studio, OpenRouter) vs. `name` (Ollama nativ `/api/tags`), zusätzlich `models[]` statt `data[]`. Immer `IModelCatalogService`/`ModelCatalogEntry.Id` nutzen statt selbst JSON zu lesen; die `/models`-Route ausschließlich über `ModelProviderDefaults.BuildModelsUri` bauen (Probe und Katalog teilen sie).
- **[Provider]** Katalogfehler sind **Rückgabewerte**: `ModelCatalogResult.IsSuccess`/`Failure`/`Detail`, nie Exceptions – leere oder unlesbare Antworten sind Erfolg mit leerer Liste. Tests stubben deshalb `HttpMessageHandler`, nicht den Parser (der ist `private`, Core hat kein `InternalsVisibleTo`).
- **[Provider]** Token-Preise liefert **nur OpenRouter** (`pricing.prompt`/`completion`/`request` als Dezimal-**String** pro Token, plus `context_length`); LM Studio und Ollama liefern keine. `ModelCatalogEntry.Pricing == null` heißt „unbekannt“ und darf in der UI nie als 0 € angezeigt werden – `ModelPricing.EstimateCost` gibt deshalb `null` zurück, sobald für eine Seite mit >0 Tokens kein Preis bekannt ist.

- **[Clipboard]** Avalonia 12 hat **kein** `IClipboard.SetTextAsync`. Die Methode ist eine Extension in `Avalonia.Input.Platform.ClipboardExtensions` → ohne `using Avalonia.Input.Platform;` scheitert der Build mit `CS1061`. `IClipboard` selbst bietet nur `ClearAsync`, `SetDataAsync`, `FlushAsync`, `TryGetDataAsync`, `TryGetInProcessDataAsync`; das alte `IDataObject` wurde durch `DataTransfer`/`DataTransferItem` (`DataTransferItem.SetText(string)`) ersetzt. Schreiben muss auf dem UI-Thread laufen, Clipboard kommt über `IApplicationLifetime.MainWindow.Clipboard`.
- **[Chat-Bubbles]** Blasen dürfen **nur** über Layout unterschieden werden (`HorizontalAlignment` + `MaxWidth` auf einem `pui:PleasantBorder`), nicht über Farbe/Radius: PleasantUI erzeugt seine Pinsel zur Laufzeit (`PleasantTheme.GetColorsDictionary`), in `PleasantUI.dll` existieren nur vier `*Brush`-Literale. Klassen-Selektoren (`pui|PleasantBorder.bubble.user`) verwenden und nur `Layoutable`/`Visual`-Member setzen. Die Hover-Aktionen hängen an `pui|PleasantBorder.bubble:pointerover`.
- **[Icons]** `PleasantUI.MaterialIcons`-Statics sind **`Geometry`** (für `PathIcon`), keine Glyph-Strings; Namespace `xmlns:puiicons="using:PleasantUI"`. Es gibt **kein** `Add` – für „neu“ `Plus` nutzen. Vorhanden u. a. `ContentCopy`, `LanguageMarkdownOutline`, `ClipboardTextOutline`, `Close`, `CloseOutline`, `PencilOutline`, `DeleteOutline`, `Plus`, `ChatOutline`, `Menu`, `MenuOutline`, `MenuOpen`, `Restore`, `History`, `MessageTextOutline`, `Check`.
- **[Chat-Sessions]** Sessions liegen als `chat-sessions.json` im Datenverzeichnis (`Version`, `ActiveSessionId`, `Sessions`), geschrieben über `.tmp` + `File.Move(overwrite: true)` und **nur bei inhaltlicher Änderung** (Vergleich gegen den zuletzt geschriebenen JSON-String). `ChatSessionSerializer` ist fehlertolerant: `null`-Sessions/-Messages werden verworfen, `null`-Member repariert, fehlende Ids neu vergeben, ein hängendes `ActiveSessionId` geleert.
- **[Chat-Sessions]** `ChatSession` ist ein POCO ohne INPC → die Sidebar braucht eine Wrapper-VM (`ChatSessionItemViewModel`) für Umbenennen/Aktivierung. Der Autotitel wird aus der ersten Benutzernachricht abgeleitet (60 Zeichen + `…`) und **nie** überschrieben, sobald `HasCustomTitle` gesetzt ist.
- **[Chat-Modelle]** Die Modellauswahl ist ein **Session-Override** (`ChatSession.ModelOverride`) und ändert `AgentConfig.Model` nie. `AgentConfig`/`ChatSession` sind nicht klonbar, deshalb kopiert `ResolveRequestAgent()` die `AgentConfig` und setzt dort den Override. Ein nicht mehr verfügbares Modell bleibt als markierter Eintrag sichtbar (still verschwinden würde den gespeicherten Override unsichtbar machen); der erste Combobox-Eintrag ist „Agent-Standard“ (`ModelId == null`) und setzt den Override auf `null` zurück.
- **[Tray]** Untermenüs sind `NativeMenuItem { Menu = new NativeMenu() }`. Inhalt dynamisch aus `IAgentConfigStore.Load()` aufbauen und bei `AgentsChanged` auf dem UI-Thread (`Dispatcher.UIThread.Post`) neu erzeugen; `Header` zusätzlich in `ApplyTrayTexts()` setzen, weil ein Sprachwechsel das native Menü nicht neu bindet. Ein leeres `NativeMenu` ist unter Windows nicht erkennbar → bei null Agents einen deaktivierten Platzhaltereintrag einfügen. Store in `OnShutdown()` abmelden.
- **[Tray]** Agent-Auswahl aus dem Tray darf die `Agents`-Collection des `ChatViewModel` **nicht** neu aufbauen (sonst bricht die ComboBox-Bindung): `TrySelectAgent` sucht in der bestehenden Liste (Id-Vergleich, Ordinal) und schiebt bei unbekannter Id genau einmal `ReloadAgents()` nach.


## Offene Fragen / zu verifizieren

- Velopack-Support für Linux/macOS im Ziel-Setup (Windows-Setup + Update-Paket sind verifiziert)
- Ob MCP-SSE-Transport zusätzliche NuGet-Pakete erfordert
