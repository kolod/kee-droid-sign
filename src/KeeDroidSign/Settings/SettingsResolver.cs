namespace KeeDroidSign.Settings
{
    /// <summary>
    /// Decides where a database's settings come from and writes them back. A database that holds
    /// the marker has its own settings; one without it starts from the local configuration written
    /// by earlier releases (nothing is written until the user saves). Never touches the UI.
    /// </summary>
    internal static class SettingsResolver
    {
        /// <summary>Written together with the first save: "settings were stored in this database".</summary>
        public const string MarkerKey = "SettingsVersion";

        private const string SaveAfterKeyChangeKey = "SaveAfterKeyChange";

        public static bool HasStoredSettings(ISettingsStore database)
        {
            return database.Get(MarkerKey) != null;
        }

        /// <summary>
        /// The settings of the database for an operation: stored, or seeded from <paramref name="local"/>,
        /// with every invalid value replaced by its default (a database can be edited by hand, by
        /// another plugin version, or merged from another copy).
        /// </summary>
        public static PluginSettings Load(ISettingsStore database, ISettingsStore local)
        {
            return LoadUnchecked(database, local).ReplaceInvalidWithDefaults();
        }

        /// <summary>
        /// The same values as <see cref="Load"/> without replacing invalid ones, for the editor, which
        /// shows the problem to the user instead of hiding it.
        /// </summary>
        public static PluginSettings LoadUnchecked(ISettingsStore database, ISettingsStore local)
        {
            PluginSettings settings;
            if (HasStoredSettings(database))
            {
                settings = PluginSettings.LoadDatabaseLevel(database);
                // A missing key is a built-in default, never the "new installation" rule of the seed.
                if (database.Get("GitHubEnvironment") == null) settings.DefaultEnvironment = string.Empty;
            }
            else
            {
                settings = PluginSettings.Load(local);
                // Release 1.1.2 stored only the Developer Console address in the database.
                string console = database.Get("DeveloperConsoleUrl");
                if (console != null) settings.DeveloperConsoleUrl = console;
            }

            settings.SaveAfterKeyChange = ReadSaveAfterKeyChange(local);
            return settings;
        }

        /// <summary>Stores every database-level value and the marker; the per-user preference is not written.</summary>
        public static void SaveDatabase(PluginSettings settings, ISettingsStore database)
        {
            settings.SaveDatabaseLevel(database);
            database.Set(MarkerKey, "1");
        }

        public static bool ReadSaveAfterKeyChange(ISettingsStore local)
        {
            string value = local.Get(SaveAfterKeyChangeKey);
            return value == null || value == "true";
        }

        public static void WriteSaveAfterKeyChange(ISettingsStore local, bool value)
        {
            local.Set(SaveAfterKeyChangeKey, value ? "true" : "false");
        }
    }
}
