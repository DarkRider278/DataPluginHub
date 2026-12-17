using System.Collections.Generic;

namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataSchedule
    {
        public List<EdataRound> Rounds { get; }

        public EdataSchedule()
        {
            Rounds = new List<EdataRound>();
        }

        public int FindRound(string id)
        {
            for (int i = 0; i < Rounds.Count; i++)
            {
                if (Rounds[i].Id == id)
                    return i;
            }

            return -1;
        }

        public int AddRound(string id, string name,string rtype)
        {
            Rounds.Add(new EdataRound(){Id=id,Name=name,RType = rtype});
            return Rounds.Count - 1;
        }
    }
}
