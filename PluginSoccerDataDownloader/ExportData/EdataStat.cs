namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataStat
    {
        public string Name { get; set; }
        public string Value { get; set; }
        public string Unit { get; set; }

        public EdataStat()
        {
            Name = Value = Unit = "";
        }
    }
}
