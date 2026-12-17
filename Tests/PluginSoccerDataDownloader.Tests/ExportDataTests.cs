using PluginSoccerDataDownloader.ExportData;
using Xunit;

namespace PluginSoccerDataDownloader.Tests
{
    public class ExportDataTests
    {
        [Fact]
        public void Schedule_AddAndFindRound()
        {
            var s = new EdataSchedule();
            Assert.Equal(-1, s.FindRound("r1"));
            Assert.Equal(0, s.AddRound("r1", "Round 1", "league"));
            Assert.Equal(1, s.AddRound("r2", "Round 2", "cup"));
            Assert.Equal(1, s.FindRound("r2"));
            Assert.Equal("cup", s.Rounds[1].RType);
        }

        [Fact]
        public void Round_AddAndFindMatchDay()
        {
            var r = new EdataRound();
            Assert.Empty(r.MatchDays);
            Assert.Equal(-1, r.FindMatchDay("m1"));
            Assert.Equal(0, r.AddMatchDay("m1", "Day 1"));
            Assert.Equal(0, r.FindMatchDay("m1"));
            Assert.Equal("Day 1", r.MatchDays[0].Name);
        }
    }
}
