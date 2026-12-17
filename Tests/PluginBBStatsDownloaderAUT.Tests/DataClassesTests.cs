using Xunit;

namespace PluginBBStatsDownloaderAUT.Tests
{
    public class DataClassesTests
    {
        [Fact]
        public void Player_GetData_ReturnsZeroForUnknownStat()
        {
            var p = new Player("Max", "7");
            p.AddData("PTS", 12);
            Assert.Equal(12, p.GetData("PTS"));
            Assert.Equal(0, p.GetData("REB"));
        }

        [Fact]
        public void Player_AddData_OverwritesExistingValue()
        {
            var p = new Player("Max", "7");
            p.AddData("PTS", 1);
            p.AddData("PTS", 2);
            Assert.Equal(2, p.GetData("PTS"));
        }

        [Fact]
        public void Player_GetDataS_JoinsStringValuesInInsertionOrder()
        {
            var p = new Player("Max", "7");
            p.AddDataS("a", "x");
            p.AddDataS("b", "y");
            Assert.Equal("7=x;y,", p.GetDataS());
        }

        [Fact]
        public void Stats_GetData_ReplacesSpaces()
        {
            var s = new Stats("Field Goals", new[] { "Team One", "Team Two" });
            Assert.Equal("Field_Goals=Team#One;Team#Two,", s.GetData());
        }

        [Fact]
        public void Leader_GetData_FormatsBothTeams()
        {
            var l = new Leader("Points", "1", "Team One", "5", 30, "Team Two", "9", 28);
            Assert.Equal("1=Team_One;5;30;Team_Two;9;28,", l.GetData());
        }

        [Fact]
        public void Leader_ZeroValue_BlanksTheTeam()
        {
            var l = new Leader("Points", "2", "Team One", "5", 0, "Team Two", "9", 28);
            Assert.Equal("", l.Team1Name);
            Assert.Equal("", l.Team1Value);
            Assert.Equal("2=;;;Team_Two;9;28,", l.GetData());
        }
    }
}
