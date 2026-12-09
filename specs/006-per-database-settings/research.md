# Research: Per-Database Plugin Settings

All items were resolved from the KeePass 2.61.1 source in the `keepass/` submodule and the current
plugin code; no external research was needed.

## R1. Where the tab goes and how it finds the database

- **Decision**: register the settings control with the existing `DialogTabInjector` for
  `DatabaseSettingsForm`, and read the database from its public property `DatabaseEx`.
- **Rationale**: `DatabaseSettingsForm` has a `TabControl` named `m_tabMain` (designer line 56), the
  same name the injector already looks up in the Options dialog, and `DatabaseEx` returns the
  `PwDatabase` it was opened for. `MainForm` calls `InitEx(...)` before `ShowDialog`, and the form
  announces itself to `GlobalWindowManager` in its `Load` handler, so `DatabaseEx` is set when
  `WindowAdded` fires. This also covers "new database" (`InitEx(true, pd)`), where the database
  already exists and is open.
- **Alternatives considered**: a menu item or own dialog for the settings (rejected: the user asked
  for the place that makes "stored in this database" obvious, and Constitution v1.5.0 names Database
  Settings); reflection on private fields (rejected: `DatabaseEx` is public).

## R2. Storage in the database

- **Decision**: store each value in `PwDatabase.CustomData` under `DroidSign.` + the existing
  unprefixed setting key (`RootGroup`, `KeySize`, `Secret.KeystoreBase64`, `Default.CommonName`,
  `GitHubEnvironment`, `DeveloperConsoleUrl`, ...), plus the marker `DroidSign.SettingsVersion = 1`
  written together with the first save.
- **Rationale**: `PluginSettings.Load/Save` already speak `ISettingsStore` with exactly these key
  names, so a `DatabaseSettingsStore : ISettingsStore` with the prefix `DroidSign.` makes the move
  almost mechanical. `DroidSign.DeveloperConsoleUrl` is the key release 1.1.2 already writes, so FR-013
  needs no conversion. A marker is needed because "the database has stored settings" must be decidable
  even when every value equals a default, and because 1.1.2 databases may hold only the console URL.
- **Alternatives considered**: one JSON/XML value (rejected: harder to merge by KeePass
  synchronization, which merges custom data per key); a hidden entry (rejected: pollutes the entry
  list, and settings are not entries).

## R3. Deciding the source: stored, or seeded from the local configuration

- **Decision**: a pure `SettingsResolver.Load(database, local)`:
  1. marker present -> every database-level value from the database; a missing key takes the
     built-in default (the constructor default of `PluginSettings`); the local configuration is not
     read for those values;
  2. marker absent -> seed with `PluginSettings.Load(local)` (so the 1.0.x/1.1.x rules, including
     "new installation: environment `release`, upgrade: empty", stay exactly as in spec 005), then
     overlay `DeveloperConsoleUrl` from the database if it has one (FR-013);
  3. `SaveAfterKeyChange` always comes from the local configuration.
- **Rationale**: one source per database (spec Assumptions), no mixing; the resolver is UI-free and
  trivially unit-tested (FR-017). Seeding is virtual: nothing is written until the user confirms
  Database Settings, so using a database never marks it modified (FR-011, SC-005).
- **Alternatives considered**: write the seed on first open (rejected: violates SC-005, dirties
  databases the user only reads, and would silently modify shared databases); per-key fallback to the
  local value when a key is missing (rejected: mixes sources and makes a database's behavior depend on
  the PC, the exact problem this feature removes).

## R4. Saving

- **Decision**: `SettingsResolver.SaveDatabase(settings, database)` writes every database-level key
  and the marker through `DatabaseSettingsStore`; the store sets the database's `SettingsChanged`
  timestamp and `Modified` only when at least one value differs from what is stored (first save after a
  seed always differs because the marker is new). `SavePreferences` writes only `SaveAfterKeyChange` to
  the local configuration; the legacy local keys are left untouched (they remain the seed for other
  databases, per Assumptions).
