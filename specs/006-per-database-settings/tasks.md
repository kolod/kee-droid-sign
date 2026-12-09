# Tasks: Per-Database Plugin Settings

**Input**: Design documents from `/specs/006-per-database-settings/`
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/plugin-ui.md](./contracts/plugin-ui.md),
[quickstart.md](./quickstart.md)

**Tests**: Requested — spec FR-017 and Constitution Principle VI require the resolution, seeding,
defaulting and validation logic to be unit tested without the KeePass UI. Plugin tests live in
`tests/KeeDroidSign.Tests`; in-memory databases come from `new PwDatabase()` or
`tests/KeeDroidSign.Tests/Support/TestDatabase.cs`; an in-memory `ISettingsStore` already exists as
`PluginSettingsTests.DictionaryStore`.

**Organization**: Tasks are grouped by user story (US1-US3 P1, US4 P2, US5 P3).

**Conventions**: Plugin sources (`src/KeeDroidSign`) must stay **C# 5** (no `?.`, `nameof`,
expression-bodied members, string interpolation, tuples, `out var`). `KeeDroidSign.Core` is not
touched. New UI strings go to `src/KeeDroidSign/Properties/Strings.resx`, then
`./build/Update-Strings.ps1` regenerates `Strings.cs` (a test fails if they disagree). Nothing stored
in settings is a secret (Constitution III).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story the task belongs to

---

## Phase 1: Setup

- [X] T001 Bump the version to 1.2.0: `<Version>1.2.0</Version>` in `Directory.Build.props` and `AssemblyVersion`/`AssemblyFileVersion` `1.2.0.0` in `src/KeeDroidSign/Properties/AssemblyInfo.cs` (the version-consistency test in `tests/KeeDroidSign.Tests/UI/PluginSmokeTests.cs` must still pass)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: the settings model, the database store and the stored-or-seed resolver; every story builds on them.

