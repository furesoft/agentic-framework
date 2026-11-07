# Avalonia AI-Agent Workspace

Desktop-App für KI-Agenten mit lokalen LLMs.
**Stack:** C# .NET 8/9 · Avalonia UI · CommunityToolkit.Mvvm · Semantic Kernel · LM Studio (`http://localhost:1234/v1`) · GitVersion · Velopack

## Dokumentations-Index (zuerst lesen, spart Tokens)

| Datei | Inhalt |
|-------|--------|
| `plan.md` | **Nur offene** Tasks + Akzeptanzkriterien |
| `implemented.md` | Abgeschlossene Tasks inkl. Entscheidungen & Gotchas |
| `.github/instructions/csharp-avalonia.instructions.md` | Code-Konventionen |
| `.github/instructions/localization.instructions.md` | i18n-Regeln |
| `.github/skills/plan-tracking/SKILL.md` | Task-Abschluss-Prozedur |
| `.github/skills/avalonia-agent-workspace/SKILL.md` | Architektur & Gotchas (wächst) |

## Workflow-Regeln (verbindlich)

1. **Task abschließen:** Nach Implementierung + grünem `dotnet build`/`dotnet test` die Task-Zeile aus `plan.md` **löschen** und einen Eintrag in `implemented.md` anlegen (Datum, ID, Dateien, Verifikation, Entscheidungen, Gotchas).
2. **Keine Duplikate:** In `plan.md` keine Implementierungsdetails – nur Task + Akzeptanzkriterium.
3. **i18n ist Pflicht:** Kein sichtbarer String als Literal in `.axaml`/`.cs`. Immer `{loc:Localize Key}` bzw. `ILocalizationService`.
4. **Wissen sichern:** Neue Erkenntnisse sofort in die passende Skill-Datei schreiben, nicht nur in den Chat.
5. **Kurze Antworten:** Kein Code-Dump im Chat, keine Wiederholung von Dateiinhalten.
6. **Commit pro Feature:** Nach **jedem** abgeschlossenen Feature (Build/Test grün) sofort ein sauberer Commit mit **Conventional Commits**. Details siehe `## Commits`.
7. **Leere Phasen entfernen:** Hat eine Phase in `plan.md` keine offenen Tasks mehr, den kompletten Phasen-Abschnitt löschen (Historie steht in `implemented.md`, Wissen in den Skills).

## Commits (Conventional Commits – Pflicht)

Nach jedem abgeschlossenen Feature **genau ein** thematisch sauberer Commit. Kein Sammel-Commit über mehrere Features, keine `wip`-Commits.

Format: `<type>(<scope>)!: <imperativ, kurz, englisch>`

| type | Verwendung |
|------|-----------|
| `feat` | neues Feature / neue Fähigkeit |
| `fix` | Fehlerbehebung |
| `refactor` | Umbau ohne Verhaltensänderung |
| `test` | nur Tests |
| `docs` | nur Dokumentation (`plan.md`, `implemented.md`, Skills, Instructions) |
| `build` | Build-System, NuGet-Pakete, csproj, CI |
| `chore` | Wartung (gitignore, Tooling) |

Regeln:
- `scope` = betroffener Bereich (`core`, `app`, `i18n`, `plugins`, `chat`, `ci`, `docs`, `repo`).
- Betreff ≤ 72 Zeichen, Imperativ, kein Punkt am Ende.
- Body (optional): **was + warum**, Bulletpoints; Breaking Changes als `BREAKING CHANGE:`-Footer.
- Vor dem Commit: `dotnet build AvaloniaAgentWorkspace.slnx` und `dotnet test AvaloniaAgentWorkspace.slnx` grün.
- Ein Commit enthält Code **und** die zugehörigen Doku-Updates (`plan.md`/`implemented.md`), damit die Historie pro Feature vollständig ist.
- Keine Secrets, keine `bin/`/`obj/`-Artefakte, keine `appsettings.user.json`.

## Befehle

```bash
dotnet build AvaloniaAgentWorkspace.slnx
dotnet test  AvaloniaAgentWorkspace.slnx
dotnet run   --project src/App
```

## Grundsätze

- ViewModels UI-frei, Logik nie im Code-Behind
- DI über Konstruktor-Injection, kein Service-Locator
- `async`/`await` durchgängig, `CancellationToken` bei LLM-/IO-Aufrufen
- Nullable Reference Types aktiviert
- Neue NuGet-Pakete nur mit Begründung im `implemented.md`-Eintrag