- **Rationale**: matches how `ConsoleLink.Set` already behaves (no dirty database on a no-op) and
  satisfies SC-005.

## R5. Giving every operation the right database's settings

- **Decision**: replace `LoadSettings()` with `LoadSettings(PwDatabase db)` and pass
  `() => LoadSettings(db)` wherever a `Func<PluginSettings>` is taken (`KeyService`,
  `EntryTabControl`, `ExportWizardForm`); construct `ExportService` per database instead of once with a
  global settings function. `ShowInDatabase` reads `SaveAfterKeyChange` from the preferences.
- **Rationale**: `KeyService`, `EntryTabControl` and `ExportWizardForm` already hold their
  `PwDatabase`, so only the lambda changes; `ExportService` is the one type that was database-agnostic
  (`ResolveToken(db)` read the token UUID from global settings), and it is cheap to build per call. The
  entry tab uses the database that contains the entry (`FindContainerOf`), so a key opened from a
  non-active database uses its own settings (spec User Story 4).

## R6. Validation and invalid stored values

- **Decision**: `SettingsResolver.Load` (used by every operation) replaces each invalid value with its
  built-in default (`PluginSettings.ReplaceInvalidWithDefaults`: each check is independent, the four
  secret names and the certificate owner fields reset as sets). `SettingsResolver.LoadUnchecked`
  returns the raw values for the editor, whose tab calls `Validate()` when it opens and shows the
  message, so the problem is visible there instead of hidden.
- **Rationale**: FR-015. A database can be edited by hand, written by another plugin version or merged
  from another copy; an invalid `KeySize` or `ValidityYears` must never reach key generation, export or
  the Developer Console link. Found by code review of the first implementation.

## R7. OK with invalid values must not leave the dialog half applied

- **Problem**: `DatabaseSettingsForm.OnBtnOK` (KeePass's handler, registered first) applies the
  database name, description, KDF and key-change policy *before* any `FormClosing` handler runs.
  Cancelling the close afterwards leaves those edits applied even if the user then presses Cancel.
- **Decision**: the tab validates on every edit and raises `ValidityChanged`; the plugin keeps the
  dialog's OK button (`m_btnOK`) disabled while the edited values are invalid, so OK cannot be pressed
  with a bad DroidSign tab. The error stays visible on the tab. If the button cannot be found, the
  previous behavior remains as a fallback (cancel the close and warn). Values that were already invalid
  and that the user did not touch do not block OK (nothing the user did; operations use defaults).
- **Alternatives considered**: snapshot and restore the database properties on a cancelled close
  (rejected: the set of properties KeePass assigns is large and changes between versions); prefixing our
  own click handler (rejected: handlers run in registration order and KeePass registered first);
  reordering the button's event handler list through reflection (rejected: relies on WinForms internals).

## R8. No read-only mode

- **Finding**: `PwDatabase` has no read-only flag; KeePass detects an unwritable file only when saving.
  The original spec scenario "read-only database shows non-editable values" is not implementable
  through the plugin API and was replaced by "write failures are reported by KeePass at save time"
  (spec Assumptions, User Story 2 scenario 5).

## R9. Seeding for a brand-new database, and "Create group"

- **Decision**: a database created from scratch has no marker, so it seeds from the local
  configuration like any other; if there is no local configuration either, the built-in defaults apply
  (environment `release`). The "Create group" button keeps working on the database the tab edits
  (`RootGroups.Create(database, name)`), also for a new database whose root group already exists.

## R10. Release and documentation

- **Decision**: ship as a MINOR release (1.2.0): settings moved is user-visible. The README
  (feature list mentions "Options tab"), the release notes and a one-line "partly superseded by 006"
  note in specs 003 and 005 are part of the work. The Sync Impact Report already flags the README.
