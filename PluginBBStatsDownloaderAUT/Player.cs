using System.Collections.Generic;

namespace PluginBBStatsDownloaderAUT
{
    public class Player
    {
        private readonly Dictionary<string, int> _data = new Dictionary<string, int>();
        private readonly Dictionary<string, string> _datas = new Dictionary<string, string>();

        public Player(string name, string number)
        {
            Name = name;
            Number = number;
        }

        public string Name { get; set; }
        public string Number { get; set; }

        public void AddData(string stat, int value)
        {
            _data[stat] = value;
        }

        public void AddDataS(string stat, string value)
        {
            _datas[stat] = value;
        }

        public int GetData(string stat)
        {
            return _data.TryGetValue(stat, out int v) ? v : 0;
        }

        public string GetDataS()
        {
            return Number + "=" + string.Join(";", _datas.Values) + ",";
        }
    }
}
