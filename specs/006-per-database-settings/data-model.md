# Data Model: Per-Database Plugin Settings

## Storage locations

| Place | Holds | Written by |
|-------|-------|------------|
| Database custom data (`PwDatabase.CustomData`) | database-level settings, marker | Database Settings tab, on OK |
| KeePass configuration, key `KeeDroidSign.SaveAfterKeyChange` | the automatic-save preference | Options tab, on OK |
| KeePass configuration, other `KeeDroidSign.*` keys (legacy) | the migration seed | nothing (frozen; written only by releases before this feature) |

## Database-level settings

Key in the database = `DroidSign.` + name. The names are the keys the local store already used, so the
same `PluginSettings.Load/Save` code serves both stores.

| Name | Type / rule | Built-in default | Notes |
|------|-------------|------------------|-------|
| `RootGroup` | non-empty, no `/` | `DroidSign` | |
| `TokenEntryUuid` | 32 hex chars or empty | empty | reference only; the token is an entry of this database |
| `KeySize` | 2048 / 3072 / 4096 | 4096 | |
| `ValidityYears` | 25..100 | 30 | |
| `PasswordLength` | 8..128 | 32 | |
| `Secret.KeystoreBase64` | valid GitHub secret name | `ANDROID_KEYSTORE_BASE64` | |
| `Secret.StorePassword` | same | `ANDROID_KEYSTORE_PASSWORD` | |
| `Secret.KeyAlias` | same | `ANDROID_KEY_ALIAS` | |
| `Secret.KeyPassword` | same | `ANDROID_KEY_PASSWORD` | |
| `GitHubEnvironment` | valid environment name or empty | empty (`release` when seeding with no local configuration) | empty = repository level (spec 005) |
| `Default.GitHubOwner` | GitHub name or empty | empty | pre-fills repository and package ID |
| `Default.CommonName` / `OrganizationalUnit` / `Organization` / `Locality` / `State` | certificate rules | empty | |
| `Default.Country` | 2 letters or empty | empty | |
| `DeveloperConsoleUrl` | empty or absolute `https://` URL | empty (= `https://play.google.com/console`) | already written by 1.1.2 under the same key |
| `SettingsVersion` | `1` | absent | marker: "settings were stored in this database" |

No value is a secret. The only sensitive-looking one, `TokenEntryUuid`, is an identifier of an entry.

## User preference (local configuration)

| Name | Type | Default |
|------|------|---------|
| `SaveAfterKeyChange` | bool | true |

## Resolution (what `SettingsResolver.Load` returns)

```text
database has DroidSign.SettingsVersion ?
 ├─ yes: every database-level value = database value, missing key -> built-in default
 │       (local configuration is not read for them)
 └─ no : database-level values = PluginSettings.Load(local configuration)   # seed
         DeveloperConsoleUrl   = database value if present                  # FR-013
SaveAfterKeyChange = local configuration, always
```

## State transitions of a database's settings

```text
 [no marker]  --use/open (read only)-->  [no marker]        (seeded view; database untouched)
 [no marker]  --Database Settings OK-->  [marker, values]   (database modified)
 [marker]     --OK, a value changed-->   [marker, values']  (database modified)
 [marker]     --OK, nothing changed-->   [marker, values]   (database not modified)
 any          --Cancel-->                unchanged
```

## Types

- `ISettingsStore` (existing): `Get(key)`, `Set(key, value)`.
- `DatabaseSettingsStore : ISettingsStore` (new): prefix `DroidSign.`; `Set` ignores a value equal
  to the stored one; on a real change sets the database's `SettingsChanged` and `Modified`.
- `SettingsResolver` (new, static): `Load(ISettingsStore database, ISettingsStore local)`,
  `SaveDatabase(PluginSettings, ISettingsStore database)`,
  `SavePreferences(PluginSettings, ISettingsStore local)`, `HasStoredSettings(ISettingsStore database)`.
- `PluginSettings` (existing): gains `DeveloperConsoleUrl`; `Load/Save` are split as above;
  `Validate()` also checks the console URL.

## Relationships

A `PluginSettings` instance is always the settings of exactly one database (plus the user's
preference); it is never cached across operations. `TokenEntryUuid` and `RootGroup` are meaningful
only inside the database that stores them.