- [X] T002 In `src/KeeDroidSign/Settings/PluginSettings.cs`: add `string DeveloperConsoleUrl` (default empty) and `string DeveloperConsoleLink` (the URL, or `ConsoleLink.Default` when empty); split the legacy `Load`/`Save` into `LoadDatabaseLevel(ISettingsStore)` / `SaveDatabaseLevel(ISettingsStore)` that handle every database-level value (including `DeveloperConsoleUrl` under the unprefixed key `DeveloperConsoleUrl`) but **not** `SaveAfterKeyChange`; keep `Load(ISettingsStore)` as `LoadDatabaseLevel` + `SaveAfterKeyChange` (the legacy local format, used as the migration seed) and remove `Save(ISettingsStore)`; `Validate()` also rejects a console URL for which `ConsoleLink.IsValid` is false ("The Developer Console address must be an https:// URL."). Keep the `NewInstallEnvironment` rule inside `Load`. C# 5
- [X] T003 [P] Create `src/KeeDroidSign/Settings/DatabaseSettingsStore.cs`: `internal sealed class DatabaseSettingsStore : ISettingsStore` over a `PwDatabase` (ctor throws `ArgumentNullException`); `Get(key)` returns `database.CustomData.Get("DroidSign." + key)`; `Set(key, value)` stores `value ?? ""` under the same prefixed key and, only when it differs from the stored value, sets `database.SettingsChanged = DateTime.UtcNow` and `database.Modified = true`; `bool Has(key)`. C# 5
- [X] T004 Create `src/KeeDroidSign/Settings/SettingsResolver.cs` (static, UI-free): `const string MarkerKey = "SettingsVersion"`; `bool HasStoredSettings(ISettingsStore database)`; `PluginSettings Load(ISettingsStore database, ISettingsStore local)` implementing data-model "Resolution" exactly (marker present: `LoadDatabaseLevel(database)`, missing keys take the `PluginSettings` constructor defaults, local not read; marker absent: `PluginSettings.Load(local)` then overlay `DeveloperConsoleUrl` from the database when `database.Get("DeveloperConsoleUrl")` is non-null; `SaveAfterKeyChange` always from `local`; it never writes to either store); `void SaveDatabase(PluginSettings settings, ISettingsStore database)` (`SaveDatabaseLevel` + `Set(MarkerKey, "1")`); `bool ReadSaveAfterKeyChange(ISettingsStore local)` and `void WriteSaveAfterKeyChange(ISettingsStore local, bool value)` (key `SaveAfterKeyChange`, `"true"`/`"false"`, default true). C# 5
- [X] T005 [P] Create `tests/KeeDroidSign.Tests/Settings/DatabaseSettingsStoreTests.cs`: values are stored under the `DroidSign.` prefix in `PwDatabase.CustomData`; a `Set` of an equal value leaves `Modified` false; a changed value sets `Modified` and `SettingsChanged`; `Get` of a missing key is null; a database holding `DroidSign.DeveloperConsoleUrl` written by 1.1.2 is read back unchanged (FR-013)
- [X] T006 [P] Create `tests/KeeDroidSign.Tests/Settings/SettingsResolverTests.cs` with `DictionaryStore` for local and a `DatabaseSettingsStore` over `new PwDatabase()`: stored settings win over local for every database-level value; a database with the marker and a missing key takes the built-in default, not the local value; no marker seeds from local (including `GitHubEnvironment` rules of spec 005: no local configuration at all -> `release`, saved legacy configuration with empty environment -> empty); `SaveAfterKeyChange` always comes from local and is never written by `SaveDatabase`; `SaveDatabase` then `Load` round trips every value and writes the marker; `SaveDatabase` of unchanged values a second time leaves `Modified` false; the set of keys written to the database is exactly the database-level names plus the marker and contains no secret-like value (extends the "no secrets in settings" check of `PluginSettingsTests.Save_StoresOnlyNamesNumbersAndUuid`)
- [X] T007 Update the existing settings tests for T002: `tests/KeeDroidSign.Tests/Settings/PluginSettingsTests.cs`, `PluginSettingsDefaultsTests.cs`, `PluginSettingsEnvironmentTests.cs` use `SaveDatabaseLevel`/`LoadDatabaseLevel` where they saved and loaded database-level values (the exact-key-list test now lists the keys of `SaveDatabaseLevel`, including `DeveloperConsoleUrl`, and no `SaveAfterKeyChange`); add `DeveloperConsoleLink` fallback and non-https `Validate` cases (moved from `ConsoleLinkTests`)

**Checkpoint**: `dotnet test tests/KeeDroidSign.Tests` passes; the plugin still behaves as 1.1.x because no caller uses the new types yet.

---

## Phase 3: User Story 1 - Settings travel with the database (Priority: P1)

**Goal**: New key, Add key and the save-after-change step use the settings of the database they work on, read through the resolver.

**Independent Test**: A database with stored settings (root group `Android Keys`, owner, key defaults) and an *empty* local configuration: creating a key stores it under `Android Keys/<package id>` with the stored key size and validity; the New key dialog is prefilled from the stored owner and its Developer Console link opens the stored address.

- [X] T008 [US1] Create `tests/KeeDroidSign.Tests/Services/KeyServiceSettingsSourceTests.cs`: with a `TestDatabase`-style database whose settings were stored via `SettingsResolver.SaveDatabase`, an empty local `DictionaryStore` and `KeyService(db, () => SettingsResolver.Load(new DatabaseSettingsStore(db), local))`, `CreateAppAsync` creates the app under the stored root group with the stored key size/validity/password length and certificate owner, and the stored `DeveloperConsoleLink` is what the resolver returns
- [X] T009 [US1] In `src/KeeDroidSign/KeeDroidSignExt.cs` add `internal PluginSettings LoadSettings(PwDatabase db)` = `SettingsResolver.Load(new DatabaseSettingsStore(db), new CustomConfigSettingsStore(_host.CustomConfig))`; make `ShowNewKey`, `ShowAddKey`, the `DropDownOpening` handler in `GetMenuItem` and `ShowInDatabase` use it (`new ExportService(() => LoadSettings(db))`, `new KeyService(db, () => LoadSettings(db))`, `new DroidSignStore(db, LoadSettings(db))`, `LoadSettings(db).SaveAfterKeyChange`); pass `LoadSettings(db)` and `LoadSettings(db).DeveloperConsoleLink` to `NewKeyForm` (replacing `ConsoleLink.GetOrDefault(db)`). Leave the parameterless `LoadSettings()` for the entry tab, export wizard and Options tab until T018/T022

