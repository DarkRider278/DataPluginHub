namespace PluginBBStatsDownloaderAUT
{
    public class Stats
    {
        public string Statname { get; set; }
        public string Team1 { get; set; }
        public string Team2 { get; set; }

        public Stats()
        {
        }

        public Stats(string name, string[] values)
        {
            Statname = name;
            Team1 = values[0];
            Team2 = values[1];
        }

        public string GetData()
        {
            return Statname.Replace(" ", "_") + "=" + Team1.Replace(" ", "#") + ";" + Team2.Replace(" ", "#") + ",";
        }
    }
}
