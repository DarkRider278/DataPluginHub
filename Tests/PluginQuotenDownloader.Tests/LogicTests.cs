using System;
using Xunit;
using Plugin = PluginQuotenDownloader.PluginQuotenDownloader;

namespace PluginQuotenDownloader.Tests
{
    public class RapidTimeTests
    {
        private static DateTime At(int h, int m) => new DateTime(2026, 1, 1, h, m, 0);

        [Theory]
        [InlineData(11, 30, true)]
        [InlineData(12, 0, true)]
        [InlineData(12, 30, true)]
        [InlineData(12, 31, false)]
        [InlineData(11, 29, false)]
        public void IsInSpan_AroundNoon(int h, int m, bool expected)
        {
            Assert.Equal(expected, new RapidTime(12, 0, 30).IsInSpan(At(h, m)));
        }

        [Theory]
        [InlineData(23, 50, true)]
        [InlineData(0, 30, true)]
        [InlineData(23, 49, false)]
        [InlineData(0, 31, false)]
        public void IsInSpan_WrapsAroundMidnight(int h, int m, bool expected)
        {
            Assert.Equal(expected, new RapidTime(0, 10, 20).IsInSpan(At(h, m)));
        }

        [Fact]
        public void IsInSpan_IgnoresTheDate()
        {
            var rt = new RapidTime(8, 0, 5);
            Assert.True(rt.IsInSpan(new DateTime(2020, 5, 5, 8, 3, 0)));
            Assert.True(rt.IsInSpan(new DateTime(2031, 12, 31, 7, 56, 0)));
        }
    }

    public class OddDataTests
    {
        [Fact]
        public void ToString_UsesGermanFormat()
        {
            var o = new Plugin.OddData
            {
                Time = new DateTime(2026, 1, 1, 12, 30, 0),
                GameSky = "A - B",
                State = "Live",
                T1 = 1.5, Draw = 3.2, T2 = 2.1
            };
            Assert.Equal("12:30;A - B;Live;1,50;3,20;2,10", o.ToString());
        }

        [Fact]
        public void SortbyGame_OrdersByGameName()
        {
            var c = new Plugin.SortbyGame();
            var a = new Plugin.OddData { Game = "A" };
            var b = new Plugin.OddData { Game = "B" };
            Assert.True(c.Compare(a, b) < 0);
            Assert.True(c.Compare(b, a) > 0);
            Assert.Equal(0, c.Compare(a, new Plugin.OddData { Game = "A" }));
        }
    }
}
