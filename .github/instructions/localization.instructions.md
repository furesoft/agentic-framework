---
description: 'Lokalisierungs-Regeln (i18n): Resource-Keys, keine hardcodierten UI-Strings, neue Sprache hinzufügen, Sprachwechsel zur Laufzeit. Verwende diese Regeln bei UI-Texten, Ressourcen-Dateien und beim Hinzufügen von Sprachen.'
applyTo: '**/*.axaml,**/*.cs,**/Localization/**,**/Resources/**,**/Lang/*.json'
---

# Lokalisierung (i18n)

## Grundprinzip

**Kein sichtbarer Text als Literal.** Jeder String, den ein Nutzer sehen kann, kommt aus einer Resource.
Ausnahmen (dokumentieren!): Log-Meldungen, Exception-Texte für Entwickler, technische Keys.

## Struktur

```
src/Core/Localization/
├── ILocalizationService.cs        # this[key], CurrentCulture, AvailableCultures, SetCulture()
├── LocalizationService.cs         # lädt JSON, cached, wirft OnCultureChanged
├── LocalizeExtension.cs           # [MarkupExtension] -> return BindableProperty
├── LocalizationOptions.cs         # DefaultCulture, FallbackCulture, verfügbare Sprachen
└── Lang/
    ├── de.json                    # Default
    └── en.json
```

## Key-Konventionen

- Format: `Area.SubArea.Key`, `PascalCase`-Segmente → `Nav.Chat`, `Chat.SendButton`, `Plugins.Install.Success`
- Parameter: `"Chat.TokensUsed": "{0} von {1} Tokens verwendet"`
- Plural: eigene Keys `Items.One` / `Items.Other`
- Prompt-Vorlagen: Präfix `Prompts.*` (z. B. `Prompts.CoStar.Template`)
- Fehlermeldungen: Präfix `Errors.*`
- Keys werden **nie** umbenannt ohne Migration aller JSON-Dateien + Code-Referenzen

## Verwendung

```xml
<!-- AXAML -->
<TextBlock Text="{loc:Localize Chat.SendButton}" />
```

```csharp
// Code / ViewModel
public string Title => _loc["AgentEditor.Title"];
```

- Sprachwechsel zur Laufzeit: `ILocalizationService.SetCulture("en")` → UI aktualisiert sich über Bindings, **kein Neustart**.
- Culture beim Start: gespeicherte Einstellung → Systemsprache → `FallbackCulture` (en).

## Neue Sprache hinzufügen

1. `Lang/<code>.json` als Kopie von `en.json` anlegen und übersetzen (alle Keys!)
2. Eintrag in `LocalizationOptions.AvailableCultures`
3. `LocalizationCompletenessTests` ausführen – muss grün sein
4. Anzeigename der Sprache ebenfalls lokalisieren (`Language.<code>`)

## Regeln

- Keine Keys in JSON-Dateien, die im Code nirgends verwendet werden (Waise) → Test schlägt an
- Keine fehlenden Keys → Fallback auf `en`, dann Key-Name; Test schlägt an
- Übersetzungen nie im Code, immer in JSON
- Neue UI-Features: Keys in **allen** Sprachdateien anlegen (auch wenn zunächst englisch)
