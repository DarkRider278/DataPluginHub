using System.Collections.Generic;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataRound
    {
        public string Id { get; set; }
        public string Name{get; set; }
        public string RType { get; set; }
        public List<EdataMatchDay> MatchDays;

        public EdataRound()
        {
            Name = "";
            Id = "";
            RType = "";
            MatchDays = new List<EdataMatchDay>();
        }

        public int FindMatchDay(string matchdayID)
        {
            for (int i = 0; i < MatchDays.Count; i++)
            {
                if (MatchDays[i].Id == matchdayID)
                    return i;
            }

            return -1;
        }

        public int AddMatchDay(string id, string name)
        {
            MatchDays.Add(new EdataMatchDay() { Id = id, Name = name });
            return MatchDays.Count - 1;
        }
    }
}