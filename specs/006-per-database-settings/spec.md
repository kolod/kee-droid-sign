# Feature Specification: Per-Database Plugin Settings

**Feature Branch**: `006-per-database-settings`

**Created**: 2026-12-09

**Status**: Draft

**Input**: User description: "Per-database plugin settings. Move the DroidSign settings that belong
to a database out of the global KeePass configuration (Tools > Options > DroidSign tab) into the
database's custom data, and edit them in a new DroidSign tab of KeePass's Database Settings dialog
(File > Database Settings), so they travel with the database and do not have to be configured again
on another PC, and several open databases no longer share one global root group / token. Settings
moving to the database: root group, GitHub token entry reference, key size, validity years,
password length, GitHub secret names, GitHub environment, GitHub owner, certificate owner defaults
(CN, OU, O, locality, state, country) and the Android Developer Console address. Only the per-user
preference \"save the database after a key change\" stays in the KeePass configuration, in a reduced
DroidSign tab of the Options dialog. Migration: when a database has no DroidSign settings yet,
they are seeded once from the existing local configuration so upgrading does not reset anything;
the first save of Database Settings writes them into the database. Settings never contain secrets
(token stays an entry in the database, only its UUID is referenced). All plugin code that reads
settings (New key, Add key, entry tab, export wizard) must use the settings of the database it
works on. Supersedes spec 003 FR-014 (Options tab with all settings) for the location of settings;
constitution v1.5.0 Principle II already allows this."

## Scope Note

Until now every setting of the plugin lives in the local KeePass configuration of one PC. That has
two costs. Opening the same database on another PC shows the keys and apps but none of the choices
that go with them (root group, GitHub token entry, secret names, certificate owner, GitHub
environment), so they must be entered again. And when several databases are open, they all share one
root group and one token reference, although both only make sense inside a particular database.

This feature moves every setting that describes a database into that database, edits them where
KeePass users already look for database-level options (File > Database Settings), and leaves only
the preferences of the person using KeePass in the Options dialog. It changes where settings live,
not what they mean: no new setting is introduced and no operation changes behavior.

