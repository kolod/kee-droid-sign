using System;
using KeeDroidSign.Storage;
using KeePassLib;
using Xunit;

namespace KeeDroidSign.Tests.Storage
{
    public class ConsoleLinkTests
    {
        [Fact]
        public void Empty_FallsBackToPlayConsole()
        {
            var db = new PwDatabase();
            Assert.Equal(string.Empty, ConsoleLink.Get(db));
            Assert.Equal(ConsoleLink.Default, ConsoleLink.GetOrDefault(db));
            Assert.Equal(ConsoleLink.Default, ConsoleLink.GetOrDefault(null));
        }

        [Fact]
        public void Set_StoresInDatabaseAndMarksItModified()
        {
            var db = new PwDatabase();
            db.Modified = false;
            const string url = "https://play.google.com/console/u/0/developers/123/app-list";

            ConsoleLink.Set(db, "  " + url + " ");

            Assert.Equal(url, ConsoleLink.GetOrDefault(db));
            Assert.True(db.Modified);
        }

        [Fact]
        public void Set_SameValue_DoesNotMarkModified()
        {
            var db = new PwDatabase();
            ConsoleLink.Set(db, "https://example.com/c");
            db.Modified = false;

            ConsoleLink.Set(db, "https://example.com/c");

            Assert.False(db.Modified);
        }

        [Fact]
        public void Set_Empty_RemovesTheAddress()
        {
            var db = new PwDatabase();
            ConsoleLink.Set(db, "https://example.com/c");
            ConsoleLink.Set(db, "");
            Assert.Equal(ConsoleLink.Default, ConsoleLink.GetOrDefault(db));
        }

        [Theory]
        [InlineData("http://play.google.com/console")]
        [InlineData("javascript:alert(1)")]
        [InlineData("not a url")]
        public void Set_RejectsNonHttps(string url)
        {
            Assert.Throws<ArgumentException>(() => ConsoleLink.Set(new PwDatabase(), url));
        }
    }
}
