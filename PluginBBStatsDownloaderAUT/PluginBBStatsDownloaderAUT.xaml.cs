using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Xml.Serialization;
using PluginInterface;

namespace PluginBBStatsDownloaderAUT
{
    public partial class BBStatsDownloaderAut : PluginBase
    {
        private readonly ObservableCollection<Stats> _stats;
        private readonly ObservableCollection<Leader> _leaders;

        private readonly List<Player> _p1;
        private readonly List<Player> _p2;
        private StatSettings _settings;

        private bool _exportfile = true;

        private readonly DispatcherTimer _updateTimer;

        public BBStatsDownloaderAut()
        {
            _pluginName = "BBSTATDLAUT";
            _description = "BB Stats Downloader";
            _stats = new ObservableCollection<Stats>();
            _leaders = new ObservableCollection<Leader>();
            _p1 = new List<Player>();
            _p2 = new List<Player>();
            _settings = CreateDefaultSettings();

            _updateTimer = new DispatcherTimer(DispatcherPriority.Background);
            _updateTimer.Interval = new TimeSpan(0, 0, 15);
            _updateTimer.Tick += Callback;

            InitializeComponent();
            DataContext = this;
        }

        public override void Init()
        {
            LoadSettings();
            wb_stat.ScriptErrorsSuppressed = true;
        }

        public override void Close()
        {
            _updateTimer.Stop();
        }

        public override string GetPluginInfo()
        {
            return "\n" + PluginName + ": " + Description + "\nGETDATA: TEAMSTAT, LDPOINT, LDREBOUNDS, LDASSISTS, LDBLOCKS, STATA, STATB\n";
        }

        public override string GetData(string para)
        {
            switch (para)
            {
                case "TEAMSTAT":
                    return string.Concat(_stats.Select(s => "\n" + s.GetData()));
                case "LDPOINT":
                    return JoinLines(LeaderGetData("Points"));
                case "LDREBOUNDS":
                    return JoinLines(LeaderGetData("Rebounds"));
                case "LDASSISTS":
                    return JoinLines(LeaderGetData("Assists"));
                case "LDBLOCKS":
                    return JoinLines(LeaderGetData("Blocks"));
                case "STATA":
                    return JoinLines(_p1.Select(p => p.GetDataS()));
                case "STATB":
                    return JoinLines(_p2.Select(p => p.GetDataS()));
            }
            return "";
        }

        private static string JoinLines(IEnumerable<string> lines)
        {
            return string.Concat(lines.Select(l => "\n" + l));
        }

        private void SendData(string typ, List<string> data)
        {
            OnDataTrigger(typ + "|" + JoinLines(data));
        }

        private void Callback(object sender, EventArgs e)
        {
            try
            {
                Update();
            }
            catch (Exception exception)
            {
                LogMessageError("Error on Callback: " + exception.Message);
            }
        }

        private string SettingsFile
        {
            get { return Path.Combine(_pluginPath ?? "", "StatSettings.xml"); }
        }

        private static StatSettings CreateDefaultSettings()
        {
            StatSettings s = new StatSettings();
            s.StatName.AddRange(new[]
            {
                "FG", "2P", "3P", "FT", "Rebounds (Off/Def)", "Assists", "Steals", "Blocks", "Turnovers", "Fouls",
                "Points/Paint", "2nd Chance Points", "Points/Turnovers", "Bench Points"
            });
            s.WebStatId.AddRange(new[]
            {
                "FieldGoalsMade#FieldGoalsAttempted", "TwoPointersMade#TwoPointersAttempted",
                "ThreePointersMade#ThreePointersAttempted", "FreeThrowsMade#FreeThrowsAttempted",
                "ReboundsTotal#ReboundsOffensive#ReboundsDefensive", "Assists", "Steals", "Blocks", "Turnovers",
                "FoulsPersonal", "PointsInThePaint", "PointsSecondChance", "PointsFromTurnovers", "BenchPoints"
            });
            s.LeaderName.AddRange(new[] { "Points", "Rebounds", "Assists", "Blocks" });
            s.WebLeaderId.AddRange(new[] { "Points", "ReboundsTotal", "Assists", "Blocks" });
            s.WebPStatId.AddRange(new[]
            {
                "Points", "FieldGoalsMade#FieldGoalsAttempted", "TwoPointersMade#TwoPointersAttempted",
                "ThreePointersMade#ThreePointersAttempted", "FreeThrowsMade#FreeThrowsAttempted", "ReboundsTotal",
                "Assists", "Steals", "Blocks", "Foul"
            });
            return s;
        }