It supersedes the location of settings defined in spec 003 (FR-014, FR-015, User Story 4: "Plugin
settings") and the "global plugin setting" wording of spec 005 for the GitHub environment. Those
specs remain the record of what releases 1.0.x and 1.1.x did. Constitution v1.5.0, Principle II,
already requires this split.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Settings travel with the database (Priority: P1)

A developer configures DroidSign once for a database (root group, GitHub token entry, secret names,
GitHub owner and environment, certificate owner, key defaults, Developer Console address). When the
same database is opened on another PC that has the plugin, every one of those settings is already in
place and the next operation uses them without any configuration.

**Why this priority**: This is the reason for the feature. The other stories make it safe and
complete.

**Independent Test**: On PC A set a non-default root group and GitHub owner for a database and save
it. Copy the database file to PC B (fresh KeePass profile, plugin installed), open it and choose
Tools > DroidSign > New signing key: the owner is prefilled and the key is created under the
configured root group, with nothing set up on PC B.

**Acceptance Scenarios**:

1. **Given** a database whose DroidSign settings were saved on another PC, **When** it is opened and
   File > Database Settings is shown, **Then** the DroidSign tab shows exactly those values.
2. **Given** the same database, **When** a new signing key is created, **Then** the key, the
   certificate owner defaults, the key size, the validity and the password length are the saved
   ones.
3. **Given** the database was opened on PC B and a setting changed there and saved, **When** the file
   is opened again on PC A, **Then** PC A shows the changed value.

---

### User Story 2 - Edit the settings in Database Settings (Priority: P1)

A user opens File > Database Settings and finds a **DroidSign** tab next to the database's own tabs.
It holds every database-level setting in the same groupings as today (general, new keys, certificate
owner, secret names). Pressing OK saves them into the database and marks the database as modified;
Cancel changes nothing. The place makes it obvious that these values belong to this database.

**Why this priority**: Without the editor the stored settings cannot be changed.

**Independent Test**: Open File > Database Settings, change the root group and the default key size on
the DroidSign tab, press OK, save the database, close and reopen it: both values are kept. Repeat with
Cancel: nothing changes and the database is not marked as modified.

**Acceptance Scenarios**:

1. **Given** an open database, **When** File > Database Settings is opened, **Then** a DroidSign tab
   is present and shows the settings of that database.
2. **Given** changed values, **When** OK is pressed, **Then** they are stored in the database, the
   database is marked as modified, and they are used by the next operation.
3. **Given** changed values, **When** Cancel is pressed, **Then** nothing is stored and the database
   is not marked as modified.
4. **Given** invalid values (empty root group name, secret name violating GitHub rules, malformed
   Developer Console address, invalid certificate owner field), **When** OK is pressed, **Then** the
   problem is reported, nothing is saved and the dialog stays open.
5. **Given** a database whose file cannot be written, **When** the settings are changed and OK is
   pressed, **Then** they are stored in the open database and the database is marked as modified;
   KeePass reports the failure when the database is saved, exactly as for any other change.

---

### User Story 3 - Upgrade without losing settings (Priority: P1)

A user who already configured the plugin in an earlier release installs this one. The first time a
database without stored DroidSign settings is used, the plugin starts from the settings the user had
in the local configuration, so nothing resets and no operation behaves differently. Opening File >
Database Settings and pressing OK writes them into the database for good.

**Why this priority**: A silent reset of the root group or token reference would make the plugin lose
track of existing keys and break exports; this must not happen on upgrade.

**Independent Test**: With a profile that has the old local settings (non-default root group, token
entry, GitHub owner), install the new release and open an existing database: the New signing key
dialog uses those values. Open Database Settings: the DroidSign tab shows them; press OK, save,
open the database with a clean profile: the same values appear.

**Acceptance Scenarios**:

1. **Given** a database with no stored DroidSign settings and a local configuration from an earlier
   release, **When** any plugin operation runs, **Then** it uses the local values as if they were the
   database's settings, and the database is not modified by merely opening or using it.
2. **Given** the same state, **When** File > Database Settings is opened and OK is pressed, **Then**
   all seeded values are stored in the database.
3. **Given** a database that already has stored settings, **When** it is used, **Then** the local
   configuration is ignored for every setting that moved.
4. **Given** a new installation with no local configuration and a database without stored settings,
   **When** the plugin is used, **Then** the built-in defaults apply (including the GitHub
   environment `release`).
5. **Given** a database that only holds a Developer Console address saved by release 1.1.2, **When**
   it is used, **Then** that address is kept and every other setting is seeded as in scenario 1.

---

### User Story 4 - Several databases, several configurations (Priority: P2)

A user keeps two databases open (for example "Work" and "Personal"), each with its own root group,
GitHub token entry and secret names. Every plugin window and action works with the settings of the
database it was started for, never with the other database's or a global one.

**Why this priority**: Correctness for multi-database users; invisible to single-database users.

**Independent Test**: Open two databases configured with different root groups. In each, create a
signing key: each key lands under its own database's root group. Export from each: the token is
resolved from that database.

**Acceptance Scenarios**:

1. **Given** two open databases with different root groups, **When** a signing key is created in
   either, **Then** it is stored under that database's root group.
2. **Given** a key entry opened from database A while database B is active, **When** the DroidSign
   entry tab or the export wizard is used, **Then** A's settings (secret names, environment, token
   entry) are used.
3. **Given** the active database is switched, **When** File > Database Settings is opened, **Then**
   the tab shows the settings of the database the dialog was opened for.

---

### User Story 5 - Personal preferences stay in Options (Priority: P3)

The Options dialog keeps a small **DroidSign** tab with only the preferences that belong to the
person, not to the database. Today that is one: whether the database is saved automatically after a
key is created or added. A note on the tab points to File > Database Settings for everything else.

