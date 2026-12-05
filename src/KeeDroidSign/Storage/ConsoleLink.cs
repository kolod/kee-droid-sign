using System;
using KeePassLib;

namespace KeeDroidSign.Storage
{
    /// <summary>
    /// The address of the user's Android Developer Console account, kept in the database's custom
    /// data so it travels with the database (and is not a global setting).
    /// </summary>
    public static class ConsoleLink
    {
        /// <summary>Opened when the database holds no address.</summary>
        public const string Default = "https://play.google.com/console";

        private const string Key = "DroidSign.DeveloperConsoleUrl";

        /// <summary>The stored address, or empty.</summary>
        public static string Get(PwDatabase database)
        {
            return database == null ? string.Empty : database.CustomData.Get(Key) ?? string.Empty;
        }

        /// <summary>The stored address, else <see cref="Default"/>.</summary>
        public static string GetOrDefault(PwDatabase database)
        {
            string url = Get(database);
            return url.Length == 0 ? Default : url;
        }

        /// <summary>Empty or an absolute https:// address.</summary>
        public static bool IsValid(string url)
        {
            if (string.IsNullOrEmpty(url)) return true;
            Uri uri;
            return Uri.TryCreate(url, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps;
        }

        /// <summary>Stores the address (empty removes it); marks the database modified only on a change.</summary>
        public static void Set(PwDatabase database, string url)
        {
            if (database == null) throw new ArgumentNullException("database");
            url = (url ?? string.Empty).Trim();
            if (!IsValid(url)) throw new ArgumentException("The Developer Console address must be an https:// URL.");
            if (Get(database) == url) return;

            if (url.Length == 0) database.CustomData.Remove(Key);
            else database.CustomData.Set(Key, url);
            database.SettingsChanged = DateTime.UtcNow;
            database.Modified = true;
        }
    }
}