**Checkpoint**: US1 passes its Independent Test through the services; behavior for given values is unchanged (FR-014).

---

## Phase 4: User Story 2 - Edit the settings in Database Settings (Priority: P1)

**Goal**: A **DroidSign** tab in File > Database Settings edits the database's settings; OK stores them, invalid input keeps the dialog open, Cancel changes nothing.

**Independent Test**: Open File > Database Settings, change the root group and key size on the DroidSign tab, OK, save, reopen the database: both kept. Cancel: nothing changes and the database is not modified. Empty root group + OK: dialog stays open with the message.

- [X] T010 [P] [US2] Extend `tests/KeeDroidSign.Tests/UI/KeePassDialogShapeTests.cs`: `DatabaseSettingsForm` contains exactly one `TabControl` named `m_tabMain`, and exposes a public property `DatabaseEx` of type `PwDatabase` (research R1)
- [X] T011 [US2] `git mv src/KeeDroidSign/UI/OptionsTabControl.cs src/KeeDroidSign/UI/DatabaseSettingsTabControl.cs`; rename the class; remove the automatic-save check box and its row/fields; constructor `(PluginSettings settings, PwDatabase database, Action<PwGroup> groupCreated)` with a non-null database; replace `ConsoleLink.Get`/`SaveConsoleUrl` by `settings.DeveloperConsoleUrl` (`_consoleUrl.Enabled` always true) and `result.DeveloperConsoleUrl = _consoleUrl.Text.Trim()` in `TryBuild`; `TryBuild` keeps `result.Validate()`; add `bool TrySave(out string error)` = `TryBuild` + `SettingsResolver.SaveDatabase(result, new DatabaseSettingsStore(_database))`; in the constructor run `_settings.Validate()` and show a failure in `_error` (FR-015); add the note label with `Strings.DatabaseSettingsNote` above the inner tabs
- [X] T012 [US2] Add strings to `src/KeeDroidSign/Properties/Strings.resx` — `DatabaseSettingsNote` ("These settings are stored in this database and travel with it.") — and run `./build/Update-Strings.ps1`
- [X] T013 [US2] In `src/KeeDroidSign/KeeDroidSignExt.cs` replace `CreateOptionsTab` by `CreateDatabaseSettingsTab(DatabaseSettingsForm form)`: `PwDatabase db = form.DatabaseEx` (return null if it is null or not open); tab = `new DatabaseSettingsTabControl(LoadSettings(db), db, group => _host.MainWindow.UpdateUI(false, null, true, group, false, null, true))`; `form.FormClosing`: when `DialogResult == OK` and `!tab.TrySave(out error)` set `e.Cancel = true` and `MessageService.ShowWarning(string.Format(Strings.OptionsNotSaved, error))` (research R7), otherwise on success `_host.MainWindow.UpdateUI(false, null, false, null, false, null, true)` so the modified state shows; register it in `Initialize` with `_tabs.Register<DatabaseSettingsForm>(Strings.TabTitle, CreateDatabaseSettingsTab)` and drop the `OptionsForm` registration (re-added reduced in T019)
- [X] T014 [US2] Trim the Developer Console storage helpers now unused: in `src/KeeDroidSign/Storage/ConsoleLink.cs` keep only `Default` and `IsValid`; reduce `tests/KeeDroidSign.Tests/Storage/ConsoleLinkTests.cs` to `Default` and `IsValid` cases (the former `Set`/`Get` behavior is covered by T005/T006/T007)

