using System.Collections.Generic;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataMatchDay
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<EdataMatch> Matches;

        public EdataMatchDay()
        {
            Name = "";
            Id = "";
            Matches = new List<EdataMatch>();
        }
    }
}
