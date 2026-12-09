using System;
using System.Reflection;
using Xunit;

namespace KeeDroidSign.Tests.Update
{
    public class UpdateCheckTests
    {
        [Fact]
        public void UpdateUrl_IsAnHttpsLinkToTheLatestReleaseVersionFile()
        {
            string url = new KeeDroidSignExt().UpdateUrl;

            Assert.StartsWith("https://github.com/kolod/kee-droid-sign/releases/latest/download/", url);
            Assert.EndsWith("/version.txt", url);
        }

        [Fact]
        public void VersionFileName_MatchesTheAssemblyTitleKeePassCompares()
        {
            // KeePass matches the name in the version file against the plugin's AssemblyTitle.
            var title = (AssemblyTitleAttribute)Attribute.GetCustomAttribute(
                typeof(KeeDroidSignExt).Assembly, typeof(AssemblyTitleAttribute));

            Assert.Equal("KeeDroidSign", title.Title);
        }
    }
}
