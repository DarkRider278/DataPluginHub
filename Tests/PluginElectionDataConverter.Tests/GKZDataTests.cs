using System;
using System.Collections.Generic;
using Xunit;

namespace PluginElectionDataConverter.Tests
{
    public class GKZDataTests
    {
        [Fact]
        public void StringAdders_ParseOrTreatInvalidAsZero()
        {
            var g = new GKZData("70100", "Test");
            g.AddWb("100");
            g.AddWb("");
            g.AddWb("abc");
            g.AddAbg("60");
            g.AddInvalid("3");
            g.AddValid("57");
            g.AddParties(0, "10");
            g.AddParties(0, "x");
            Assert.Equal(100, g.Eligiblevoters);
            Assert.Equal(60, g.Submitted);
            Assert.Equal(3, g.Invalid);
            Assert.Equal(57, g.Valid);
            Assert.Equal(10, g.GetParties(0));
        }

        [Fact]
        public void AddParties_StringOutOfRange_IsIgnored()
        {
            var g = new GKZData("70100", "Test", 2);
            g.AddParties(5, "10");
            g.AddParties(-1, "10");
            Assert.Equal(0, g.GetParties(0));
            Assert.Equal(0, g.GetParties(1));
        }

        [Fact]
        public void ClearData_ResetsAllValues()
        {
            var g = new GKZData("70100", "Test", 3);
            g.AddWb(5); g.AddAbg(4); g.AddInvalid(1); g.AddValid(3); g.AddParties(2, 3);
            g.ClearData();
            Assert.Equal(0, g.Eligiblevoters + g.Submitted + g.Invalid + g.Valid + g.GetParties(2));
        }

        [Fact]
        public void GetLine_Short_HasFixedLayout()
        {
            var g = new GKZData("70100", "Test");
            g.AddWb(1234); g.AddAbg(567); g.AddInvalid(8); g.AddValid(559); g.AddParties(1, 42);
            string line = g.GetLine(0);
            string stamp = DateTime.Now.ToString("yyMM");
            Assert.Equal(1 + 4 + 5 + 4 * 7 + 12 * 7, line.Length);
            Assert.StartsWith("C" + stamp + "70100" + "0001234" + "0000567" + "0000008" + "0000559", line);
            Assert.EndsWith("0000000" + "0000042" + new string('0', 10 * 7), line);
        }

        [Fact]
        public void GetLine_Long_HasFixedLayout()
        {
            var g = new GKZData("70100", "Test");
            string line = g.GetLine(1);
            Assert.StartsWith("70100" + DateTime.Now.ToString("yyyyMM") + "0000000", line);
            Assert.Equal(5 + 6 + 7 + 7 + 14 + 3 * 7 + 12 * 7, line.Length);
        }

        [Theory]
        [InlineData("701", "70100")]
        [InlineData("709", "70900")]
        [InlineData("5", "CCCCC")]
        public void ShortGid_IsMappedToDistrictCode(string gid, string expected)
        {
            var g = new GKZData(gid, "Test");
            Assert.StartsWith(expected, g.GetDisplay(new List<string>()));
        }

        [Fact]
        public void GetDisplay_ListsPartyNamesAndFillsMissingOnesEmpty()
        {
            var g = new GKZData("70100", "Wien", 3);
            g.AddWb(10); g.AddAbg(8); g.AddInvalid(1); g.AddValid(7);
            g.AddParties(0, 4); g.AddParties(2, 3);
            Assert.Equal("70100;Wien;10;8;1;7;A;4;B;0;;3", g.GetDisplay(new List<string> { "A", "B" }));
        }
    }
}
