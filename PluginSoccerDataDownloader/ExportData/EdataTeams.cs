using System.Collections.Generic;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataTeams
    {
        public string CompId { get; set; }
        public string CompName { get; set; }
        public string Year { get; set; }
        public List<EdataTeam> Teams { get; }

        public EdataTeams()
        {
            CompId = Year = "";
            CompName = "";
            Teams = new List<EdataTeam>();
        }
    }
}