**Checkpoint**: the tab appears in File > Database Settings and edits the database (quickstart scenarios 3 and 4). Note: until T019 the Options dialog has no DroidSign tab and the automatic-save preference keeps its default.

---

## Phase 5: User Story 3 - Upgrade without losing settings (Priority: P1)

**Goal**: A database with no stored settings behaves exactly as before using the local configuration, is never modified by use, and stores the settings when the user confirms Database Settings.

**Independent Test**: With the old local settings present and an existing database: New key uses them, the database stays unmodified; Database Settings shows them with a "not stored yet" hint; OK + save + open with a clean profile shows the same values.

- [X] T015 [P] [US3] Create `tests/KeeDroidSign.Tests/Settings/SettingsMigrationTests.cs`: `Load` with a seeded local store does not modify the database (`Modified` false, custom data unchanged) and does not write the local store (SC-005); `SaveDatabase` of the seeded settings writes every database-level key and the marker (scenario 2); a database that already has the marker ignores a different local store for every moved setting (scenario 3); no local configuration and no marker gives the built-in defaults with environment `release` (scenario 4); a database holding only the 1.1.2 console address keeps it and seeds the rest (scenario 5)
- [X] T016 [US3] In `src/KeeDroidSign/UI/DatabaseSettingsTabControl.cs` show a hint label (`Strings.DatabaseSettingsNotStored`: "Not stored in this database yet. These values come from your previous configuration; press OK to store them here.") when `!SettingsResolver.HasStoredSettings(new DatabaseSettingsStore(_database))`, hidden otherwise; add the string to `Strings.resx` and run `./build/Update-Strings.ps1`

**Checkpoint**: quickstart scenarios 1 and 8.

---

## Phase 6: User Story 4 - Several databases, several configurations (Priority: P2)

**Goal**: The entry tab and the export wizard use the settings of the database that contains the key, not a global or active one.

**Independent Test**: Two databases with different root groups and secret names: each key lands in its own root group; the entry tab and export wizard of a key in the non-active database use that database's secret names, environment and token entry.

- [X] T017 [P] [US4] Create `tests/KeeDroidSign.Tests/Settings/MultiDatabaseSettingsTests.cs`: two `PwDatabase` objects with different stored root groups, secret names and token entry UUIDs; `SettingsResolver.Load` returns each database's own values (and never the other's); `KeyService` for each creates under its own root group; `new ExportService(() => Load(dbB)).ResolveToken(dbB)` resolves the token entry of B while the same service built for A resolves A's (extends the patterns of `ExportServiceTests`)
- [X] T018 [US4] In `src/KeeDroidSign/KeeDroidSignExt.cs` bind `ShowExportWizard` and `CreateEntryTab` to the database that holds the entry: `new ExportService(() => LoadSettings(db))`, `new DroidSignStore(db, LoadSettings(db))`, `new ExportWizardForm(key, db, () => LoadSettings(db), ...)`, `new EntryTabControl(entry, db, () => LoadSettings(db), ...)`; then delete the parameterless `LoadSettings()` (the Options tab no longer needs it after T019, which reads its preference directly)

**Checkpoint**: quickstart scenario 5.

---

## Phase 7: User Story 5 - Personal preferences stay in Options (Priority: P3)

**Goal**: Tools > Options > DroidSign shows only the automatic-save preference and a pointer; it is stored in the KeePass configuration only. (Depends on T011/T013: do it right after Phase 4.)

**Independent Test**: Turn the preference off in Options; create a key in two databases: neither saves automatically; the value is in neither database.

