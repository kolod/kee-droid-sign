using System;
using KeePassLib;

namespace KeeDroidSign.Settings
{
    /// <summary>
    /// Settings stored in a database's custom data under the "DroidSign." prefix, so they travel
    /// with the database. A change marks the database as modified; storing an equal value does not.
    /// </summary>
    internal sealed class DatabaseSettingsStore : ISettingsStore
    {
        private const string Prefix = "DroidSign.";
        private readonly PwDatabase _database;

        public DatabaseSettingsStore(PwDatabase database)
        {
            if (database == null) throw new ArgumentNullException("database");
            _database = database;
        }

        public string Get(string key)
        {
            return _database.CustomData.Get(Prefix + key);
        }

        public void Set(string key, string value)
        {
            value = value ?? string.Empty;
            if (value == Get(key)) return;

            _database.CustomData.Set(Prefix + key, value);
            _database.SettingsChanged = DateTime.UtcNow;
            _database.Modified = true;
        }
    }
}
