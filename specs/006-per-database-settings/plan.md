# Implementation Plan: Per-Database Plugin Settings

**Branch**: `006-per-database-settings` | **Date**: 2026-12-09 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/006-per-database-settings/spec.md`

## Summary

Move every database-level setting from the local KeePass configuration into the database's custom
data, edit them in a DroidSign tab injected into File > Database Settings, and keep only the
automatic-save preference in a reduced Options tab. Because the settings store is already the small
`ISettingsStore` abstraction (`Get`/`Set` of string keys), the work is mostly wiring: a
`DatabaseSettingsStore` over the database's custom data, a pure `SettingsResolver` that decides
"stored or seeded from the local configuration" and writes back, a per-database settings accessor
that replaces the global `LoadSettings()`, and the former Options tab becoming the Database
Settings tab. No operation changes behavior; only the source of the values does. See
[research.md](./research.md).

## Technical Context

**Language/Version**: C# 5 (`KeeDroidSign` plugin sources, compiled by KeePass for the PLGX);
C# 12 / .NET Framework 4.8 for the test project. `KeeDroidSign.Core` is not touched.

**Primary Dependencies**: KeePass 2.61.1 plugin API (submodule, unchanged): `PwDatabase.CustomData`,
`DatabaseSettingsForm` (located by its designer names `m_tabMain`, property `DatabaseEx`),
`GlobalWindowManager`. No new package.

**Storage**: the database's custom data (keys `DroidSign.<name>`, `DroidSign.SettingsVersion` as the
"stored" marker); KeePass configuration (`KeeDroidSign.SaveAfterKeyChange`, plus the legacy keys
that remain as the migration seed and are no longer written).

**Testing**: xUnit (net48). Pure tests with an in-memory `ISettingsStore` and `new PwDatabase()`
(no UI). Structural test that the KeePass reference has `DatabaseSettingsForm.m_tabMain` and
`DatabaseEx` (extends `KeePassDialogShapeTests`). `Build-Plgx.ps1` for the C# 5 check.

**Target Platform**: Windows, KeePass 2.61+.

**Project Type**: desktop plugin (single PLGX) + core library.

**Performance Goals**: reading settings is a handful of dictionary lookups; no caching needed and
none is added, so a settings change is visible to the next operation (SC-003).

**Constraints**: stored values never hold secrets; opening or using a database never marks it
modified (SC-005); behavior for given values identical to 1.1.x (FR-014); C# 5 only.

**Scale/Scope**: 2 new small types (`DatabaseSettingsStore`, `SettingsResolver`), 1 injector
registration, 1 UI control re-parented (Options tab -> Database Settings tab), 1 new small Options
control, ~12 call sites of `LoadSettings()` made database-bound, ~6 strings, ~25 tests, README and
release notes.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle / rule | Gate | Pre | Post |
|------------------|------|-----|------|
| I. English-only | code, docs, strings (resx English) | ✅ | ✅ |
| II. Plugin architecture (v1.5.0) | `keepass/` untouched; database-level settings stored in the database's custom data and edited in a DroidSign tab of Database Settings; only per-user preferences in Options | ✅ this feature implements the rule | ✅ tab injected through the public window events as the Options/entry tabs already are |
| III. Secrets | settings hold no secrets; token only as entry UUID | ✅ | ✅ the stored keys are the same names, numbers and one UUID as before; the existing "no secrets in settings" test is extended to the database store |
| IV. Scope | supports the key-management scope | ✅ | ✅ no new capability |
| V. Tooling | no external tools | ✅ | ✅ |
| VI. Testable core, thin UI | resolution, seeding, defaults and validation outside the UI | ✅ | ✅ `SettingsResolver` and `DatabaseSettingsStore` are UI-free and unit tested (FR-017) |
| Tech: single PLGX, C# 5 plugin sources verified | `Build-Plgx.ps1` | ✅ | ✅ |
| Workflow gate: build + tests before merge | `build` required check | ✅ | ✅ |

Result: **PASS** — no violations, no Complexity Tracking entries.

## Project Structure

### Documentation (this feature)

```text
specs/006-per-database-settings/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── plugin-ui.md
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
src/KeeDroidSign/
├── KeeDroidSignExt.cs                 # LoadSettings(db), Database Settings tab registration, Options tab
├── Settings/
│   ├── PluginSettings.cs              # + DeveloperConsoleUrl; Load/Save split database-level vs preference
│   ├── SettingsResolver.cs            # NEW  stored-or-seed decision, save to database / preferences
│   ├── DatabaseSettingsStore.cs       # NEW  ISettingsStore over PwDatabase.CustomData
│   └── CustomConfigSettingsStore.cs   # unchanged (local configuration, legacy seed + preference)
├── Storage/
│   └── ConsoleLink.cs                 # keeps Default/IsValid only; storage moves to PluginSettings
├── Services/                          # ExportService/KeyService receive database-bound settings
└── UI/
    ├── DatabaseSettingsTabControl.cs  # former OptionsTabControl (all database-level fields)
    ├── OptionsTabControl.cs           # reduced: automatic-save + pointer note
    └── DialogTabInjector.cs           # unchanged (generic)

tests/KeeDroidSign.Tests/
├── Settings/                          # SettingsResolverTests, DatabaseSettingsStoreTests, updated PluginSettings*Tests
├── Storage/ConsoleLinkTests.cs        # trimmed to Default/IsValid
└── UI/KeePassDialogShapeTests.cs      # + DatabaseSettingsForm shape
```

**Structure Decision**: keep the existing two-project layout. All new code is in the plugin project
(`PluginSettings` already lives there and depends on KeePass types only through the store
implementations); `KeeDroidSign.Core` stays KeePass-free.

## Complexity Tracking

No constitution violations to justify.
