using System;

namespace KeeDroidSign.Storage
{
    /// <summary>
    /// The Android Developer Console address: the fallback and the check. The address itself is a
    /// per-database setting (<c>PluginSettings.DeveloperConsoleUrl</c>).
    /// </summary>
    public static class ConsoleLink
    {
        /// <summary>Opened when no address is configured.</summary>
        public const string Default = "https://play.google.com/console";

        /// <summary>Empty or an absolute https:// address.</summary>
        public static bool IsValid(string url)
        {
            if (string.IsNullOrEmpty(url)) return true;
            Uri uri;
            return Uri.TryCreate(url, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps;
        }
    }
}