- [X] T019 [US5] Create `src/KeeDroidSign/UI/OptionsTabControl.cs` (new, small): a `CheckBox` (`Strings.OptionsSaveAfterKeyChange`) initialised from the preference and a note label (`Strings.OptionsDatabaseSettingsPointer`: "Other DroidSign settings belong to a database: File > Database Settings > DroidSign."); `bool SaveAfterKeyChange { get; }`. In `KeeDroidSignExt.cs` add `CreateOptionsTab(OptionsForm form)`: control initialised with `SettingsResolver.ReadSaveAfterKeyChange(new CustomConfigSettingsStore(_host.CustomConfig))`; on `FormClosing` with `DialogResult.OK` call `SettingsResolver.WriteSaveAfterKeyChange(store, tab.SaveAfterKeyChange)`; register `_tabs.Register<OptionsForm>(Strings.TabTitle, CreateOptionsTab)` again. Add the pointer string to `Strings.resx` and run `./build/Update-Strings.ps1`
- [X] T020 [P] [US5] Add to `tests/KeeDroidSign.Tests/Settings/SettingsResolverTests.cs`: `WriteSaveAfterKeyChange`/`ReadSaveAfterKeyChange` round trip and default true; the value is not present in any database after `SaveDatabase`; two databases both see the same local preference

**Checkpoint**: quickstart scenario 6.

---

## Phase 8: Polish & Cross-Cutting Concerns

- [X] T021 [P] Update `README.md`: the status line and feature description that mention the "Options tab" and local settings now describe File > Database Settings > DroidSign (settings stored in the database) and the reduced Options tab; add a short "Upgrading to 1.2.0" note (settings are read from your previous configuration until you press OK in Database Settings once per database)
- [X] T022 [P] Add a "Partly superseded by [006-per-database-settings](../006-per-database-settings/spec.md): the location of settings (FR-014, FR-015, User Story 4)" note to the top of `specs/003-keepass-plugin-ui/spec.md`, and the same for the "global plugin setting" wording in `specs/005-environment-secrets/spec.md`
- [X] T023 Verify no leftovers: `grep` that no source calls the parameterless `LoadSettings()`, `ConsoleLink.Get/Set` or `PluginSettings.Save(`; `src/KeeDroidSign/UI` contains no field of the database-level list in `OptionsTabControl.cs`
- [X] T024 Run `dotnet build KeeDroidSign.sln -c Release`, `dotnet test tests/KeeDroidSign.Tests`, `dotnet test tests/KeeDroidSign.Core.Tests` and `./build/Build-Plgx.ps1` (C# 5 compile, stamped version 1.2.0); fix findings
- [ ] T025 Execute the manual scenarios 1-8 of `specs/006-per-database-settings/quickstart.md` with the installed plugin (`./build/Install-Plugin.ps1`) and record the outcome in the pull request description

---

## Dependencies & Execution Order

- Phase 1 -> Phase 2 -> user stories. Within Phase 2: T002 first; T003 [P] with T002; T004 needs T002 and T003; T005, T006 [P] after T004 (T005 needs only T003); T007 after T002.
- **US1** (T008-T009) needs Phase 2. **US2** (T010-T014) needs T009 (shared `KeeDroidSignExt.cs`); T011 before T012/T013; T014 after T011 and T009 (removes the last users of `ConsoleLink.Get/Set`).
- **US3** (T015-T016) needs Phase 2 (T015) and T011 (T016). **US4** needs T009 and T013 (T013 already removed the old Options registration, so T018 can delete the parameterless `LoadSettings()`). **US5** needs T011/T013 and Phase 2.
- Stories US1-US3 are P1 and independent in value, but US2/US5 share the move of `OptionsTabControl`, so keep T011-T013 and T019 in one working session.

### Parallel opportunities

- Phase 2: T003 with T002; T005 and T006 together.
- T010, T015, T017 are new files and can be written in parallel with implementation tasks of other stories once Phase 2 is done.
- T021 and T022 are documentation only.

### Implementation strategy

1. **MVP = Phase 1-4** (US1 + US2): settings live in the database and can be edited there; with the resolver's seed path, existing users lose nothing (US3 adds its tests and hint).
2. Add US3 hint/tests, then US4 (entry tab and export wizard per database), then US5 (the reduced Options tab).
3. Polish, full test run, manual quickstart, then merge as 1.2.0.
