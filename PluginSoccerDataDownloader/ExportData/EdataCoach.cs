namespace PluginSoccerDataDownloader.ExportData
{
    public class EdataCoach
    {
        public string Id { get; set; }
        public string FName { get; set; }
        public string LName { get; set; }
        public string Role { get; set; }

        public EdataCoach()
        {
            Id = FName = LName = Role = "";
        }
    }
}
