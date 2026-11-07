---
name: plan-tracking
description: 'Task-Abschluss-Prozedur für dieses Projekt: erledigte Tasks aus plan.md entfernen und in implemented.md dokumentieren, Projektwissen in Skills/Instructions sichern. Verwende diese Prozedur wenn ein Task implementiert und verifiziert ist, wenn plan.md und implemented.md nicht mehr synchron sind, oder wenn neue Erkenntnisse (Gotchas, Befehle, API-Details) dokumentiert werden müssen.'
---

# Plan-Tracking

Sorgt dafür, dass `plan.md` nur offene Arbeit enthält und Wissen dauerhaft (token-sparend) dokumentiert wird.

## Wann anwenden

- Ein Task wurde implementiert und `dotnet build` + `dotnet test` sind grün
- `plan.md` enthält bereits erledigte Tasks
- Du hast einen Gotcha / ein Kommando / eine API-Eigenheit entdeckt, die später wieder relevant wird

## Prozedur: Task abschließen

1. **Verifizieren**
   - `dotnet build AvaloniaAgentWorkspace.slnx` → 0 Errors
   - `dotnet test AvaloniaAgentWorkspace.slnx` → alle Tests grün
   - i18n: `LocalizationCompletenessTests` grün; keine Literale in neuen Views

2. **Task aus `plan.md` entfernen**
   - Ganze Tabellenzeile löschen (nicht auskommentieren, nicht auf ✅ setzen)
   - Abhängigkeiten anderer Tasks prüfen: Wenn die erledigte ID als Dependency referenziert wird, Referenz entfernen (bei mehreren Dependencies nur die ID streichen, sonst `-`)
   - **Leere Phase löschen (Regel W8):** Hat die Phase danach **keine** offenen Task-Zeilen mehr, den kompletten Abschnitt (Überschrift + Prosa) entfernen. Vorher prüfen, ob die Prosa noch nicht gesichertes Wissen enthält → dann zuerst in `.github/skills/avalonia-agent-workspace/SKILL.md` übertragen. `implemented.md` bleibt die Historie. Nicht-Phasen-Abschnitte (`Workflow-Regeln`, `Project Structure`, `Querschnittsanforderungen`, `LLM Implementation Prompts`, `Clarifying Questions`, `Progress Tracking`) werden **nie** gelöscht.

3. **Eintrag in `implemented.md` anlegen**
   - In die Übersichtstabelle einfügen (chronologisch, neueste oben)
   - Detailblock nach Template am Ende der Datei einfügen:

```markdown
### [YYYY-MM-DD] X.Y – Titel
- **Status:** ✅
- **Dateien:** `pfad/Datei.cs`, `pfad/View.axaml`
- **Verifikation:** `dotnet build` ✅ · `dotnet test` ✅ (N Tests) · manuell: <was geprüft>
- **Entscheidungen:** <warum diese Lösung / welche Alternative verworfen>
- **Gotchas:** <Fallstricke für später>
- **Neue Pakete:** <Name Version + Begründung> (nur falls zutreffend)
```

4. **Wissen sichern (Token-Ersparnis)**
   - Projekt-/Architekturwissen → `.github/skills/avalonia-agent-workspace/SKILL.md`
   - Konventionen → passende `.github/instructions/*.instructions.md`
   - Regel: **nur neue, nicht offensichtliche Fakten**, keine Code-Dumps

5. **Konsistenz prüfen**
   - Keine Task-Details in `plan.md` dupliziert
   - `implemented.md`-Tabelle und Detailblöcke stimmen überein
   - Verweise auf gelöschte Dateien/Pfade korrigieren

6. **Commit erstellen (Conventional Commits – Pflicht)**
   - Ein Feature = ein Commit. Code + zugehörige Doku (`plan.md`, `implemented.md`, Skills) gehören zusammen hinein.
   - Format: `<type>(<scope>): <imperativ, englisch, ≤72 Zeichen, kein Punkt>`
   - `type`: `feat` · `fix` · `refactor` · `test` · `docs` · `build` · `chore`
   - `scope`: `core` · `app` · `i18n` · `plugins` · `chat` · `ci` · `docs` · `repo`
   - Beispiel: `feat(core): add localization service with runtime culture switch`
   - Vorher prüfen: `git status` → keine `bin/`, `obj/`, `appsettings.user.json`, keine Secrets
   - Keine `wip`-Commits, keine Sammel-Commits über mehrere Features

## Prozedur: Neuer Task

- In passende Phase einfügen mit: ID (fortlaufend), Task, Status ☐, Priorität (P0–P2), Dependencies, messbares Akzeptanzkriterium
- Ein Akzeptanzkriterium muss automatisiert prüfbar sein (Build/Test), wenn möglich

## Anti-Patterns

- ❌ Task in `plan.md` auf ✅ setzen und dort lassen
- ❌ Implementierungsdetails (Code-Snippets) in `plan.md`
- ❌ Eintrag in `implemented.md` ohne Verifikationsangabe
- ❌ Wissen nur im Chat lassen
- ❌ Feature ohne Commit abschließen oder mehrere Features in einem Commit bündeln
