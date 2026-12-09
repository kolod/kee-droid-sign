using KeeDroidSign.Storage;
using Xunit;

namespace KeeDroidSign.Tests.Storage
{
    public class ConsoleLinkTests
    {
        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("https://play.google.com/console/u/0/developers/123/app-list")]
        public void IsValid_AcceptsEmptyAndHttps(string url)
        {
            Assert.True(ConsoleLink.IsValid(url));
        }

        [Theory]
        [InlineData("http://play.google.com/console")]
        [InlineData("javascript:alert(1)")]
        [InlineData("not a url")]
        public void IsValid_RejectsEverythingElse(string url)
        {
            Assert.False(ConsoleLink.IsValid(url));
        }

        [Fact]
        public void Default_IsThePlayConsole()
        {
            Assert.Equal("https://play.google.com/console", ConsoleLink.Default);
        }
    }
}
