---
description: 'C#- und Avalonia-Konventionen für das Avalonia Agent Workspace Projekt. Verwende diese Regeln beim Schreiben oder Überarbeiten von .cs- und .axaml-Dateien (MVVM, DI, Async, Bindings).'
applyTo: '**/*.cs,**/*.axaml'
---

# C# / Avalonia Konventionen

## Projektstruktur

- `src/Core` = UI-freie Bibliothek (Models, Interfaces, Services, Plugins, Localization)
- `src/App` = Avalonia-Host (Views, ViewModels, DI-Setup, Program.cs)
- Namespace-Schema: `AvaloniaAgentWorkspace.<Layer>.<Sub>`

## MVVM

- `CommunityToolkit.Mvvm` Source-Generatoren: `[ObservableProperty]`, `[RelayCommand]`
- ViewModels erben von `ViewModelBase : ObservableObject`
- Keine UI-Typen (`Window`, `Control`, `MessageBox`) in ViewModels → Services abstrahieren
- Keine Business-Logik im Code-Behind (nur `InitializeComponent()` + UI-only-Code)
- `IAsyncRelayCommand` für async-Aktionen; Commands müssen `CanExecute` sinnvoll nutzen

## Avalonia / AXAML

- Immer kompilierte Bindings: `x:DataType` auf jedem `UserControl`/`Window`
- Texte ausschließlich über `{loc:Localize Key}` (siehe `localization.instructions.md`)
- Styles/Themes über `DynamicResource`, keine hartcodierten Farben
- UI-Bausteine und Icons kommen aus **PleasantUI** (`PleasantTheme`, `NavigationView`, `ContentDialog`, `PleasantSnackbar`, `ProgressRing`, `PathIcon` + `PleasantUI.MaterialIcons`) – keine eigenen Farb-/Radius-/Schatten-Literale, keine Glyph-Strings
- `ReactiveUI`/`Avalonia.ReactiveUI` nur wenn nötig – Standard ist `CommunityToolkit.Mvvm`
- Steuerelemente in `Views/`, ein View = eine Datei, Name = `<Name>View.axaml`

## DI & Services

- Registrierung in `App.axaml.cs` (`ServiceCollection` → `BuildServiceProvider`)
- Konstruktor-Injection everywhere, keine statischen Service-Locator-Zugriffe
- Interfaces liegen in `Core/Interfaces`, Implementierungen in `Core/Services`
- Konfiguration über `IOptions<T>` / Settings-Service, nicht über `ConfigurationManager`-Streuung

## Async & Fehler

- `async`/`await` durchgängig, kein `.Result`/`.Wait()`
- `CancellationToken` als letzter Parameter bei IO-/LLM-Aufrufen und durchreichen
- Exceptions an der UI-Grenze in nutzerlesbare, **lokalisierte** Meldungen wandeln (`Errors.*`-Keys)
- Logging über `Microsoft.Extensions.Logging`

## Code-Stil

- **Alle Kommentare, XML-Docs, Log- und Exception-Meldungen auf Englisch** (Code-Sprache = Englisch); nur nutzersichtbare Texte laufen über i18n
- Nullable Reference Types aktiviert (`<Nullable>enable</Nullable>`), keine `!`-Operatoren ohne Kommentar
- Eine öffentliche Typ-Definition pro Datei, Dateiname = Typname
- `sealed` als Default für ViewModels und Services
- Collections: `IReadOnlyList<T>` in Signaturen, `ObservableCollection<T>` nur im ViewModel

## Verifikation

Jede Änderung muss `dotnet build` bestehen; neue Logik braucht Tests in `tests/`.
Nach Abschluss: Task aus `plan.md` entfernen, Eintrag in `implemented.md`.
