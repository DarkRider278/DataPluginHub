using System.Collections.Generic;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataStanding
    {
        public List<EdataStandingItem> Table { get; }
        public int PlayDay { get; set; }

        public string Name { get; set; }

        public EdataStanding()
        {
            Table = new List<EdataStandingItem>();
            PlayDay = -1;
        }
    }

    public class EdataStandingItem
    {
        public int Rank { get; set; }
        public int Points { get; set; }
        public int Won { get; set; }
        public int Lost { get; set; }
        public int Draw { get; set; }
        public int Played { get; set; }
        public int GoalsFor { get; set; }
        public int GoalsAgain { get; set; }
        public int GoalsDiff { get; set; }
        public string TeamId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }

        public EdataStandingItem()
        {
            TeamId = Code = Name = "";
        }
    }

    public class EdataStandings
    {
        public  List<EdataStanding> Tables { get; }

        public EdataStandings()
        {
            Tables = new List<EdataStanding>();
        }
    }
}
