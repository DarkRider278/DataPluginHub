using System.Collections.Generic;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataStats
    {
        public string TeamId { get; set; }
        public string PlayerId { get; set; }
        public List<EdataStat> Stats { get; }

        public EdataStats()
        {
            TeamId = PlayerId = "";
            Stats = new List<EdataStat>();
        }
    }
}
