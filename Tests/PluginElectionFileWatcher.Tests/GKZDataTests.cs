using System;
using System.Collections.Generic;
using Xunit;

namespace PluginElectionFileWatcher.Tests
{
    public class GKZDataTests
    {
        [Fact]
        public void Constructor_StripsLeadingG()
        {
            Assert.Equal("70100", new GKZData("G70100", "x").Gid);
            Assert.Equal("70100", new GKZData("g70100", "x").Gid);
            Assert.Equal("70100", new GKZData("70100", "x").Gid);
        }

        [Fact]
        public void StringAdders_IgnoreEmptyAndInvalid()
        {
            var g = new GKZData("70100", "x");
            g.AddWb("100"); g.AddWb(""); g.AddWb(null); g.AddWb("abc");
            g.AddAbg("60"); g.AddInvalid("3"); g.AddValid("57");
            Assert.Equal(100, g.Voters);
            Assert.Equal(60, g.Counts);
            Assert.Equal(3, g.Invalid);
            Assert.Equal(57, g.Valid);
        }

        [Fact]
        public void AddPartie_OutOfRange_IsIgnored()
        {
            var g = new GKZData("70100", "x", 2);
            g.AddPartie(2, 5); g.AddPartie(-1, 5); g.AddPartie(2, "5"); g.AddPartie(-1, "5");
            g.AddPartie(1, "7"); g.AddPartie(1, "bad");
            Assert.Equal(0, g.GetParties(0));
            Assert.Equal(7, g.GetParties(1));
        }

        [Fact]
        public void ClearData_ResetsValues()
        {
            var g = new GKZData("70100", "x", 2);
            g.AddWb(1); g.AddAbg(1); g.AddInvalid(1); g.AddValid(1); g.AddPartie(0, 1);
            g.ClearData();
            Assert.Equal(0, g.Voters + g.Counts + g.Invalid + g.Valid + g.GetParties(0));
        }

        [Fact]
        public void GetLine_Short_HasFixedLayout()
        {
            var g = new GKZData("G70100", "x");
            g.AddWb(1234); g.AddAbg(567); g.AddInvalid(8); g.AddValid(559); g.AddPartie(0, 42);
            string line = g.GetLine(0);
            Assert.StartsWith("C" + DateTime.Now.ToString("yyMM") + "70100" + "0001234" + "0000567" + "0000008" + "0000559" + "0000042", line);
            Assert.Equal(1 + 4 + 5 + 4 * 7 + 12 * 7, line.Length);
        }

        [Theory]
        [InlineData("701", "70100")]
        [InlineData("707", "70700")]
        [InlineData("5", "CCCCC")]
        public void ShortGid_IsMappedToDistrictCode(string gid, string expected)
        {
            var g = new GKZData(gid, "x");
            Assert.StartsWith(expected, g.GetDisplay(new List<string>()));
        }

        [Fact]
        public void CalcPercent_WithoutVotes_DoesNotDivideByZero()
        {
            var g = new GKZData("70100", "x", 2);
            g.AddPartie(0, 5);
            g.CalcPercent();
        }

        [Fact]
        public void SetPartiePercent_OutOfRange_IsIgnored()
        {
            var g = new GKZData("70100", "x", 2);
            g.SetPartiePercent(9, 0.5);
            g.SetPartiePercent(-1, "0.5");
        }
    }
}
