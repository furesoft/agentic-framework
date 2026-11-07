# Implementierte Features

> Historie aller abgeschlossenen Tasks. Quelle der offenen Arbeit: [`plan.md`](./plan.md).
> **Regel W2:** Jeder Eintrag enthält Datum · Task-ID · Titel · geänderte Dateien · Verifikation · Entscheidungen & Gotchas.

**Legende:** ✅ verifiziert (Build + Test grün) · 🧪 nur manuell geprüft · ⚠️ mit offenen Nacharbeiten

---

## Übersicht

| Datum | ID | Titel | Status |
|-------|----|-------|--------|
| – | – | _Noch keine Tasks abgeschlossen_ | – |

---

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
