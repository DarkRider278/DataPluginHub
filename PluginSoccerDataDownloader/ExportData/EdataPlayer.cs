namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataPlayer
    {
        public string Id { get; set; }
        public string FName { get; set; }
        public string LName { get; set; }
        public string NName { get; set; }
        public string Pos { get; set; }
        public string Nr { get; set; }

        public EdataPlayer()
        {
            Id = FName = LName = NName = Pos = Nr = "";
        }
    }
}
