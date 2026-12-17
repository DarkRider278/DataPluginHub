namespace PluginBBStatsDownloaderAUT
{
    public class Leader
    {
        public Leader(string name, string place, string t1n, string t1nr, int t1v, string t2n, string t2nr, int t2v)
        {
            Name = name;
            Place = place;
            if (t1v > 0)
            {
                Team1Name = t1n;
                Team1Number = t1nr;
                Team1Value = t1v.ToString();
            }
            else
            {
                Team1Name = "";
                Team1Number = "";
                Team1Value = "";
            }

            if (t2v > 0)
            {
                Team2Name = t2n;
                Team2Number = t2nr;
                Team2Value = t2v.ToString();
            }
            else
            {
                Team2Name = "";
                Team2Number = "";
                Team2Value = "";
            }
        }

        public string Name { get; set; }
        public string Place { get; set; }
        public string Team1Name { get; set; }
        public string Team1Number { get; set; }
        public string Team1Value { get; set; }
        public string Team2Name { get; set; }
        public string Team2Number { get; set; }
        public string Team2Value { get; set; }

        public string GetData()
        {
            return Place + "=" + Team1Name.Replace(" ", "_") + ";" + Team1Number + ";" + Team1Value + ";" + Team2Name.Replace(" ", "_") + ";" + Team2Number + ";" + Team2Value + ",";
        }
    }
}