**Why this priority**: Completes the split; small and independent.

**Independent Test**: Turn the automatic save off in Options; create a key in two different
databases: neither is saved automatically. The setting is not stored in either database.

**Acceptance Scenarios**:

1. **Given** the Options dialog, **When** it is opened, **Then** the DroidSign tab shows only the
   automatic-save preference and a pointer to Database Settings.
2. **Given** a changed preference, **When** OK is pressed, **Then** it applies to every database and
   is not written into any database.

### Edge Cases

- A database is created from scratch (the Database Settings dialog opens while creating it): the tab
  shows the defaults and saving it stores them in the new database.
- Only some settings are present in the database (written by an older or newer plugin version):
  missing ones use the built-in defaults, not the local configuration, so a database never mixes two
  sources; unknown ones are kept untouched when saving.
- The stored root group no longer exists in the database: the plugin behaves as today (the group is
  created with the first key; the tab keeps it selectable).
- The stored GitHub token entry reference points to an entry that was deleted: export is disabled
  with the existing explanation; the tab shows that no entry is selected.
- Two PCs changed settings of the same database independently: KeePass's own database
  synchronization rules decide which file's settings win; the plugin adds no merge logic.
- The database is closed or locked while a plugin window is open: the window keeps working with the
  settings it was opened with and does not read another database's.
- No database is open: the Options tab (automatic save) is available; the database-level settings
  are not, because they have nowhere to live.
- The database is opened by a KeePass without the plugin: the settings are kept in the file and
  ignored, and nothing else in the database is affected.

## Requirements *(mandatory)*

### Functional Requirements

**Where settings live**

- **FR-001**: The following settings MUST be stored in the database they belong to and MUST
  travel with the database file: root group name, GitHub token entry reference, default key size,
  validity (years), password length, the four GitHub secret names, GitHub environment, GitHub owner,
  the certificate owner defaults (common name, organizational unit, organization, locality, state,
  country) and the Android Developer Console address.
- **FR-002**: The preference "save the database after a key is created or added" MUST stay in the
  KeePass configuration of the user and MUST NOT be written into any database.
- **FR-003**: The stored settings MUST NOT contain secrets. The GitHub token MUST remain an entry
  of the database; only that entry's identifier is stored (Constitution Principle III).
- **FR-004**: Stored settings MUST be readable by the plugin on any PC and MUST NOT affect how other
  KeePass versions or plugins read the database.

**Editing**

- **FR-005**: File > Database Settings MUST show a **DroidSign** tab holding all database-level
  settings from FR-001, grouped as before (general, new keys, certificate owner, secret names), with
  the same fields, labels, hints and validation as the former Options tab.
- **FR-006**: Pressing OK in Database Settings MUST validate the tab, store the values in that
  database and mark the database as modified only if a value changed or the settings were not stored
  before; if validation fails nothing is stored, the problem is shown and the dialog stays open.
  Cancel MUST change nothing and MUST NOT mark the database as modified.
- **FR-007**: The tab MUST edit the database the Database Settings dialog was opened for, not the
  active or first database.
- **FR-008**: The Options dialog MUST keep a **DroidSign** tab with only the automatic-save
  preference and a note pointing to File > Database Settings; it MUST no longer contain any of the
  fields of FR-001.
- **FR-009**: The "Create group" action that was part of the root group selector MUST remain
  available on the Database Settings tab and act on that database.

**Reading settings**

- **FR-010**: Every plugin operation (New signing key, Add key, the DroidSign entry tab, the export
  wizard, key description, token resolution) MUST use the settings of the database it works on and
  MUST NOT read the global configuration for any setting listed in FR-001, other than for the
  migration in FR-011.