        private void LoadSettings()
        {
            LogMessageInfo("Loading Stats Settings");
            _settings = CreateDefaultSettings();
            try
            {
                if (File.Exists(SettingsFile))
                {
                    using (FileStream fStream = new FileStream(SettingsFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        XmlSerializer xs = new XmlSerializer(typeof(StatSettings));
                        StatSettings loaded = (StatSettings)xs.Deserialize(fStream);
                        if (loaded.StatName.Count != loaded.WebStatId.Count || loaded.LeaderName.Count != loaded.WebLeaderId.Count)
                            throw new InvalidDataException("StatName/WebStatId and LeaderName/WebLeaderId must have the same number of entries");
                        _settings = loaded;
                    }
                }
                else
                {
                    SaveSettings();
                }
            }
            catch (Exception exc)
            {
                LogMessageError("Load Settings Exception, using defaults: " + exc.Message);
            }
        }

        private void SaveSettings()
        {
            try
            {
                using (FileStream fStream = new FileStream(SettingsFile, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
                {
                    XmlSerializer xs = new XmlSerializer(typeof(StatSettings));
                    xs.Serialize(fStream, _settings);
                }
            }
            catch (Exception exc)
            {
                LogMessageError("Save Settings Exception: " + exc.Message);
            }
        }

        public ObservableCollection<Stats> Stats
        {
            get { return _stats; }
        }

        public ObservableCollection<Leader> Leaders
        {
            get { return _leaders; }
        }

        /// <summary>Text between the next '>' and '<' after the id, or null if not found.</summary>
        private static string ExtractText(string src, string id)
        {
            int start = src.IndexOf(id, StringComparison.Ordinal);
            if (start < 0)
                return null;
            start = src.IndexOf(">", start, StringComparison.Ordinal);
            if (start < 0)
                return null;
            int end = src.IndexOf("<", start, StringComparison.Ordinal);
            if (end < 0)
                return null;
            return src.Substring(start + 1, end - start - 1);
        }

        /// <summary>
        /// One id: value. Two ids: made/attempted. Three ids: total (offensive/defensive). "-1" if the first id is missing.
        /// </summary>
        private static string ExtractValue(string src, string[] ids)
        {
            string v0 = ExtractText(src, ids[0]);
            if (v0 == null)
                return "-1";
            if (ids.Length == 2)
            {
                string v1 = ExtractText(src, ids[1]);
                return v1 != null ? v0 + "/" + v1 : v0;
            }
            if (ids.Length == 3)
            {
                string v1 = ExtractText(src, ids[1]);
                string v2 = v1 != null ? ExtractText(src, ids[2]) : null;
                return v2 != null ? v0 + " (" + v1 + "/" + v2 + ")" : v0;
            }
            return v0;
        }

        private static string[] GetValues(string stat1, string stat2, string id)
        {
            string[] ids = id.Split(new[] { "#" }, StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length == 0)
                return new[] { "-1", "-1" };
            return new[] { ExtractValue(stat1, ids), ExtractValue(stat2, ids) };
        }

        private static string GetSubString(string scr, string start, string end)
        {
            int s = scr.IndexOf(start, StringComparison.Ordinal);
            if (s < 0)
                return "";
            s = scr.IndexOf(">", s, StringComparison.Ordinal);
            if (s < 0)
                return "";
            int e = scr.IndexOf(end, s + 1, StringComparison.Ordinal);
            return e > -1 ? scr.Substring(s + 1, e - s - 1) : scr.Substring(s + 1);
        }

        private void btn_update_Click(object sender, RoutedEventArgs e)
        {
            _exportfile = cb_exportfile.IsChecked == true;
            Update();
        }

        private static void SortByStat(List<Player> players, string stat)
        {
            // OrderBy is stable, equal values keep their order
            List<Player> sorted = players.OrderByDescending(p => p.GetData(stat)).ToList();
            players.Clear();
            players.AddRange(sorted);
        }

        private void FillPlayers(List<Player> target, string teamHtml)
        {
            target.Clear();
            foreach (string player in teamHtml.Split(new[] { "<tr class" }, StringSplitOptions.RemoveEmptyEntries))
            {
                Player p = GetPlayerData(player);
                if (p != null)
                    target.Add(p);
            }
        }

        private string ExportPath(string file)
        {
            return Path.Combine(tb_fileexportpath.Text, file);
        }

        private void Update()
        {
            _stats.Clear();
            _leaders.Clear();

            string data = "";
            try
            {
                data = wb_stat.Document.Body.InnerHtml;
            }
            catch (Exception exc)
            {
                LogMessageWarn("Can't get Webdata: " + exc.Message);
            }

            try
            {
                data = GetSubString(data, "<div class=\"box-score-wrap\">", "<footer>");
                string statplayer1 = GetSubString(data, "<div class=\"boxscorewrap team-0-bs\">", "</table>");
                string statplayer2 = GetSubString(data, "<div class=\"boxscorewrap team-1-bs\">", "</table>");
                string statteam1 = GetSubString(data, "<div class=\"team-stats team-0-ts\">", "<div class=\"box-score-title\">");
                string statteam2 = GetSubString(data, "<div class=\"team-stats team-1-ts\">", "<div class=\"box-score-title\">");
                string total1 = GetSubString(statplayer1, "<tr class=\"team-totals\">", "</tr>");
                string total2 = GetSubString(statplayer2, "<tr class=\"team-totals\">", "</tr>");
                for (int i = 0; i < _settings.WebStatId.Count; i++)
                {
                    string[] r = GetValues(total1, total2, _settings.WebStatId[i]);
                    if (r[0] == "-1" && r[1] == "-1")
                        r = GetValues(statteam1, statteam2, _settings.WebStatId[i]);
                    _stats.Add(new Stats(_settings.StatName[i], r));
                }

                FillPlayers(_p1, statplayer1);
                FillPlayers(_p2, statplayer2);
                if (_p1.Count > 6 && _p2.Count > 6)
                {
                    for (int j = 0; j < _settings.WebLeaderId.Count; j++)
                    {
                        string id = _settings.WebLeaderId[j];
                        SortByStat(_p1, id);
                        SortByStat(_p2, id);

                        for (int i = 0; i < 7; i++)
                        {
                            _leaders.Add(new Leader(_settings.LeaderName[j], (i + 1) + ".", _p1[i].Name, _p1[i].Number, _p1[i].GetData(id), _p2[i].Name, _p2[i].Number, _p2[i].GetData(id)));
                        }
                    }
                }
            }
            catch (Exception e)
            {
                LogMessageError("Parsing Error: " + e.Message);
            }

            try
            {
                List<string> export = _stats.Select(s => s.GetData()).ToList();
                if (_exportfile)
                    File.WriteAllLines(ExportPath("BBSTAT.txt"), export);
                SendData("TEAMSTAT", export);
                foreach (string s in _settings.LeaderName)
                {
                    export = LeaderGetData(s);
                    if (_exportfile)
                        File.WriteAllLines(ExportPath("LD" + s + ".txt"), export);
                    SendData(s, export);
                }
                export = _p1.Select(p => p.GetDataS()).ToList();
                if (_exportfile)
                    File.WriteAllLines(ExportPath("BBSTATTeam1.txt"), export);
                SendData("TEAM1STAT", export);
                export = _p2.Select(p => p.GetDataS()).ToList();
                if (_exportfile)
                    File.WriteAllLines(ExportPath("BBSTATTeam2.txt"), export);
                SendData("TEAM2STAT", export);
            }
            catch (Exception e)
            {
                LogMessageError("Export Error: " + e.Message);
            }
        }

        private Player GetPlayerData(string player)
        {
            string number = GetSubString(player, "_shirtNumber", "</span");
            string name = GetSubString(player, "_name", "</span").Trim();
            if (string.IsNullOrEmpty(name))
                return null;
            Player p = new Player(name, number);
            foreach (string s in _settings.WebLeaderId)
            {
                int.TryParse(GetSubString(player, s, "</span"), out int value);
                p.AddData(s, value);
            }

            foreach (string s in _settings.WebPStatId)
            {
                string[] ids = s.Split(new[] { "#" }, StringSplitOptions.RemoveEmptyEntries);
                if (ids.Length == 0)
                    continue;
                string value = GetSubString(player, ids[0], "</span");
                if (ids.Length > 1)
                    value += "/" + GetSubString(player, ids[1], "</span");
                p.AddDataS(s, value);
            }

            return p;
        }

        private List<string> LeaderGetData(string typ)
        {
            return _leaders.Where(l => l.Name == typ).Select(l => l.GetData()).ToList();
        }

        private void btn_load_Click(object sender, RoutedEventArgs e)
        {
            wb_stat.Navigate(tb_web_stat.Text);
        }

        private void tb_web_stat_GotFocus(object sender, RoutedEventArgs e)
        {
            gr_stat.Visibility = Visibility.Visible;
        }

        private void tb_web_stat_LostFocus(object sender, RoutedEventArgs e)
        {
            gr_stat.Visibility = Visibility.Hidden;
        }

        private void cb_autoupdate_Checked(object sender, RoutedEventArgs e)
        {
            _exportfile = cb_exportfile.IsChecked == true;
            _updateTimer.Start();
        }

        private void cb_autoupdate_Unchecked(object sender, RoutedEventArgs e)
        {
            _updateTimer.Stop();
        }
    }
}
