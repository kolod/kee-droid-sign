# Contract: Plugin UI — Per-Database Settings

## Database Settings dialog (File > Database Settings)

A tab titled **DroidSign** is appended after KeePass's own tabs, for every `DatabaseSettingsForm`
(including the one shown while creating a new database). It contains the former Options tab's inner
tabs unchanged in content, order and labels:

| Inner tab | Fields |
|-----------|--------|
| General | root group (list + **Create group**), GitHub token entry (**Select** / **Clear**), GitHub environment, GitHub owner |
| New keys | key size, validity (years), password length, Android Developer Console address |
| Certificate owner | common name, organizational unit, organization, locality, state, country |
| Secret names | the four GitHub secret names |

The automatic-save checkbox is no longer here. A one-line note at the top of the tab says that the
values are stored in this database and travel with it.

| Action | Result |
|--------|--------|
| Tab opened | values of the database the dialog was opened for (`DatabaseEx`): stored values, or the migration seed; if the values do not validate, the message is shown at once |
| OK, values valid | stored in the database (`SettingsResolver.SaveDatabase`); the database is marked modified only if a value changed or the settings were not stored before; the main window is refreshed so the modified state shows |
| Values invalid after an edit | the validation message is shown on the tab and the dialog's OK button is disabled until the values are valid again (research R7); untouched values that were already invalid do not block OK |
| OK, values invalid (OK button not found) | fallback: nothing stored; the dialog stays open (close is cancelled) with the validation message |
| Cancel / close | nothing stored; database not marked modified |
| **Create group** | creates the first-level group in this database and selects it (as before) |
| **Select** (token entry) | picks an entry of this database |
| Console address | empty or an absolute `https://` URL |

If KeePass changes the dialog so that the tab control cannot be found, no tab is added and nothing
else is affected (the injector's existing behavior).

## Options dialog (Tools > Options)

The **DroidSign** tab shrinks to:

- check box **Save the database after a key is created or added** (default on)
- a note: "Other DroidSign settings belong to a database: File > Database Settings > DroidSign."

OK stores the check box in the KeePass configuration only; Cancel changes nothing. No field of the
database-level list appears here.

## Operations (no UI change except the source of values)

| Operation | Settings come from |
|-----------|--------------------|
| Tools > DroidSign > New signing key / Add key | the active database; the Developer Console link on the last step uses that database's address |
| DroidSign tab of an entry | the database containing the entry |
| Export wizard | the database containing the key entry |
| Save after key change | the user preference |

## Strings (resources, English)

New: the Database Settings tab note, the Options tab note, the "settings were not stored yet — they
come from your previous configuration; press OK to store them in this database" hint (shown on the
tab while the database has no marker). Reused: every existing label and hint of the former Options
tab.
