using System.Collections.Generic;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataStatList
    {
        public List<EdataStats> Statsdata { get; }
        public List<EdataStats> StatsdataTeam { get; }

        public string MatchDay { get; set; }
        public string MatchID { get; set; }

        public EdataStatList()
        {
            Statsdata = new List<EdataStats>();
            StatsdataTeam = new List<EdataStats>();
        }
    }
}
