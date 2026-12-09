# Quickstart: validating Per-Database Plugin Settings

Prerequisites: Windows, KeePass 2.61 with the plugin installed from the build under test
(`build/Install-Plugin.ps1`), a copy of an existing database that already holds DroidSign keys,
and a profile that still has the 1.1.x local DroidSign settings.

## Automated

```powershell
dotnet build KeeDroidSign.sln -c Release
dotnet test tests/KeeDroidSign.Tests          # settings, resolver, store, multi-database, dialog shape
dotnet test tests/KeeDroidSign.Core.Tests     # unchanged, must still pass
./build/Build-Plgx.ps1                        # C# 5 compile of the plugin sources
```

Expected: all tests pass; `SettingsResolverTests` cover seed-from-local, stored-over-local,
missing-key defaults, new-installation environment, console-URL-only database and the round trip;
`DatabaseSettingsStoreTests` cover prefix, "no change = not modified" and secrets-free keys;
`KeePassDialogShapeTests` assert `DatabaseSettingsForm` has `m_tabMain` and `DatabaseEx`.

## Manual scenarios

1. **Upgrade keeps settings (US3, SC-002, SC-005).** Open the database with the new build. Tools >
   DroidSign > New signing key shows your old root group, owner and key defaults. The database is *not*
   marked modified. File > Database Settings > DroidSign shows the same values and the "not stored yet"
   hint. Press OK, save, reopen: hint gone, values kept.
2. **Travel (US1, SC-001).** Copy that saved database to a second profile that has no DroidSign
   configuration. New signing key uses the stored values; the Developer Console link opens the stored
   address.
3. **Edit and Cancel (US2).** Change the root group and key size, Cancel: nothing changed, database not
   modified. Repeat with OK: database modified; values used by the next key.
4. **Invalid input (US2).** Empty the root group, press OK: the dialog stays open with the message;
   fix it and press OK again: closes and saves.
5. **Two databases (US4, SC-003).** Open two databases with different root groups and token entries.
   Create a key in each: each lands in its own root group. Open a key's DroidSign tab and the export
   wizard from the non-active database: they use that database's secret names and token.
6. **Options (US5).** Tools > Options > DroidSign shows only the automatic-save box and the note.
   Turn it off and create a key: no automatic save, in either database.
7. **New database.** File > New: the Database Settings dialog shows a DroidSign tab with the seed or
   defaults; OK stores them in the new database.
8. **Console-URL-only database (FR-013).** A database written by 1.1.2 (only the address stored) keeps
   its address and seeds everything else from the local configuration.

## Done when

All automated checks pass and manual scenarios 1-6 behave as described; scenarios 7-8 checked once.