- **FR-011**: When a database has no stored DroidSign settings, the plugin MUST use the values from
  the local configuration written by earlier releases (migration seed). Using or opening the
  database MUST NOT modify it; the values are written only when the user confirms Database Settings
  with OK (FR-006). A database that already has stored settings MUST ignore the local values for
  every moved setting.
- **FR-012**: A setting missing from a database that has stored settings MUST take the built-in
  default. The default GitHub environment is `release` for a new installation (no local
  configuration from an earlier release) and repository level (empty) for a seeded database whose
  local configuration had it empty, exactly as in spec 005.
- **FR-013**: A Developer Console address saved by release 1.1.2 MUST be read unchanged.

**Compatibility and quality**

- **FR-014**: Behavior of every operation MUST be unchanged for a given set of setting values; only
  the source of the values changes.
- **FR-015**: Validation rules for each setting MUST be the same as before this feature; the same
  validation MUST run when a database's stored values are read, and an invalid stored value MUST be
  reported in the DroidSign tab and MUST NOT crash an operation (the operation reports the problem).
- **FR-016**: All new user-visible strings MUST come from resources (spec 003 FR-017) and the
  repository content MUST follow Constitution Principle I.
- **FR-017**: The reading, seeding, defaulting and validation logic MUST be testable without the
  KeePass user interface (Constitution Principle VI), and MUST have automated tests for: seeding
  from the local configuration, precedence of stored over local values, defaults for missing
  values, round trip, and the multi-database case.

### Key Entities

- **Database Settings**: the set of values in FR-001 that belong to one database; stored in that
  database; has defaults; validated as a whole.
- **User Preferences**: per-user values that do not belong to a database (the automatic-save
  preference); stored in the KeePass configuration of the user.
- **Local Configuration (legacy)**: the settings written by releases before this feature into the
  KeePass configuration; read only as a migration seed and never written for moved settings after
  this feature.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A user who opens a configured database on a second PC with only the plugin installed
  can create a signing key with their settings applied after entering zero plugin settings.
- **SC-002**: After upgrading, 100% of previously configured values (root group, token entry,
  secret names, owner, environment, defaults) are in effect for an existing database without any
  action, and keys created before the upgrade are still found.
- **SC-003**: With two databases open that have different root groups and token entries, every
  create, add and export operation uses the settings of its own database (0 operations use the
  other database's values) in the acceptance test.
- **SC-004**: A user finds and changes any database-level setting from File > Database Settings in
  under one minute, and no database-level field remains in the Options dialog.
- **SC-005**: Using or opening a database never marks it as modified; it becomes modified only after
  the user confirms changed settings.
- **SC-006**: No setting stored in a database or in the configuration contains a password, token or
  key material (verified by the existing "settings contain no secrets" test, extended to the new
  storage).

## Assumptions

- "Stored in the database" means the database's own custom data, as Constitution v1.5.0, Principle II
  states; it is kept by KeePass in the database file (KDBX) and travels with it.
- The Database Settings dialog can be extended by the plugin the same way the Options and entry
  dialogs already are (a tab added when the dialog opens); if KeePass changes the dialog and the tab
  cannot be added, the plugin keeps working with the stored values and reports in the Options tab note
  that they cannot be edited.
- The migration seed is read live from the local configuration until the user saves Database
  Settings once for that database; the local values are left in the configuration (not deleted) so
  that other databases can still be seeded from them.
- Only one source is ever used per database (stored or seed), never a mix, except for the built-in
  defaults of FR-012.
- KeePass has no read-only mode for an open database (an unwritable file is only detected when it
  is saved), so the tab is always editable and write failures are reported by KeePass at save time.
- Databases in the old KeePass 1.x format are out of scope (the plugin already requires KeePass 2.x
  databases).
- Synchronization or merge of settings between copies of a database is left to KeePass.
- The text of the former Options tab (labels, hints, groupings) is reused; no new setting and no
  change in what a setting means is introduced.
- Release notes mention that settings moved and that File > Database Settings must be confirmed once
  per database to store the seeded values.
