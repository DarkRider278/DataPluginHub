using System.Collections.Generic;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataTeam
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Code { get; set; }
        public List<EdataPlayer> Players { get; }
        public List<EdataCoach> Coaches { get; }

        public EdataTeam()
        {
            Id = Name = Code = "";
            DisplayName = "";
            Players = new List<EdataPlayer>();
            Coaches = new List<EdataCoach>();
        }
    }
}