using System;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataMatch
    {
        public string Id { get; set; }
        public string NameH { get; set; }
        public string NameA { get; set; }
        public string IdH { get; set; }
        public string IdA { get; set; }
        public  DateTime StartTime { get; set; }
        public string Status { get; set; }
        public int ScoreH { get; set; }
        public int ScoreA { get; set; }

        public string City { get; set; }
        public string Stadium { get; set; }

        public EdataMatch()
        {
            Id = NameA = NameH = IdA = IdH = Status =  "";
            ScoreA = ScoreH = -1;
            StartTime = new DateTime();
            City = Stadium = "";
        }
    }
}
