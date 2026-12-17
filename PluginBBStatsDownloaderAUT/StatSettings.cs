using System.Collections.Generic;

namespace PluginBBStatsDownloaderAUT
{
    public class StatSettings
    {
        public List<string> WebStatId { get; set; } = new List<string>();
        public List<string> StatName { get; set; } = new List<string>();
        public List<string> WebLeaderId { get; set; } = new List<string>();
        public List<string> LeaderName { get; set; } = new List<string>();
        public List<string> WebPStatId { get; set; } = new List<string>();
    }
}
