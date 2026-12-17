using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CPLoader;
using GUIObj.Controls;
using GUIObj.Dialogs;
using HelpUtility;
using log4net;
using log4net.Appender;
using log4net.Layout;
using log4net.Repository.Hierarchy;
using Newtonsoft.Json;
using PluginInterface;
using PluginSoccerDataDownloader.Data;
using PluginSoccerDataDownloader.ExportData;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Timer = System.Timers.Timer;
using Path = System.IO.Path;

namespace PluginSoccerDataDownloader
{
    public partial class PluginSoccerDataDownloader : PluginBase
    {
        private const string RCompetitions = "redacted";
        private const string RCompetitionsSeason = "redacted";
        private const string RCompetitionsCal = "redacted";
        private const string RCompetitionsMatch = "redacted";
        private const string RTeamPlayer = "redacted";
        private const string RTeamStatMatch = "redacted";
        private const string RPlayerStatMatch = "redacted";
        private const string RTeamList = "redacted";
        private const string RCompetitionsRounds = "redacted";
        private const string RCompetitionsMatches = "redacted";
        private const string RPlayerStatSeason = "redacted";
        private const string RMatchLineup = "redacteds";
        private const string RCompetitionsStanding= "redacted";

        private const string RMatchPlaybyPlay = "redacted";

        private const string RDataPlayer = "redacted";

        readonly HttpClient _client = new HttpClient();
        private string _adress="";

        private string _dlcache;

        private string _seasonID;
        private string _seasonYear;

        private Datagl5DvX26OA _currentLive;

        private Data5pjUfENZ6F _teamA;
        private Data5pjUfENZ6F _teamB;

        private string _statTeam;
        private string _statPlayer;
        private string _statPbyP;
        private DatazPfFlKGqYK[] _statdataTeam;
        private DatazPfFlKGqYK[] _statdataPlayer;
        private Datax1QGESJhLZ[] _statdataPbyP;

        private readonly Timer _updateTimer;

        private CpLoader _exportCp;

        private delegate void UpdateDelegate();
        private delegate void UpdateVarDelegate(VarReturn vr);
        private delegate void UpdateEventDelegate(GameEvent ge);

        private readonly VarInfo _varinfo;
        private readonly EventInfo _eventinfo;

        private bool _showtestmsg;
        private bool _showincomemsg;
        private bool _exportjson;

        private volatile bool _updateisrunning;

        private IConnection _pushConnection;
        private IChannel _pushChannel;
        private AsyncEventingBasicConsumer _pushWorker;

        private string _pushMatchId;

        private static readonly ILog LogVar = LogManager.GetLogger("VAR");

        List<b6A3kItest> _additionalPlayer=new List<b6A3kItest>();

        public PluginSoccerDataDownloader()
        {
            _pluginName = "SOCCERDATA";
            _description = "SOCCER Daten Downloader";
            InitializeComponent();
            img_logo_comp.Tag = "";
            _client.DefaultRequestHeaders.CacheControl = CacheControlHeaderValue.Parse("no-cache");

            _updateTimer = new Timer(15000);
            _updateTimer.Elapsed += _updateTimer_Elapsed;

            _varinfo = new VarInfo();
            _eventinfo = new EventInfo();

            PatternLayout pl = new PatternLayout
            {
                ConversionPattern = "%date %message%newline"
            };
            pl.ActivateOptions();
            RollingFileAppender fa = new RollingFileAppender
            {
                File = "log\\Var.log",
                AppendToFile = true,
                Layout = pl,
                MaxSizeRollBackups = 5,
                MaximumFileSize = "5MB",
                RollingStyle = RollingFileAppender.RollingMode.Size,
                StaticLogFileName = true
            };
            fa.ActivateOptions();

            ((Logger)LogVar.Logger).AddAppender(fa);
        }

        private void _updateTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            if (_updateisrunning)
                LogMessageWarn("Update is in runstate->Skipping");
            else
            {
                Thread t = new Thread(UpdateStats)
                {
                    IsBackground = true
                };
                t.Start();
            }
        }
        #region PLUGIN STUFF
        public override void Init()
        {
            _dlcache = Path.Combine(".", _pluginPath, "DLCache");
            if (!Directory.Exists(_dlcache))
                Directory.CreateDirectory(_dlcache);
            if(img_logo_comp.Tag!=null)
                SetImage(img_logo_comp);

            _varinfo.Owner = Owner;
            _eventinfo.Owner = Owner;
            var desktopWorkingArea = SystemParameters.WorkArea;
            _varinfo.Left = desktopWorkingArea.Right - _varinfo.Width - 5;
            _varinfo.Top = desktopWorkingArea.Bottom - _varinfo.Height - 5;

            _eventinfo.Top= desktopWorkingArea.Bottom - _eventinfo.Height - 5;
            _eventinfo.Left = 0;

            
        }

        private void SetStatTableTeam()
        {
            ct_team_stats.Rows=0;
            foreach (string item in lb_stats_team.Items)
            {
                var s = item.Split(new[] { "|" }, StringSplitOptions.None);
                if (s.Length < 2)
                    continue;
                ct_team_stats.AddRow();
                ct_team_stats.SetData(0,s[1]);
            }
        }

        private void SetStatTablePlayer()
        {
            bool altcolor = false;
            List<CustomTableHeader> headers =new List<CustomTableHeader>(ct_player_stats.Headers);
            headers.RemoveRange(4, ct_player_stats.Headers.Count-4);
            foreach (string item in lb_stats_player.Items)
            {
                var s = item.Split(new[] { "|" }, StringSplitOptions.None);
                if (s.Length < 2)
                    continue;
                CustomTableHeader cth = new CustomTableHeader(s[1]);
                
                switch (s[1])
                {
                    case "GOAL":
                        cth.HeaderColor = Color.FromRgb(0x17, 0xFF, 0x00);
                        break;
                    case "YC":
                        cth.HeaderColor = Color.FromRgb(0xFF, 0xFF, 0x00);
                        break;
                    case "RC":
                        cth.HeaderColor = Color.FromRgb(0xFF, 0x0, 0x00);
                        break;
                    case "ATToT":
                        cth.HeaderColor = Color.FromRgb(0x00, 0x4F, 0xF7);
                        break;
                    case "OFF":
                        cth.HeaderColor = Color.FromRgb(0x97, 0x1e, 0xc5);
                        break;
                    default:
                        cth.HeaderColor = altcolor?Color.FromRgb(0xFF, 0xFF, 0xFF): Color.FromRgb(0, 0, 0);
                        altcolor = !altcolor;
                        break;
                }
                headers.Add(cth);
                
            }

            ct_player_stats.Headers = headers;
        }

        private void BuildCpExport()
        {
            _exportCp = new CpLoader
            {
                DataPath = tb_path_export.Text,
                DataFile = "GAME.cp",
                Name = "football",
                Version = 257,
                PrintFormat = "C73.FMT"
            };
            string statv = "";
            foreach (string item in lb_stats_player.Items)
            {
                var s = item.Split(new[] { "|" }, StringSplitOptions.None);
                if (s.Length > 1)
                    statv = statv + ";" + s[1];
            }

            _exportCp.AddTable("statind",
                ("Game;TC;TID;Team;Nr;ID;Name" + statv).Split(new[] { ";" },
                    StringSplitOptions.None));
            statv = "";
            foreach (string item in lb_stats_team.Items)
            {
                var s = item.Split(new[] { "|" }, StringSplitOptions.None);
                if (s.Length > 1)
                    statv = statv + ";" + s[1];
            }
            _exportCp.AddTable("statteam",
                ("Game;TC;TID;Team" + statv).Split(
                    new[] { ";" }, StringSplitOptions.None));
            _exportCp.AddTable("Score",
                "Game;TC;TID;Team;HT;Min;Nr;ID;Name;Zusatz".Split(new[] { ";" }, StringSplitOptions.None));
            _exportCp.AddTable("Cards",
                "Game;TC;TID;Team;Per;Min;Nr;ID;Name;Kind".Split(new[] { ";" }, StringSplitOptions.None));
        }

        public override void SetSettings(List<string> setting)
        {
            base.SetSettings(setting);
            
            foreach (string s in setting)
            {
                string[] s2 = s.Split(new[] { "==" }, StringSplitOptions.None);
                switch (s2[0])
                {
                    case "stats_team":
                        string[] st = s2[1].Split(new[] { ";" }, StringSplitOptions.RemoveEmptyEntries);
                        lb_stats_team.Items.Clear();
                        foreach (string s1 in st)
                        {
                            lb_stats_team.Items.Add(s1);
                        }
                        break;
                    case "stats_player":
                        st = s2[1].Split(new[] { ";" }, StringSplitOptions.RemoveEmptyEntries);
                        lb_stats_player.Items.Clear();
                        foreach (string s1 in st)
                        {
                            lb_stats_player.Items.Add(s1);
                        }
                        break;
                    case "com_logo":
                        img_logo_comp.Tag = s2[1];
                        break;
                    case "stats_season":
                        tb_stat_season_player.Text = s2[1];
                        break;
                }
            }
        }

        public override List<string> GetSettings()
        {
            List<string> ls=base.GetSettings();
            string st = "";
            foreach (string o in lb_stats_team.Items)
            {
                st = st + o + ";";
            }
            ls.Add(string.Format("{0}=={1}", "stats_team", st));
            st = "";
            foreach (string o in lb_stats_player.Items)
            {
                st = st + o + ";";
            }
            ls.Add(string.Format("{0}=={1}", "stats_player", st));
            ls.Add(string.Format("{0}=={1}", "com_logo", Path.GetFileName(img_logo_comp.Tag.ToString())));
            ls.Add(string.Format("{0}=={1}", "stats_season", tb_stat_season_player.Text));
            return ls;
        }

        public override void Close()
        {
            _updateTimer.Stop();
            _updateTimer.Dispose();
            ClosePush();
            _client.Dispose();
            _varinfo.Close();
            _eventinfo.Close();
            base.Close();
        }

        public override string GetPluginInfo()
        {
            return "\nPlugin: " + PluginName + "\n\nDescription:\nLoads soccer match, team, player and standing data from the data service, " +
                   "exports it as XML/CSV/CP files and shows VAR and game events received via push service.\n\n" +
                   "External Commands:\nnone";
        }

        private void btn_stat_add_Click(object sender, RoutedEventArgs e)
        {
            if (tb_stat_player_add.Text == "")
                return;
            if (!tb_stat_player_add.Text.Contains('|'))
            {
                LogMessageWarn("Stat entry needs the format Name|Header");
                return;
            }
            lb_stats_player.Items.Add(tb_stat_player_add.Text);
            SetStatTablePlayer();
        }

        private void Btn_stat_team_add_Click(object sender, RoutedEventArgs e)
        {
            if (tb_stat_team_add.Text == "")
                return;
            if (!tb_stat_team_add.Text.Contains('|'))
            {
                LogMessageWarn("Stat entry needs the format Name|Header");
                return;
            }
            lb_stats_team.Items.Add(tb_stat_team_add.Text);
            SetStatTableTeam();
        }

        private void UpdateStats()
        {
            try
            {
                _updateisrunning = true;
                LogMessageInfo("Starting Update...");
                var response = _client.GetAsync(_statTeam).Result;
                string content = response.Content.ReadAsStringAsync().Result;
                _statdataTeam = JsonConvert.DeserializeObject<DatazPfFlKGqYK[]>(content);


                response = _client.GetAsync(_statPlayer).Result;
                content = response.Content.ReadAsStringAsync().Result;
                _statdataPlayer = JsonConvert.DeserializeObject<DatazPfFlKGqYK[]>(content);

                response = _client.GetAsync(_statPbyP).Result;
                content = response.Content.ReadAsStringAsync().Result;
                _statdataPbyP = JsonConvert.DeserializeObject<Datax1QGESJhLZ[]>(content);

                if (_statdataTeam == null || _statdataPlayer == null || _statdataPbyP == null)
                    LogMessageWarn("Update skipped: stat data is NULL");
                else if (Dispatcher.CheckAccess())
                {
                    UpdateGuiExport();
                }
                else
                {
                    Dispatcher.Invoke(new UpdateDelegate(UpdateGuiExport));
                }

               
                LogMessageInfo("...End Update");
            }
            catch (Exception e)
            {
                LogMessageError("Update failed",e,true);
            }
            _updateisrunning = false;
        }

        private void UpdateGuiExport()
        {
            try
            {
                int col = 1;
                int row;
                string gh = "0", ga = "0";
                string time = "";
                foreach (DatazPfFlKGqYK stat in _statdataTeam)
                {
                    if (stat.J9MLCp6lNV == _currentLive.MvH9mRgupX.Kxb7uPDKf0)
                    {
                        col = 1;
                    }
                    if (stat.J9MLCp6lNV == _currentLive.Q2GWuDclRP.Kxb7uPDKf0)
                    {
                        col = 2;
                    }

                    foreach (mcOR4namdk statistic in stat.SsMWHmkazn)
                    {
                        row = GetTeamStatRow(statistic.G4Pzknee2I);
                        if (row != -1)
                        {
                            ct_team_stats.SetData(row, col, statistic.mZErow2drn);
                        }

                        if (statistic.G4Pzknee2I == "goals")
                        {
                            if (col == 1)
                                gh = statistic.mZErow2drn;
                            else
                                ga = statistic.mZErow2drn;
                        }

                        if (statistic.G4Pzknee2I == "played_time")
                        {
                            time = statistic.gt3pYn7TGZ.LrcuPEVmk1.Replace("'", " : ").Replace("\"", "");
                        }
                    }
                }

                lbl_match_status.Content = gh + " : " + ga;
                lbl_match_time.Content = time;

                if (_additionalPlayer.Count > 0)
                {
                    foreach (b6A3kItest player in _additionalPlayer)
                    {
                        row = ct_player_stats.FindFirstRow(player.ktyo1lPn4Y.a85AYZPOTlS, "ID");
                        if (row == -1)
                        {
                            ct_player_stats.AddRow();
                            ct_player_stats.SetData("Team", _currentLive.MvH9mRgupX.Kxb7uPDKf0==player.ktyo1lPn4Y.WN18BrRLbb?_currentLive.MvH9mRgupX.BpowuE4HRY: _currentLive.Q2GWuDclRP.Kxb7uPDKf0 == player.ktyo1lPn4Y.WN18BrRLbb ? _currentLive.Q2GWuDclRP.BpowuE4HRY :"XXX");
                            ct_player_stats.SetData("Nr",player.QsjYN0R0d5);
                            ct_player_stats.SetData("Name", player.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7);
                            ct_player_stats.SetData("ID", player.ktyo1lPn4Y.a85AYZPOTlS);
                        }
                    }
                }
                foreach (DatazPfFlKGqYK stat in _statdataPlayer)
                {

                    row = ct_player_stats.FindFirstRow(stat.kKVUbuIcaq, "ID");
                    foreach (mcOR4namdk statistic in stat.SsMWHmkazn)
                    {
                        col = GetPlayerStatCol(statistic.G4Pzknee2I);
                        if (row != -1 && col != -1)
                        {
                            ct_player_stats.SetData(row, col, statistic.mZErow2drn);
                        }
                    }
                }

                ExportCpFile();
            }
            catch (Exception e)
            {
                LogMessageError("GUI Update",e);
            }
        }

        private void Ct_team_stats_AfterLoad()
        {
            SetStatTableTeam();
        }

        private void Ct_player_stats_AfterLoad()
        {
            SetStatTablePlayer();
        }

        private void Cb_autoupdate_Click(object sender, RoutedEventArgs e)
        {
            if (cb_autoupdate.IsChecked == true)
            {
                if (_currentLive == null)
                {
                    cb_autoupdate.IsChecked = false;
                    return;
                }
                BuildCpExport();
                _updateisrunning = false;
                SetRequestDefaults();
                _statTeam = _adress + string.Format(RTeamStatMatch, _currentLive.k1ijhwtzDU);
                _statPlayer = _adress + string.Format(RPlayerStatMatch, _currentLive.k1ijhwtzDU);
                _statPbyP = _adress + string.Format(RMatchPlaybyPlay, _currentLive.k1ijhwtzDU);
                LogMessageInfo(_statTeam);
                btn_choose_game.IsEnabled = false;
                btn_update.IsEnabled = false;
                _updateTimer.Start();
            }
            else
            {
                _updateTimer.Stop();
                btn_choose_game.IsEnabled = true;
                btn_update.IsEnabled = true;

            }
        }

        #endregion

        #region API
        private void SetRequestDefaults()
        {
            _client.DefaultRequestHeaders.Remove("Ocp-Apim-Subscription-Key");
            string k = "";
            if (rb_key_1.IsChecked == true)
                k = tb_key_1.Text;
            if (rb_key_2.IsChecked == true)
                k = tb_key_2.Text;
            if (rb_key_3.IsChecked == true)
                k = tb_key_3.Text;
            if (rb_key_4.IsChecked == true)
                k = tb_key_4.Text;
            _client.DefaultRequestHeaders.Add("Ocp-Apim-Subscription-Key", k);
            if (rb_address_1.IsChecked == true)
                _adress = tb_address_1.Text;
            if (rb_address_2.IsChecked == true)
                _adress = tb_address_2.Text;
            if (rb_address_3.IsChecked == true)
                _adress = tb_address_3.Text;
        }

        private void SetCompdata()
        {
            _seasonID = tb_competition_id.Text;
            _seasonYear = tb_competition_year.Text;
        }

        private void Tb_competition_id_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            SetRequestDefaults();
            try
            {
                var uri = _adress+RCompetitions;

                var response = _client.GetAsync(uri).Result;
                string content = response.Content.ReadAsStringAsync().Result;
                Data3zJQVSlAht[] d =JsonConvert.DeserializeObject<Data3zJQVSlAht[]>(content);

                if (d != null)
                {
                    Array.Sort(d, ComparisonCompetitionString);

                    ListWindow lw = new ListWindow(false);

                    // ReSharper disable once CoVariantArrayConversion
                    lw.AddValues(d);
                    if (lw.ShowDialog() == true)
                    {
                        int i = lw.FirstIndex;
                        if (i < 0)
                            return;
                        tb_competition_id.Text = d[i].iNgVduHGDI;
                        lbl_competition_id.Content = d[i].e5MJeRtWVr.uDebeBN0AL.W1Tc2VuuX7;
                        DownloadLogo(d[i].XI5SExWVFu.Hy3RWlTFEh, img_logo_comp);
                    }
                }
                else
                    LogMessageWarn("Competition List should no be NULL");
            }
            catch (Exception exception)
            {
                LogMessageError("Error Get Competition",exception);
            }
        }

        private async void DownloadLogo(string url, Image img)
        {
            if(string.IsNullOrEmpty(url))
                return;
            url = url.Replace(".svg", ".png");
            string file = Path.Combine(_dlcache,Path.GetFileName(url));
            img.Tag = file;
            try
            {
                if (!File.Exists(file))
                {
                    byte[] data = await _client.GetByteArrayAsync(url);
                    string tmp = file + ".tmp";
                    await File.WriteAllBytesAsync(tmp, data);
                    File.Move(tmp, file, true);
                }
                img.Source = new BitmapImage(new Uri(file));
            }
            catch (Exception exception)
            {
                LogMessageError("Download logo " + url, exception);
            }
        }

        private void SetImage(Image img)
        {
            string file = Path.Combine(_dlcache, Path.GetFileName(img.Tag.ToString()));
            if (File.Exists(file))
            {
                img.Source = new BitmapImage(new Uri(file));
                img.Tag = file;
            }
        }

        private int ComparisonCompetitionString(Data3zJQVSlAht x, Data3zJQVSlAht y)
        {
            return String.Compare(x.ToString(), y.ToString(), StringComparison.Ordinal);
        }

        private int ComparisonCompetitionYearString(DataUUIpayj59O x, DataUUIpayj59O y)
        {
            return String.Compare(y.ToString(), x.ToString(), StringComparison.Ordinal);
        }

        private int ComparisonPlaybyPlayTime(Datax1QGESJhLZ x, Datax1QGESJhLZ y)
        {
            if (x == null)
                return -1;
            if(y==null)
                return 1;
            if(x.QBhvYIaQYk.k2r5L4bn9Z> y.QBhvYIaQYk.k2r5L4bn9Z)
                return 1;
            if(x.QBhvYIaQYk.k2r5L4bn9Z<y.QBhvYIaQYk.k2r5L4bn9Z)
                return -1;
            if (x.QBhvYIaQYk.iwICngnRNj > y.QBhvYIaQYk.iwICngnRNj)
                return 1;
            if (x.QBhvYIaQYk.iwICngnRNj < y.QBhvYIaQYk.iwICngnRNj)
                return -1;
            if (x.QBhvYIaQYk.KdtEsokyUa > y.QBhvYIaQYk.KdtEsokyUa)
                return 1;
            if (x.QBhvYIaQYk.KdtEsokyUa < y.QBhvYIaQYk.KdtEsokyUa)
                return -1;
            return 0;

        }

        private void Tb_competition_year_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            SetRequestDefaults();
            SetCompdata();
            try
            {
                var uri = _adress + string.Format(RCompetitionsSeason,_seasonID);

                var response = _client.GetAsync(uri).Result;
                string content = response.Content.ReadAsStringAsync().Result;

                DataUUIpayj59O[] d = JsonConvert.DeserializeObject<DataUUIpayj59O[]>(content);

                if (d != null)
                {
                    Array.Sort(d, ComparisonCompetitionYearString);

                    ListWindow lw = new ListWindow(false);

                    // ReSharper disable once CoVariantArrayConversion
                    lw.AddValues(d);
                    if (lw.ShowDialog() == true)
                    {
                        int i = lw.FirstIndex;
                        if (i < 0)
                            return;
                        tb_competition_year.Text = d[i].tCrzh9Dyze;
                        lbl_competition_year.Content = d[i].ENLcMwZTQE;
                    }
                }
                else
                    LogMessageWarn("Competition season List should no be NULL");
            }
            catch (Exception exception)
            {
                LogMessageError("Error Get Competition Season",exception);
            }
        }

        private void Tb_path_export_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFolderDialog { InitialDirectory = tb_path_export.Text };
            if (dlg.ShowDialog() == true)
                tb_path_export.Text = dlg.FolderName;
        }

        private void Btn_choose_game_Click(object sender, RoutedEventArgs e)
        {
            SetRequestDefaults();
            SetCompdata();
            try
            {
                var uri = _adress + string.Format(RCompetitionsCal, _seasonID,_seasonYear,DateTime.Now.AddMonths(-4).ToString("yyyy-MM-dd"), DateTime.Now.AddMonths(2).ToString("yyyy-MM-dd"));

                var response = _client.GetAsync(uri).Result;
                string content = response.Content.ReadAsStringAsync().Result;
                LogMessageInfo(uri);
                DataxMSDbNk1fT mc= JsonConvert.DeserializeObject<DataxMSDbNk1fT>(content);

                ListWindow lw = new ListWindow(false);

                string date;
                if (mc != null)
                {
                    // ReSharper disable once CoVariantArrayConversion
                    lw.AddValues(mc.data.ToArray());
                    if (lw.ShowDialog() == true)
                    {
                        int i = lw.FirstIndex;
                        if (i < 0)
                            return;
                        date = mc.data[i].FY58p1hIbq;
                    }
                    else
                    {
                        return;
                    }
                }
                else
                {
                    LogMessageWarn("Date list should no be NULL");
                    return;
                }

                uri = _adress + string.Format(RCompetitionsMatch, _seasonID, _seasonYear, date);
                response = _client.GetAsync(uri).Result;
                content = response.Content.ReadAsStringAsync().Result;
                LogMessageInfo(uri);
                Datagl5DvX26OA[] cm = JsonConvert.DeserializeObject<Datagl5DvX26OA[]>(content);
                lw = new ListWindow(false);
                if (cm != null)
                {
                    // ReSharper disable once CoVariantArrayConversion
                    lw.AddValues(cm);
                    if (lw.ShowDialog() == true)
                    {
                        int i = lw.FirstIndex;
                        if (i < 0)
                            return;
                        _currentLive = cm[i];
                        LogMessageInfo("Match ID: " + _currentLive.k1ijhwtzDU);
                        tb_push_matchid.Text = _currentLive.k1ijhwtzDU;
                        lbl_match_a.Content = _currentLive.MvH9mRgupX.D1Gh7QfJoE.QSL9kb4qYw.W1Tc2VuuX7;
                        lbl_match_b.Content = _currentLive.Q2GWuDclRP.D1Gh7QfJoE.QSL9kb4qYw.W1Tc2VuuX7;
                        DownloadLogo(_currentLive.MvH9mRgupX.bCEJ54HzaV, img_match_a);
                        DownloadLogo(_currentLive.Q2GWuDclRP.bCEJ54HzaV, img_match_b);
                        if (_currentLive.cOCslEAoyn == "FINISHED" || cm[i].cOCslEAoyn == "LIVE")
                        {
                            lbl_match_status.Content =
                                _currentLive.I3eaOib4yF.bRNvBsMcYh.home + " : " + _currentLive.I3eaOib4yF.bRNvBsMcYh.away;
                        }
                        else
                        {
                            lbl_match_status.Content = _currentLive.cOCslEAoyn;
                        }

                        LogMessageInfo("Team ID: " + _currentLive.MvH9mRgupX.Kxb7uPDKf0 + " - " + _currentLive.Q2GWuDclRP.Kxb7uPDKf0);
                        LogMessageInfo("Get Teamdata....");
                        uri = _adress + string.Format(RTeamPlayer, _seasonID, _seasonYear, _currentLive.MvH9mRgupX.Kxb7uPDKf0);
                        response = _client.GetAsync(uri).Result;
                        content = response.Content.ReadAsStringAsync().Result;
                        LogMessageInfo(uri);

                        _teamA = JsonConvert.DeserializeObject<Data5pjUfENZ6F>(content);
                        uri = _adress + string.Format(RTeamPlayer, _seasonID, _seasonYear, _currentLive.Q2GWuDclRP.Kxb7uPDKf0);
                        response = _client.GetAsync(uri).Result;
                        content = response.Content.ReadAsStringAsync().Result;
                        LogMessageInfo(uri);
                        _teamB = JsonConvert.DeserializeObject<Data5pjUfENZ6F>(content);

                        ct_team_stats.Headers[1].HeaderTitle = _currentLive.MvH9mRgupX.BpowuE4HRY;

                        ct_team_stats.Headers[2].HeaderTitle = _currentLive.Q2GWuDclRP.BpowuE4HRY;
                        ct_team_stats.UpdateHeader();
                        ct_player_stats.DeleteRows();
                        if (_teamA != null)
                            foreach (hDTX7cUC8U squad in _teamA.Ks3W2QnY9m)
                            {
                                foreach (b6A3kItest squadPlayer in squad.pqNLwRLQsL)
                                {
                                    if (squadPlayer.QsjYN0R0d5 > -1)
                                    {
                                        ct_player_stats.AddRow();
                                        ct_player_stats.SetData("Team", _currentLive.MvH9mRgupX.BpowuE4HRY);
                                        ct_player_stats.SetData("Nr", squadPlayer.QsjYN0R0d5);
                                        ct_player_stats.SetData("Name", squadPlayer.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7);
                                        ct_player_stats.SetData("ID", squadPlayer.ktyo1lPn4Y.a85AYZPOTlS);
                                    }
                                }
                            }

                        if (_teamB != null)
                            foreach (hDTX7cUC8U squad in _teamB.Ks3W2QnY9m)
                            {
                                foreach (b6A3kItest squadPlayer in squad.pqNLwRLQsL)
                                {
                                    if (squadPlayer.QsjYN0R0d5 > -1)
                                    {
                                        ct_player_stats.AddRow();
                                        ct_player_stats.SetData("Team", _currentLive.Q2GWuDclRP.BpowuE4HRY);
                                        ct_player_stats.SetData("Nr", squadPlayer.QsjYN0R0d5);
                                        ct_player_stats.SetData("Name", squadPlayer.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7);
                                        ct_player_stats.SetData("ID", squadPlayer.ktyo1lPn4Y.a85AYZPOTlS);
                                    }
                                }
                            }
                        _additionalPlayer.Clear();
                    }
                }
                else
                    LogMessageWarn("Game list should no be NULL");
            }
            catch (Exception exception)
            {
                LogMessageError("Error Get Game", exception,true);
            }
        }

        private void Btn_update_Click(object sender, RoutedEventArgs e)
        {
            if(_currentLive==null)
                return;
            SetRequestDefaults();
            _statTeam = _adress + string.Format(RTeamStatMatch, _currentLive.k1ijhwtzDU);
            _statPlayer = _adress + string.Format(RPlayerStatMatch, _currentLive.k1ijhwtzDU);
            _statPbyP = _adress + string.Format(RMatchPlaybyPlay, _currentLive.k1ijhwtzDU);
            LogMessageInfo(_statTeam);
            _updateisrunning = false;
            BuildCpExport();

            

            Thread t = new Thread(UpdateStats)
            {
                IsBackground = true
            };
            t.Start();
        }

        private string GetStatTrans(string statname)
        {
            foreach (string item in lb_stats_player.Items)
            {
                var s = item.Split(new[] { "|" }, StringSplitOptions.None);
                if (s.Length > 1 && s[0] == statname)
                {
                    return s[1];
                }
            }
            foreach (string item in lb_stats_team.Items)
            {
                var s = item.Split(new[] { "|" }, StringSplitOptions.None);
                if (s.Length > 1 && s[0] == statname)
                {
                    return s[1];
                }
            }
            return "";
        }

        private int GetTeamStatRow(string statname)
        {
            string s = GetStatTrans(statname);
            return ct_team_stats.FindFirstRow(s);
        }

        private int GetPlayerStatCol(string statname)
        {
            string s = GetStatTrans(statname);
            return ct_player_stats.GetHeaderIndex(s);
        }

        private b6A3kItest GetPlayerbyID(string id)
        {
            foreach (hDTX7cUC8U squad in _teamA.Ks3W2QnY9m)
            {
                foreach (b6A3kItest squadPlayer in squad.pqNLwRLQsL)
                {
                    if (squadPlayer.ktyo1lPn4Y.a85AYZPOTlS == id)
                        return squadPlayer;
                }
            }
            foreach (hDTX7cUC8U squad in _teamB.Ks3W2QnY9m)
            {
                foreach (b6A3kItest squadPlayer in squad.pqNLwRLQsL)
                {
                    if (squadPlayer.ktyo1lPn4Y.a85AYZPOTlS == id)
                        return squadPlayer;
                }
            }

            foreach (b6A3kItest player in _additionalPlayer)
            {
                if (player.ktyo1lPn4Y.a85AYZPOTlS == id)
                    return player;
            }

            b6A3kItest p = GetDatafromPlayer(id);
            if (p != null)
            {
                _additionalPlayer.Add(p);
                return p;
            }

            return new b6A3kItest();
        }

        private b6A3kItest GetDatafromPlayer(string id)
        {
            b6A3kItest p = new b6A3kItest();
            try
            {
                var response = _client.GetAsync(_adress + string.Format(RDataPlayer, id)).Result;
                string content = response.Content.ReadAsStringAsync().Result;
                RbkuKj1Poo[] d = JsonConvert.DeserializeObject<RbkuKj1Poo[]>(content);

                
                if (d.Length > 0)
                {
                    p.ktyo1lPn4Y = d[0];
                    p.QsjYN0R0d5 = int.Parse(p.ktyo1lPn4Y.kM3IndpfII);
                }
            }
            catch
            {
            }
            
            return p;
        }
        
        List<LineupExport> teamh = new List<LineupExport>(); 
        List<LineupExport> teama = new List<LineupExport>();

        private void Btn_dl_lineup_Click(object sender, RoutedEventArgs e)
        {

            try
            {
                string team1 = "SIDE=A,TEAM=";
                string team2 = "SIDE=B,TEAM=";
                teama.Clear();
                teamh.Clear();
                SetRequestDefaults();
                string uri = _adress + string.Format(RMatchLineup, _currentLive.k1ijhwtzDU);
                LogMessageInfo(uri);
                var response = _client.GetAsync(uri).Result;
                string content = response.Content.ReadAsStringAsync().Result;

                DataHyh88DjFAX lineup = JsonConvert.DeserializeObject<DataHyh88DjFAX>(content);

                lb_lineup_bench_h.Items.Clear();
                lb_lineup_bench_a.Items.Clear();

                ca_lineup_field_h.Children.Clear();
                ca_lineup_field_a.Children.Clear();
                int i = 1;
                if (lineup != null)
                {
                    team1 = team1 + lineup.VOM4grfY7P.trE8V01dKH.rY6LdOs6S7.QSL9kb4qYw.MFxAKyjFl8;
                    team2 = team2 + lineup.xFmw6DXMpU.trE8V01dKH.rY6LdOs6S7.QSL9kb4qYw.MFxAKyjFl8;
                    team1 = team1 + ",ID=" + lineup.VOM4grfY7P.trE8V01dKH.xl1hMwPjUy;
                    team2 = team2 + ",ID=" + lineup.xFmw6DXMpU.trE8V01dKH.xl1hMwPjUy;
                    
                    foreach (a7hzYQrx8u bench in lineup.VOM4grfY7P.ih27bfz1M9)
                    {
                        lb_lineup_bench_h.Items.Add(bench.iXaMiwLzlZ + " - " + bench.zoPFvnolFQ.ENOS55crmb);
                        team1 = team1 + string.Format(",R{0}={1}#{2}#{3}", i, bench.iXaMiwLzlZ, bench.oy6u7CWFKH, bench.zoPFvnolFQ.gzoGG0804U);
                        i++;
                    }
                    team1 = team1 + ",RCOUNT=" + (i - 1);
                    i = 1;
                    foreach (a7hzYQrx8u bench in lineup.xFmw6DXMpU.ih27bfz1M9)
                    {
                        lb_lineup_bench_a.Items.Add(bench.iXaMiwLzlZ + " - " + bench.zoPFvnolFQ.ENOS55crmb);
                        team2= team2 + string.Format(",R{0}={1}#{2}#{3}", i, bench.iXaMiwLzlZ, bench.oy6u7CWFKH,bench.zoPFvnolFQ.gzoGG0804U);
                        i++;
                    }

                    team2 = team2 + ",RCOUNT=" + (i - 1);

                    i = 1;
                    foreach (vBjlzEWuAY field in lineup.VOM4grfY7P.SnzDaj1X1P)
                    {
                        team1 = team1 + string.Format(",P{0}={1}#{2}#{3}", i, field.G74jUA3Rmz, field.sFsP5gyCGa, field.UC7Y0VFhfK.gzoGG0804U);
                        i++;
                        teamh.Add(new LineupExport(field.G74jUA3Rmz, field.UC7Y0VFhfK.A3r6gjZyr6.LtGFdNRjjz.MFxAKyjFl8, 1000 - field.yq29pcO2eK.x, field.yq29pcO2eK.y));
                        string name = field.G74jUA3Rmz + "\n" + field.UC7Y0VFhfK.A3r6gjZyr6.LtGFdNRjjz.MFxAKyjFl8;
                        Label l = new Label
                        {
                            Content = name,
                            FontSize = 30
                        };

                        ca_lineup_field_h.Children.Add(l);
                        Canvas.SetLeft(l, 1000-field.yq29pcO2eK.x);
                        Canvas.SetBottom(l, field.yq29pcO2eK.y);
                    }
                    team1 = team1 + ",PCOUNT=" + (i - 1);
                    i = 1;
                    foreach (vBjlzEWuAY field in lineup.xFmw6DXMpU.SnzDaj1X1P)
                    {
                        team2 = team2 + string.Format(",P{0}={1}#{2}#{3}", i, field.G74jUA3Rmz, field.sFsP5gyCGa, field.UC7Y0VFhfK.gzoGG0804U);
                        i++;
                        teama.Add(new LineupExport(field.G74jUA3Rmz, field.UC7Y0VFhfK.A3r6gjZyr6.LtGFdNRjjz.MFxAKyjFl8, 1000 - field.yq29pcO2eK.x, field.yq29pcO2eK.y));
                        string name = field.G74jUA3Rmz + "\n" + field.UC7Y0VFhfK.A3r6gjZyr6.LtGFdNRjjz.MFxAKyjFl8;
                        Label l = new Label
                        {
                            Content = name,
                            FontSize = 30
                        };

                        ca_lineup_field_a.Children.Add(l);
                        Canvas.SetLeft(l, 1000-field.yq29pcO2eK.x);
                        Canvas.SetBottom(l, field.yq29pcO2eK.y);
                    }
                    team2 = team2 + ",PCOUNT=" + (i - 1);
                }
                else
                {
                    LogMessageWarn("Lineup should no be NULL");
                }

                ca_lineup_field_h.UpdateLayout();
                ca_lineup_field_a.UpdateLayout();
                foreach (UIElement child in ca_lineup_field_h.Children)
                {
                    double d = Canvas.GetLeft(child);
                    Canvas.SetLeft(child, d - ((Label)child).ActualWidth / 2);
                }

                foreach (UIElement child in ca_lineup_field_a.Children)
                {
                    double d = Canvas.GetLeft(child);
                    Canvas.SetLeft(child, d - ((Label)child).ActualWidth / 2);
                }

                teamh.Sort(Comparison);
                teama.Sort(Comparison);

                i = 1;
                foreach (LineupExport export in teamh)
                {
                    team1 = team1 + string.Format(",PLAYER{0}={1}#{2}#{3}#{4}", i, export.nr, export.name, export.x, export.y);
                    i++;
                }

                i = 1;
                foreach (LineupExport export in teama)
                {
                    team2 = team2 + string.Format(",PLAYER{0}={1}#{2}#{3}#{4}", i, export.nr, export.name, export.x, export.y);
                    i++;
                }

                File.WriteAllText(Path.Combine(tb_path_export.Text,"teamexportH.team"),team1);
                File.WriteAllText(Path.Combine(tb_path_export.Text, "teamexportA.team"), team2);
            }
            catch (Exception exception)
            {
                LogMessageError("Get Lineup",exception);
            }
        }

        private int Comparison(LineupExport x, LineupExport y)
        {
            if (x == null)
            {
                if (y == null)
                {
                    return 0;
                }
                return 1;
            }

            if (y == null)
            {
                return -1;
            }

            if (x.y < y.y)
                return -1;

            if (x.y > y.y)
                return 1;

            if (x.x < y.x)
                return -1;
            return 1;
        }
        
        public record LineupExport(int nr, string name, int x, int y);

        #endregion

        #region  Export
        private void ExportCpFile()
        {
            try
            {
                _exportCp.ClearAllData();

                string tc = "A";
                string tid="", tname="";
                int row;
                List<string> data = new List<string>();
                foreach (DatazPfFlKGqYK stat in _statdataTeam)
                {
                    data.Clear();
                    if (stat.J9MLCp6lNV == _currentLive.MvH9mRgupX.Kxb7uPDKf0)
                    {
                        tc = "A";
                        tid = _currentLive.MvH9mRgupX.Kxb7uPDKf0;
                        tname = _currentLive.MvH9mRgupX.BpowuE4HRY;
                    }
                    if (stat.J9MLCp6lNV == _currentLive.Q2GWuDclRP.Kxb7uPDKf0)
                    {
                        tc = "B";
                        tid = _currentLive.Q2GWuDclRP.Kxb7uPDKf0;
                        tname = _currentLive.Q2GWuDclRP.BpowuE4HRY;
                    }
                    data.Add("1");
                    data.Add(tc);
                    data.Add(tid);
                    data.Add(tname);
                    for(int i=0;i<_exportCp.GetTableHeaderCount("statteam")-4;i++)
                    {
                        data.Add("0");
                    }
                    foreach (mcOR4namdk statistic in stat.SsMWHmkazn)
                    {
                        row = _exportCp.GetTableHeaderIndex("statteam", GetStatTrans(statistic.G4Pzknee2I));
                        if (row != -1)
                        {
                            data[row] = statistic.mZErow2drn;
                        }
                    }
                    _exportCp.AddData("statteam", data.ToArray());
                }
                foreach (DatazPfFlKGqYK stat in _statdataPlayer)
                {
                    b6A3kItest p = GetPlayerbyID(stat.kKVUbuIcaq);
                    if(p.QsjYN0R0d5==-1)
                        continue;
                    data.Clear();
                    if(stat.J9MLCp6lNV == _currentLive.MvH9mRgupX.Kxb7uPDKf0)
                    {
                        tc = "A";
                        tid = _currentLive.MvH9mRgupX.Kxb7uPDKf0;
                        tname = _currentLive.MvH9mRgupX.BpowuE4HRY;
                    }
                    if (stat.J9MLCp6lNV == _currentLive.Q2GWuDclRP.Kxb7uPDKf0)
                    {
                        tc = "B";
                        tid = _currentLive.Q2GWuDclRP.Kxb7uPDKf0;
                        tname = _currentLive.Q2GWuDclRP.BpowuE4HRY;
                    }

                    
                    data.Add("1");
                    data.Add(tc);
                    data.Add(tid);
                    data.Add(tname);
                    data.Add(p.QsjYN0R0d5.ToString());
                    data.Add(stat.kKVUbuIcaq);
                    data.Add(p.ktyo1lPn4Y.l82xo1hzRH);
                    for (int i = 0; i < _exportCp.GetTableHeaderCount("statind") - 7; i++)
                    {
                        data.Add("0");
                    }
                    foreach (mcOR4namdk statistic in stat.SsMWHmkazn)
                    {
                        row = _exportCp.GetTableHeaderIndex("statind", GetStatTrans(statistic.G4Pzknee2I));
                        if (row != -1)
                        {
                            data[row] = statistic.mZErow2drn;
                        }

                    }

                    _exportCp.AddData("statind", data.ToArray());
                }

                List<Datax1QGESJhLZ> pp = new List<Datax1QGESJhLZ>(_statdataPbyP);
                pp.Sort(ComparisonPlaybyPlayTime);
                foreach (Datax1QGESJhLZ playbyPlay in pp)
                {
                    data.Clear();
                    if (playbyPlay.T2drNaSj1D.OLqh6B0WHy.Kxb7uPDKf0 == _currentLive.MvH9mRgupX.Kxb7uPDKf0)
                    {
                        tc = "A";
                        tid = _currentLive.MvH9mRgupX.Kxb7uPDKf0;
                        tname = _currentLive.MvH9mRgupX.BpowuE4HRY;
                    }
                    if (playbyPlay.T2drNaSj1D.OLqh6B0WHy.Kxb7uPDKf0 == _currentLive.Q2GWuDclRP.Kxb7uPDKf0)
                    {
                        tc = "B";
                        tid = _currentLive.Q2GWuDclRP.Kxb7uPDKf0;
                        tname = _currentLive.Q2GWuDclRP.BpowuE4HRY;
                    }

                    data.Add("1");
                    data.Add(tc);
                    data.Add(tid);
                    data.Add(tname);
                    data.Add(playbyPlay.gyn3MRg9RV);
                    data.Add(playbyPlay.QBhvYIaQYk.k2r5L4bn9Z+"'"+(playbyPlay.QBhvYIaQYk.KdtEsokyUa>0?"+"+ playbyPlay.QBhvYIaQYk.KdtEsokyUa:""));
                    data.Add(GetPlayerbyID(playbyPlay.T2drNaSj1D.person.a85AYZPOTlS).QsjYN0R0d5.ToString());
                    data.Add(playbyPlay.T2drNaSj1D.person.a85AYZPOTlS);
                    data.Add(playbyPlay.T2drNaSj1D.person.l82xo1hzRH);
                    data.Add(playbyPlay.zwhhyyUV9l == "OWN" ? "ET":playbyPlay.zwhhyyUV9l== "PENALTY" ? "FE":"");

                    _exportCp.AddData("Score", data.ToArray());
                }

                _exportCp.SaveFile();
            }
            catch (Exception e)
            {
                LogMessageError("Export CP",e);
            }
        }

        private void Btn_dl_teams_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                EdataTeams teams = new EdataTeams();
                
                SetRequestDefaults();
                SetCompdata();

                teams.CompId = _seasonID;
                teams.Year = _seasonYear;
                teams.CompName = lbl_competition_id.Content.ToString();
                var uri = _adress + string.Format(RTeamList, _seasonID, _seasonYear);

                var response = _client.GetAsync(uri).Result;
                string content = response.Content.ReadAsStringAsync().Result;
                LogMessageInfo(uri);
                DataMrTVzp4jfa[] mc = JsonConvert.DeserializeObject<DataMrTVzp4jfa[]>(content);

                if (mc != null)
                    foreach (DataMrTVzp4jfa teamData in mc)
                    {
                        uri = _adress + string.Format(RTeamPlayer, _seasonID, _seasonYear, teamData.ok2skpZbXC);
                        response = _client.GetAsync(uri).Result;
                        content = response.Content.ReadAsStringAsync().Result;
                        LogMessageInfo(uri);
                        var team = JsonConvert.DeserializeObject<Data5pjUfENZ6F>(content);

                        EdataTeam eteam = new EdataTeam
                        {
                            Id = teamData.ok2skpZbXC,
                            Code = teamData.bVu9CqLe2f.BCeyVlYL0u.MFxAKyjFl8,
                            Name = teamData.bVu9CqLe2f.m0TkhhkdPG.MFxAKyjFl8,
                            DisplayName = teamData.bVu9CqLe2f.QSL9kb4qYw.MFxAKyjFl8
                        };

                        if (team != null)
                        {
                            foreach (q5X8ECIa7n coach in team.dMDjPwN4AI)
                            {
                                EdataCoach c = new EdataCoach
                                {
                                    Id = coach.CxDOQuQF7f.VhgvxK677G,
                                    FName = coach.CxDOQuQF7f.D1Gh7QfJoE.IaQc3T9EHI.W1Tc2VuuX7,
                                    LName = coach.CxDOQuQF7f.D1Gh7QfJoE.KM5nsRuUQL.W1Tc2VuuX7,
                                    Role = coach.RdqAEPQi4U
                                };
                                eteam.Coaches.Add(c);
                            }

                            foreach (hDTX7cUC8U squad in team.Ks3W2QnY9m)
                            {
                                foreach (b6A3kItest player in squad.pqNLwRLQsL)
                                {
                                    EdataPlayer p = new EdataPlayer
                                    {
                                        Id = player.ktyo1lPn4Y.a85AYZPOTlS,
                                        FName = player.ktyo1lPn4Y.c4DQ9f9VMQ.IaQc3T9EHI.W1Tc2VuuX7,
                                        LName = player.ktyo1lPn4Y.c4DQ9f9VMQ.KM5nsRuUQL.W1Tc2VuuX7
                                    };


                                    if (player.ktyo1lPn4Y.c4DQ9f9VMQ.KM5nsRuUQL.W1Tc2VuuX7 !=
                                        player.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7)
                                        p.NName = player.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7;
                                    p.Nr = player.QsjYN0R0d5.ToString();
                                    p.Pos = squad.uyQD70wqD6;
                                    eteam.Players.Add(p);
                                }
                            }

                            foreach (RbkuKj1Poo player in team.IkEs3MejhS)
                            {
                                EdataPlayer p = new EdataPlayer
                                {
                                    Id = player.a85AYZPOTlS,
                                    FName = player.c4DQ9f9VMQ.IaQc3T9EHI.W1Tc2VuuX7,
                                    LName = player.c4DQ9f9VMQ.KM5nsRuUQL.W1Tc2VuuX7
                                };

                                if (player.c4DQ9f9VMQ.KM5nsRuUQL.W1Tc2VuuX7 != player.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7)
                                    p.NName = player.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7;
                                p.Pos = player.sTm2BtYd14;
                                eteam.Players.Add(p);
                            }
                        }

                        teams.Teams.Add(eteam);
                        Thread.Sleep(200);
                    }
                else
                    LogMessageWarn("Team List should not be NULL");

                SerializeHelper.SaveXml(teams, Path.Combine(tb_path_export.Text, "Teams_" + _seasonID + "_" + _seasonYear + ".xml"));
                LogMessageInfo("Download Teams finish");
            }
            catch (Exception exception)
            {
                LogMessageError("Download Teams",exception);
            }
        }

        private void Btn_dl_schedule_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                EdataSchedule schedule = new EdataSchedule();

                SetRequestDefaults();
                SetCompdata();
                var uri = _adress + string.Format(RCompetitionsRounds, _seasonID, _seasonYear);

                var response = _client.GetAsync(uri).Result;
                string content = response.Content.ReadAsStringAsync().Result;
                LogMessageInfo(uri);
                DataMWEgTSp9sR[] rounds = JsonConvert.DeserializeObject<DataMWEgTSp9sR[]>(content);

                if (rounds != null)
                    foreach (DataMWEgTSp9sR round in rounds)
                    {
                        uri = _adress + string.Format(RCompetitionsMatches, _seasonID, _seasonYear, round.XV1PGSvxUb);

                        response = _client.GetAsync(uri).Result;
                        content = response.Content.ReadAsStringAsync().Result;
                        LogMessageInfo(uri);
                        Datagl5DvX26OA[] cm = JsonConvert.DeserializeObject<Datagl5DvX26OA[]>(content);

                        if (cm != null)
                            foreach (Datagl5DvX26OA match in cm)
                            {
                                var indexr = schedule.FindRound(match.wMh9z8Pfht.XV1PGSvxUb);
                                if (indexr < 0)
                                {
                                    indexr = schedule.AddRound(match.wMh9z8Pfht.XV1PGSvxUb,
                                        match.wMh9z8Pfht.mWcVYzzB2R.uDebeBN0AL.W1Tc2VuuX7, match.wMh9z8Pfht.LzhO5c58qL.QCIdadzluX);
                                }

                                var indexm = schedule.Rounds[indexr].FindMatchDay(match.OEJVEEVwwJ.IDvRUtrIAR);
                                if (indexm < 0)
                                {
                                    indexm = schedule.Rounds[indexr]
                                        .AddMatchDay(match.OEJVEEVwwJ.IDvRUtrIAR, match.OEJVEEVwwJ.D1Gh7QfJoE.A3YGUCnBBM.W1Tc2VuuX7);
                                }

                                EdataMatch m = new EdataMatch
                                {
                                    Id = match.k1ijhwtzDU,
                                    NameH = match.MvH9mRgupX.D1Gh7QfJoE.m0TkhhkdPG.W1Tc2VuuX7,
                                    NameA = match.Q2GWuDclRP.D1Gh7QfJoE.m0TkhhkdPG.W1Tc2VuuX7,
                                    IdH = match.MvH9mRgupX.Kxb7uPDKf0,
                                    IdA = match.Q2GWuDclRP.Kxb7uPDKf0,
                                    StartTime = match.kzKiQcIwfg.QE3l9Jr1Bw,
                                    Status = match.cOCslEAoyn,
                                    ScoreH = match.I3eaOib4yF.bRNvBsMcYh.home,
                                    ScoreA = match.I3eaOib4yF.bRNvBsMcYh.away,
                                    City = match.T1i0whMb81.HKJX7AMj2C.PwJI0UVKNy.uDebeBN0AL.W1Tc2VuuX7,
                                    Stadium = match.T1i0whMb81.p43gmu8CDF.a9rxVJV1cSva.W1Tc2VuuX7


                                };
                                schedule.Rounds[indexr].MatchDays[indexm].Matches.Add(m);
                                Thread.Sleep(200);
                            }
                        else
                            LogMessageWarn("Round Match list should be not NULL");
                    }
                else
                    LogMessageWarn("Round list should be not NULL");

                SerializeHelper.SaveXml(schedule, Path.Combine(tb_path_export.Text,"Schedule_"+_seasonID+"_"+_seasonYear+".xml"));
                LogMessageInfo("Download Schedule finish");
            }
            catch (Exception exception)
            {
                LogMessageError("Download Shedule",exception);
            }
        }

        private void Btn_dl_stat_season_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int offset = 0;

                EdataStatList slist = new EdataStatList();

                SetRequestDefaults();
                SetCompdata();
                int pc = 0;
                bool outofstat = false;
                while (true)
                {
                    var uri = _adress + string.Format(RPlayerStatSeason, _seasonID, _seasonYear, tb_stat_season_player.Text, offset);

                    var response = _client.GetAsync(uri).Result;
                    var content = response.Content.ReadAsStringAsync().Result;
                    LogMessageInfo(uri);

                    DatazPfFlKGqYK[] ps = JsonConvert.DeserializeObject<DatazPfFlKGqYK[]>(content);

                    if (ps != null)
                    {
                        foreach (DatazPfFlKGqYK stat in ps)
                        {
                            var addstat = false;
                            EdataStats s = new EdataStats
                            {
                                PlayerId = stat.kKVUbuIcaq,
                                TeamId = stat.J9MLCp6lNV
                            };
                            pc++;
                            foreach (mcOR4namdk statistic in stat.SsMWHmkazn)
                            {
                                if (statistic.mZErow2drn != "0" && statistic.mZErow2drn != "")
                                {
                                    addstat = true;
                                    EdataStat s2 = new EdataStat
                                    {
                                        Name = statistic.G4Pzknee2I,
                                        Value = statistic.mZErow2drn,
                                        Unit = statistic.cGCpm7dxUz
                                    };
                                    s.Stats.Add(s2);
                                }
                            }

                            if (addstat)
                                slist.Statsdata.Add(s);
                            else
                            {
                                LogMessageWarn("No Stat values " + pc);
                                outofstat = true;
                                break;
                            }
                        }

                        if (ps.Length < 500 || outofstat)
                            break;
                    }
                    else
                    {
                        LogMessageWarn("Download Season Stats should not be NULL");
                        break;
                    }
                    offset += 500;
                }

                SerializeHelper.SaveXml(slist, Path.Combine(tb_path_export.Text, "Stat_Season_" + _seasonID + "_" + _seasonYear + ".xml"));
                LogMessageInfo("Download Stats Season finish");
            }
            catch (Exception exception)
            {
                LogMessageError("Download Season Stats",exception);
            }
        }

        private void Btn_dl_teams_csv_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                List<string> output = new List<string> { "Team;Code;Country;Logo" };

                SetRequestDefaults();
                SetCompdata();

                var uri = _adress + string.Format(RTeamList, _seasonID, _seasonYear);

                var response = _client.GetAsync(uri).Result;
                string content = response.Content.ReadAsStringAsync().Result;
                LogMessageInfo(uri);
                DataMrTVzp4jfa[] mc = JsonConvert.DeserializeObject<DataMrTVzp4jfa[]>(content);

                if (mc != null)
                    foreach (DataMrTVzp4jfa teamData in mc)
                    {
                        output.Add(String.Format("{0};{1};{2};{3}", teamData.bVu9CqLe2f.m0TkhhkdPG.MFxAKyjFl8,
                            teamData.bVu9CqLe2f.BCeyVlYL0u.MFxAKyjFl8, teamData.bVu9CqLe2f.a49j4GafZbK.MFxAKyjFl8,
                            teamData.WZGQcFa6MG));
                    }

                File.WriteAllLines(Path.Combine(tb_path_export.Text, "Teams_" + _seasonID + "_" + _seasonYear + ".csv"), output);
                LogMessageInfo("Download Teams CSV finish");
            }
            catch (Exception exception)
            {
                LogMessageError("Download CSV",exception);
            }
        }

        private void Btn_dl_standing_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                EdataStanding slist = new EdataStanding();
                EdataStandings stands = new EdataStandings();
                SetRequestDefaults();
                SetCompdata();
                var uri = _adress + string.Format(RCompetitionsStanding, _seasonID, _seasonYear, cb_standing_type.SelectedItem);

                var response = _client.GetAsync(uri).Result;
                var content = response.Content.ReadAsStringAsync().Result;
                LogMessageInfo(uri);

                DataoED1O3wrIo[] ps = JsonConvert.DeserializeObject<DataoED1O3wrIo[]>(content);

                if (ps != null)
                    foreach (DataoED1O3wrIo stand in ps)
                    {
                        slist = new EdataStanding();
                        foreach (Datax7ia5EH8Vk item in stand.KOYLHw9Qpg)
                        {
                            
                            EdataStandingItem i = new EdataStandingItem
                            {
                                Code = item.pCdNnJ0o0n.U0J5A8OiXb,
                                Name = item.pCdNnJ0o0n.G3YnEhYHgT,
                                TeamId = item.pCdNnJ0o0n.ok2skpZbXC,
                                Draw = item.hYRpUR3mS7,
                                GoalsAgain = item.kzseWBsSiO,
                                GoalsFor = item.EEwTkyNXD3,
                                Lost = item.rt6LKkX2RP,
                                Played = item.jcSAlFlymp,
                                Points = item.PasjPv9av4,
                                Rank = item.yD3FvRvCLi,
                                Won = item.EosnlKfrSs,
                                GoalsDiff = item.g72oZuCjYm
                            };
                            slist.Table.Add(i);
                            if (item.jcSAlFlymp > slist.PlayDay)
                                slist.PlayDay = item.jcSAlFlymp;
                        }

                        slist.Name = stand.TcTszaOpXf.Cu9oJa8nPQ.LtGFdNRjjz.W1Tc2VuuX7;
                        stands.Tables.Add(slist);
                    }
                else
                    LogMessageWarn("Standing List should not be NULL");

                SerializeHelper.SaveXml(stands, Path.Combine(tb_path_export.Text, "Standing_" + _seasonID + "_" + _seasonYear + ".xml"));
                LogMessageInfo("Download Standing finish");
            }
            catch (Exception exception)
            {
                LogMessageError("Download Standing",exception);
            }
        }

        
        #endregion

        #region VAR
        private void Btn_pushtest_Click(object sender, RoutedEventArgs e)
        {
            LogVar.Debug("TESTVAR: " + cb_testvar_incident.SelectedIndex + " " + cb_testvar_reason.SelectedIndex + " " + cb_testvar_status.SelectedIndex + " " + cb_testvar_result.SelectedIndex);
            UpdateVarInfo(cb_testvar_incident.SelectedIndex,cb_testvar_reason.SelectedIndex,cb_testvar_status.SelectedIndex,cb_testvar_result.SelectedIndex);
        }

        
        private async void Btn_connect_push_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LogMessageInfo("Connecting to Push service.....");
                await ClosePushAsync();
                _pushMatchId = tb_push_matchid.Text;
                ConnectionFactory cf = new ConnectionFactory
                {
                    UserName = tb_push_user.Text,
                    Password = tb_push_pwd.Text,
                    HostName = tb_push_server.Text,
                    Port = 5671,
                    VirtualHost = "fsp"
                };
                cf.Ssl = new SslOption(cf.HostName, "", true);

                _pushConnection = await cf.CreateConnectionAsync();
                _pushChannel = await _pushConnection.CreateChannelAsync();
                _pushWorker = new AsyncEventingBasicConsumer(_pushChannel);
                _pushWorker.ReceivedAsync += PushWorker_Received;

                await _pushChannel.BasicConsumeAsync(tb_push_queue.Text, true, _pushWorker);
                LogMessageInfo("Connected");
            }
            catch (Exception exception)
            {
                LogMessageError("Push connect",exception,true);
            }
        }

        private void ClosePush()
        {
            Task.Run(ClosePushAsync).GetAwaiter().GetResult();
        }

        private async Task ClosePushAsync()
        {
            try
            {
                if (_pushChannel != null)
                {
                    if (_pushChannel.IsOpen)
                        await _pushChannel.CloseAsync();
                    _pushChannel.Dispose();
                    _pushChannel = null;
                }
                if (_pushConnection != null)
                {
                    if (_pushConnection.IsOpen)
                        await _pushConnection.CloseAsync();
                    _pushConnection.Dispose();
                    _pushConnection = null;
                }
            }
            catch (Exception exception)
            {
                LogMessageError("Push close", exception);
            }
        }

        private Task PushWorker_Received(object sender, BasicDeliverEventArgs e)
        {
            string data =Encoding.UTF8.GetString(e.Body.ToArray());
            ParseEvent(data);
            return Task.CompletedTask;
        }
        private void ParseEvent(string data)
        {
            try
            {
                YuqmmETV4K msg = JsonConvert.DeserializeObject<YuqmmETV4K>(data);

                if (msg != null)
                    switch (msg.PIbcma1nfa.TQZUbJ94Cq.EyHUJ90oCd)
                    {
                        case "MATCH_STATE" when msg.PIbcma1nfa.dYF0XXvawZ.AyveXAkXyL.Ix0vCTmrYh.Count < 1:
                            return;
                        case "MATCH_STATE":
                        {
                            if (_showincomemsg)
                                LogMessageDebug(string.Format("Message income({0}): {1}",
                                    msg.PIbcma1nfa.dYF0XXvawZ.AyveXAkXyL.D6G7Gm2S9P.bkfiGgCbn4.r1EXVrd4fG, msg.PIbcma1nfa.TQZUbJ94Cq.EyHUJ90oCd));

                            if (msg.PIbcma1nfa.dYF0XXvawZ.AyveXAkXyL.D6G7Gm2S9P.bkfiGgCbn4.r1EXVrd4fG == _pushMatchId ||
                                string.IsNullOrEmpty(_pushMatchId))
                            {
                                List<MWYzWMFBmV> events = msg.PIbcma1nfa.dYF0XXvawZ.AyveXAkXyL.Ix0vCTmrYh;
                                if (events.Count > 1) LogMessageWarn("Event Count " + events.Count);

                                foreach (MWYzWMFBmV eventUpdate in events)
                                {
                                    var eventtype = eventUpdate.M2oU18ZDce.qc5GtV0HfT;
                                    if (_showincomemsg) LogMessageDebug("Message Event Typ: " + eventtype);
                                    
                                    switch (eventtype)
                                    {
                                        case "VAR":
                                        {
                                            JofxFmrCjE evi = eventUpdate.M2oU18ZDce.tPUiQlpV8E;
                                            if (evi.isTest && !_showtestmsg) continue;

                                            LogMessageInfo(
                                                "VAR Msg: " + evi.p3FsaBFFDv + " " + evi.VcLxU7Vw0z + " " + evi.oTJreDhuM7 + " " +
                                                evi.QzRHuhZxND, true);
                                            LogVar.Debug("VAR: " + evi.p3FsaBFFDv + " " + evi.VcLxU7Vw0z + " " + evi.oTJreDhuM7 +
                                                         " " + evi.QzRHuhZxND);
                                            try
                                            {
                                                int incident;
                                                if (string.IsNullOrEmpty(evi.p3FsaBFFDv))
                                                    incident = 0;
                                                else
                                                    incident = (int)Enum.Parse(typeof(VarIncident), evi.p3FsaBFFDv);
                                                int reason;
                                                if (string.IsNullOrEmpty(evi.VcLxU7Vw0z))
                                                    reason = 0;
                                                else
                                                    reason = (int)Enum.Parse(typeof(VarReason), evi.VcLxU7Vw0z);
                                                int status;
                                                if (string.IsNullOrEmpty(evi.oTJreDhuM7))
                                                    status = 0;
                                                else
                                                    status = (int)Enum.Parse(typeof(VarStatus), evi.oTJreDhuM7);
                                                int result;
                                                if (string.IsNullOrEmpty(evi.QzRHuhZxND))
                                                    result = 0;
                                                else
                                                    result = (int)Enum.Parse(typeof(VarResult), evi.QzRHuhZxND);
                                                UpdateVarInfo(incident, reason, status, result);
                                            }
                                            catch (Exception pe)
                                            {
                                                LogMessageError("Var Message Parse", pe,true);
                                            }

                                            break;
                                        }
                                        case "CHANGE_PHASE":
                                        case "END_PHASE":
                                        case "START_PHASE":
                                        case "PAUSE":
                                        case "RESUME":
                                            if(_exportjson) LogMessageDebug(data,true);
                                            LogVar.Debug(eventtype + " of " + eventUpdate.M2oU18ZDce.B2Uojycjad);
                                            break;
                                        case "GOAL":
                                            GameEvent ge = new GameEvent
                                            {
                                                Typ = eventtype,
                                                Team = eventUpdate.M2oU18ZDce.NzCDE4XGUX.abJchsltmJ,
                                                Player = eventUpdate.M2oU18ZDce.NzCDE4XGUX.K3zjCeKAVd,
                                                Player2 = "",
                                                Time = (eventUpdate.M2oU18ZDce.V3N95TcxQR.k2r5L4bn9Z + eventUpdate.M2oU18ZDce.V3N95TcxQR.KdtEsokyUa-1) + ":" +
                                                       (eventUpdate.M2oU18ZDce.V3N95TcxQR.iwICngnRNj < 10 ? "0" : "") +
                                                       eventUpdate.M2oU18ZDce.V3N95TcxQR.iwICngnRNj,
                                                Info = eventUpdate.M2oU18ZDce.hmHgplWgLq.GetScore(),
                                                Eventid = eventUpdate.NdwJKnPo7e,
                                                Isupdate = eventUpdate.DvCYQt0dyP == "UPDATE"
                                            };
                                            UpdateGameEvent(ge);
                                            if (_exportjson) LogMessageDebug(data, true);
                                            break;
                                        case "RED_CARD":
                                        case "RED_YELLOW_CARD":
                                        case "YELLOW_CARD":
                                        case "YELLOW_CARD_SECOND":
                                            ge = new GameEvent
                                            {
                                                Typ = eventtype,
                                                Team = eventUpdate.M2oU18ZDce.NzCDE4XGUX.abJchsltmJ,
                                                Player = eventUpdate.M2oU18ZDce.NzCDE4XGUX.K3zjCeKAVd,
                                                Player2 = "",
                                                Time = (eventUpdate.M2oU18ZDce.V3N95TcxQR.k2r5L4bn9Z + eventUpdate.M2oU18ZDce.V3N95TcxQR.KdtEsokyUa - 1) + ":" +
                                                       (eventUpdate.M2oU18ZDce.V3N95TcxQR.iwICngnRNj < 10 ? "0" : "") +
                                                       eventUpdate.M2oU18ZDce.V3N95TcxQR.iwICngnRNj,
                                                Eventid = eventUpdate.NdwJKnPo7e,
                                                Isupdate = eventUpdate.DvCYQt0dyP == "UPDATE",
                                                Info = eventUpdate.DvCYQt0dyP == "DELETE" ? "Änderung " : ""
                                            };
                                            if (_exportjson) LogMessageDebug(data, true);
                                            UpdateGameEvent(ge);
                                            break;
                                        case "SUBSTITUTION":
                                            ge = new GameEvent
                                            {
                                                Typ = eventtype,
                                                Team = eventUpdate.M2oU18ZDce.NzCDE4XGUX.abJchsltmJ,
                                                Player = eventUpdate.M2oU18ZDce.NzCDE4XGUX.K3zjCeKAVd,
                                                Player2 = eventUpdate.M2oU18ZDce.yL9MvTg4a5.K3zjCeKAVd,
                                                Info = eventUpdate.M2oU18ZDce.O7U5LtFBkm == "HALF_TIME" ? "Halbzeit-" : "",
                                                Time = (eventUpdate.M2oU18ZDce.V3N95TcxQR.k2r5L4bn9Z + eventUpdate.M2oU18ZDce.V3N95TcxQR.KdtEsokyUa - 1) + ":" +
                                                       (eventUpdate.M2oU18ZDce.V3N95TcxQR.iwICngnRNj < 10 ? "0" : "") +
                                                       eventUpdate.M2oU18ZDce.V3N95TcxQR.iwICngnRNj,
                                                Eventid = eventUpdate.NdwJKnPo7e,
                                                Isupdate = eventUpdate.DvCYQt0dyP == "UPDATE"
                                            };
                                            UpdateGameEvent(ge);
                                            if (_exportjson) LogMessageDebug(data, true);
                                            break;
                                        case "INJURY_TIME":
                                            ge = new GameEvent
                                            {
                                                Typ = eventtype,
                                                Team = "",
                                                Player = "",
                                                Player2 = "",
                                                Info = eventUpdate.M2oU18ZDce.BTgQGp1NbU,
                                                Time = (eventUpdate.M2oU18ZDce.V3N95TcxQR.k2r5L4bn9Z + eventUpdate.M2oU18ZDce.V3N95TcxQR.KdtEsokyUa - 1) + ":" +
                                                       (eventUpdate.M2oU18ZDce.V3N95TcxQR.iwICngnRNj < 10 ? "0" : "") +
                                                       eventUpdate.M2oU18ZDce.V3N95TcxQR.iwICngnRNj,
                                                Eventid = eventUpdate.NdwJKnPo7e,
                                                Isupdate = eventUpdate.DvCYQt0dyP == "UPDATE"
                                            };
                                            UpdateGameEvent(ge);
                                            if (_exportjson) LogMessageDebug(data, true);
                                            break;
                                    }
                                }
                            }
                            break;
                        }
                        case "MATCH_PLAYER_STATISTICS":
                        {
                            if (_showincomemsg) LogMessageDebug(data, true);

                            break;
                        }
                        case "MATCH_TEAM_STATISTICS":
                        {
                            if (_showincomemsg) LogMessageDebug(data, true);

                            break;
                        }
                    }
            }
            catch (Exception exception)
            {
                LogMessageError("Get Push Message", exception);
                LogMessageInfo(data,true);
            }
        }

        private void UpdateGameEvent(GameEvent ge)
        {
            if (_currentLive != null && ge.Team!="")
            {
                if (_currentLive.MvH9mRgupX.Kxb7uPDKf0 == ge.Team)
                    ge.Team = _currentLive.MvH9mRgupX.BpowuE4HRY;
                if (_currentLive.Q2GWuDclRP.Kxb7uPDKf0 == ge.Team)
                    ge.Team = _currentLive.Q2GWuDclRP.BpowuE4HRY;
            }

            if (_teamA != null && ge.Player!="")
            {
                foreach (hDTX7cUC8U squad in _teamA.Ks3W2QnY9m)
                {
                    foreach (b6A3kItest squadPlayer in squad.pqNLwRLQsL)
                    {
                        if (squadPlayer.ktyo1lPn4Y.a85AYZPOTlS == ge.Player)
                            ge.Player = squadPlayer.QsjYN0R0d5+" "+squadPlayer.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7;
                        if (ge.Player2 != "")
                        {
                            if (squadPlayer.ktyo1lPn4Y.a85AYZPOTlS == ge.Player2)
                                ge.Player2 = squadPlayer.QsjYN0R0d5 + " " + squadPlayer.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7;
                        }
                    }
                }

                foreach (q5X8ECIa7n teamCoach in _teamA.dMDjPwN4AI)
                {
                    if (teamCoach.CxDOQuQF7f.VhgvxK677G == ge.Player)
                        ge.Player = teamCoach.CxDOQuQF7f.D1Gh7QfJoE.uDebeBN0AL.W1Tc2VuuX7;
                }
            }

            if (_teamB != null && ge.Player != "")
            {
                foreach (hDTX7cUC8U squad in _teamB.Ks3W2QnY9m)
                {
                    foreach (b6A3kItest squadPlayer in squad.pqNLwRLQsL)
                    {
                        if (squadPlayer.ktyo1lPn4Y.a85AYZPOTlS == ge.Player)
                            ge.Player = squadPlayer.QsjYN0R0d5 + " " + squadPlayer.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7;
                        if (ge.Player2 != "")
                        {
                            if (squadPlayer.ktyo1lPn4Y.a85AYZPOTlS == ge.Player2)
                                ge.Player2 = squadPlayer.QsjYN0R0d5 + " " + squadPlayer.ktyo1lPn4Y.c4DQ9f9VMQ.LtGFdNRjjz.W1Tc2VuuX7;
                        }
                    }
                }
                foreach (q5X8ECIa7n teamCoach in _teamB.dMDjPwN4AI)
                {
                    if (teamCoach.CxDOQuQF7f.VhgvxK677G == ge.Player)
                        ge.Player = teamCoach.CxDOQuQF7f.D1Gh7QfJoE.uDebeBN0AL.W1Tc2VuuX7;
                }
            }


            if (Dispatcher.CheckAccess())
            {
                ShowGameEvent(ge);
            }
            else
            {
                Dispatcher.Invoke(new UpdateEventDelegate(ShowGameEvent), ge);
            }
        }

        private void TestVarMessage(int incident, int reason, int status, int result)
        {
            bool b = false;
            if (incident == 0 && reason == 0 && status == 0 && result == 0)
            {

            }
            else if (incident == 0)
            {
                b = true;
            }
            else
            {
                if (reason == 0)
                {
                    if (status == 0 || status == 3)
                    {

                    }
                    else
                    {
                        b = true;
                    }
                }
                else
                {
                    if (status > 0 && status < 3)
                    {

                    }
                    else if (status == 3 && result >= 0)
                    {

                    }
                    else if (status > 3 && result>0)
                    {

                    }
                    else
                    {
                        b = true;
                    }
                }
            }
            if(b)
                LogMessageWarn(string.Format("Invalid VAR Message {0} {1} {2} {3}",incident,reason,status,result));
        }

        private void UpdateVarInfo(int incident, int reason, int status, int result)
        {
            TestVarMessage(incident, reason, status, result);
            VarReturn vr=new VarReturn();
            if (incident == 0 && reason == 0 && status == 0 && result == 0)
                vr.Isclose = true;
            else
                vr.Isclose = false;
            switch (incident)
            {
                case 1:
                    vr = CheckVarGoal(reason, status, result);
                    break;
                case 2:
                    vr = CheckVarNoGoal(reason, status, result);
                    break;
                case 3:
                    vr = CheckVarPenalty(reason, status, result);
                    break;
                case 4:
                    vr = CheckVarNoPenalty(reason, status, result);
                    break;
                case 5:
                    vr = CheckVarRedCard(reason, status, result);
                    break;
                case 6:
                    vr = CheckVarNoRedCard(reason, status, result);
                    break;
                case 7:
                    vr = CheckVarGeneric(reason, status, result);
                    break;
                case 8:
                    vr = CheckVarPenaltyKick(reason, status, result);
                    break;
            }

            if (reason == 0)
            {
                vr.Status = "Only Info !!! ";
            }
            else
            {
                vr.Status = Enum.GetName(typeof(VarStatus), status)+ " " + Enum.GetName(typeof(VarReason), reason);
            }

            if (Dispatcher.CheckAccess())
            {
                ShowVarInfo(vr);
            }
            else
            {
                Dispatcher.Invoke(new UpdateVarDelegate(ShowVarInfo),vr);
            }
            
        }

        private void ShowGameEvent(GameEvent ge)
        {
            string m = "";
            switch (ge.Typ)
            {
                case "GOAL":
                    m = string.Format("{3} Goal ({0}) from {1} - {2}", ge.Info, ge.Player, ge.Team,ge.Time);
                    break;
                case "RED_CARD":
                    m = string.Format("{2} {3}Red Card for {0} - {1}", ge.Player, ge.Team, ge.Time,ge.Info);
                    break;
                case "RED_YELLOW_CARD":
                    m = string.Format("{2} {3}Yellow-Red Card for {0} - {1}", ge.Player, ge.Team, ge.Time,ge.Info);
                    break;
                case "YELLOW_CARD_SECOND":
                    m = string.Format("{2} {3}2. Yellow Card for {0} - {1}", ge.Player, ge.Team, ge.Time, ge.Info);
                    break;
                case "YELLOW_CARD":
                    m = string.Format("{2} {3}Yellow Card for {0} - {1}", ge.Player, ge.Team, ge.Time, ge.Info);
                    break;
                case "SUBSTITUTION":
                    m = string.Format("{3} {4}Change({2}) {1} for {0}", ge.Player, ge.Player2, ge.Team, ge.Time,ge.Info);
                    break;
                case "INJURY_TIME":
                    m = string.Format("{1} Overtime: {0} min", ge.Info, ge.Time);
                    break;
            }
            _eventinfo.Show();
            
            _eventinfo.SetData(m,ge.Typ,ge.Eventid,ge.Isupdate);
        }

        private void ShowVarInfo(VarReturn vr)
        {
            OnDataTrigger(vr.Code+"      ");

            if (vr.Isclose)
            {
                _varinfo.Hide();
            }
            else
            {
                _varinfo.Show();
                if(vr.BgColor==Colors.OrangeRed)
                    lb_varlog.LogError("VAR - " + vr.Code + " - " + vr.Info + " - " + vr.Status);
                else if (vr.BgColor == Colors.Yellow)
                    lb_varlog.LogWarning("VAR - " + vr.Code + " - " + vr.Info + " - " + vr.Status);
                else
                    lb_varlog.LogInfo("VAR - "+vr.Code+ " - "+vr.Info+" - "+vr.Status);
            }

            _varinfo.SetData(vr.Code,vr.Info,vr.BgColor,vr.Status);
        }

        public struct VarReturn
        {
            public string Code;
            public string Info;
            public Color BgColor;
            public string Status;
            public bool Isclose;
        }

        public struct GameEvent
        {
            public string Eventid;
            public bool Isupdate;
            public string Typ;
            public string Time;
            public string Player;
            public string Player2;
            public string Team;
            public string Info;
        }

        private VarReturn CheckVarGoal(int r, int s, int re)
        {
            VarReturn vr = new VarReturn();
            string no;
            if (r == 0)
            {
                vr.Code = "A1";
                
                if (s == 3)
                {
                    vr.Info = "Info: Check Over";
                    vr.BgColor = Colors.LightGreen;
                }
                else
                {
                    vr.Info = "Info: Goal check";
                    vr.BgColor = Colors.White;
                }

                return vr;
            }
            else
            {
                vr.Code = "A2";
            }

            if (s == 1 && re == 0)
            {
                vr.Code += ".0";
                vr.BgColor = Colors.Yellow;
                vr.Info = "GOAL CHECK";
                return vr;
            }

            if (s == 3 && re == 0)
            {
                vr.Code += ".0.1";
                vr.BgColor = Colors.LightGreen;
                vr.Info = "CHECK OVER";
                return vr;
            }
            vr.BgColor = Colors.LightGreen;
            var check = "GOAL REVIEW";
            var yes = "GOAL";
            switch (r)
            {
                case 1:
                    vr.Code += ".1";
                    no = "NO GOAL|OFFSIDE";
                    break;
                case 2:
                    vr.Code += ".2";
                    no = "NO GOAL|FOUL";
                    break;
                case 3:
                    vr.Code += ".3";
                    no = "NO GOAL|HANDBALL";
                    break;
                case 16:
                    vr.Code += ".4";
                    no = "NO GOAL|BALL HAS NOT CROSSED THE LINE";
                    break;
                case 4:
                    vr.Code += ".5";
                    no = "NO GOAL|BALL OUT OF PLAY";
                    break;
                default:
                    vr.Code += ".X";
                    no = "Info: No Valid Reason "+r;
                    break;
            }

            if (s == 2)
            {
                vr.Info = check;
                vr.BgColor = Colors.OrangeRed;
                return vr;
            }
            if (s==3)
            {
                vr.Info = yes;
                vr.Code += ".1";
            }
            else
            {
                vr.Info = no;
                vr.Code += ".2";
            }

            return vr;
        }

        private VarReturn CheckVarNoGoal(int r, int s, int re)
        {
            VarReturn vr = new VarReturn();
            string no;
            if (r == 0)
            {
                vr.Code = "A1";
                if (s == 3)
                {
                    vr.Info = "Info: Check Over";
                    vr.BgColor = Colors.LightGreen;
                }
                else
                {
                    vr.Info = "Info: Goal check";
                    vr.BgColor = Colors.White;
                }

                return vr;
            }
            else
            {
                vr.Code = "A3";
            }

            if (s == 1 && re == 0)
            {
                vr.Code += ".0";
                vr.BgColor = Colors.Yellow;
                vr.Info = "GOAL CHECK";
                return vr;
            }

            if (s == 3 && re == 0)
            {
                vr.Code += ".0.1";
                vr.BgColor = Colors.LightGreen;
                vr.Info = "CHECK OVER";
                return vr;
            }
            vr.BgColor = Colors.LightGreen;
            var check = "GOAL REVIEW";
            var yes = "NO GOAL";
            switch (r)
            {
                case 1:
                    vr.Code += ".1";
                    no = "GOAL|NO OFFSIDE";
                    break;
                case 3:
                    vr.Code += ".2";
                    no = "GOAL|NO HANDBALL";
                    break;
                case 2:
                    vr.Code += ".3";
                    no = "GOAL|NO FOUL";
                    break;
                case 16:
                    vr.Code += ".4";
                    no = "GOAL|BALL HAS CROSSED THE LINE";
                    break;
                case 4:
                    vr.Code += ".5";
                    no = "GOAL|BALL NOT OUT OF PLAY";
                    break;
                default:
                    vr.Code += ".X";
                    no = "Info: No Valid Reason " + r;
                    break;
            }

            if (s == 2)
            {
                vr.Info = check;
                vr.BgColor = Colors.OrangeRed;
                return vr;
            }
            if (s == 3)
            {
                vr.Info = yes;
                vr.Code += ".1";
            }
            else
            {
                vr.Info = no;
                vr.Code += ".2";
            }

            return vr;
        }

        private VarReturn CheckVarPenalty(int r, int s, int re)
        {
            VarReturn vr = new VarReturn();
            string no;
            if (r == 0)
            {
                vr.Code = "B1";
                if (s == 3)
                {
                    vr.Info = "Info: Check Over";
                    vr.BgColor = Colors.LightGreen;
                }
                else
                {
                    vr.Info = "Info: Penalty check";
                    vr.BgColor = Colors.White;
                }

                return vr;
            }
            else
            {
                vr.Code = "B2";
            }

            if (s == 1 && re == 0)
            {
                vr.Code += ".0";
                vr.BgColor = Colors.Yellow;
                vr.Info = "PENALTY CHECK";
                return vr;
            }

            if (s == 3 && re == 0)
            {
                vr.Code += ".0.1";
                vr.BgColor = Colors.LightGreen;
                vr.Info = "CHECK OVER";
                return vr;
            }
            vr.BgColor = Colors.LightGreen;
            var check = "PENALTY REVIEW";
            var yes = "PENALTY";
            switch (r)
            {
                case 5:
                    vr.Code += ".1";
                    no = "NO PENALTY|NO FOUL";
                    break;
                case 6:
                    vr.Code += ".2";
                    no = "NO PENALTY|NO HANDBALL";
                    break;
                case 7:
                    vr.Code += ".3";
                    no = "NO PENALTY|FOUL OUTSIDE PENALTY AREA";
                    break;
                case 8:
                    vr.Code += ".4";
                    no = "NO PENALTY|HANDBALL OUTSIDE PENALTY AREA";
                    break;
                case 1:
                    vr.Code += ".5";
                    no = "NO PENALTY|OFFSIDE";
                    break;
                case 2:
                    vr.Code += ".6";
                    no = "NO PENALTY|FOUL BY ATTACKING PLAYER";
                    break;
                case 3:
                    vr.Code += ".7";
                    no = "NO PENALTY|HANDBALL BY ATTACKING PLAYER";
                    break;
                case 4:
                    vr.Code += ".8";
                    no = "NO PENALTY|BALL OUT OF PLAY";
                    break;

                default:
                    vr.Code += ".X";
                    no = "Info: No Valid Reason " + r;
                    break;
            }

            if (s == 2)
            {
                vr.Info = check;
                vr.BgColor = Colors.OrangeRed;
                return vr;
            }
            if (s == 3)
            {
                vr.Info = yes;
                vr.Code += ".1";
            }
            else
            {
                vr.Info = no;
                vr.Code += ".2";
            }

            return vr;
        }

        private VarReturn CheckVarNoPenalty(int r, int s, int re)
        {
            VarReturn vr = new VarReturn();
            string no;
            if (r == 0)
            {
                vr.Code = "B1";
                if (s == 3)
                {
                    vr.Info = "Info: Check Over";
                    vr.BgColor = Colors.LightGreen;
                }
                else
                {
                    vr.Info = "Info: Potential penalty check";
                    vr.BgColor = Colors.White;
                }

                return vr;
            }
            else
            {
                vr.Code = "B3";
            }

            if (s == 1 && re == 0)
            {
                vr.Code += ".0";
                vr.BgColor = Colors.Yellow;
                vr.Info = "POTENTIAL PENALTY CHECK";
                return vr;
            }

            if (s == 3 && re == 0)
            {
                vr.Code += ".0.1";
                vr.BgColor = Colors.LightGreen;
                vr.Info = "CHECK OVER";
                return vr;
            }
            vr.BgColor = Colors.LightGreen;
            var check = "POTENTIAL PENALTY REVIEW";
            var yes = "NO PENALTY";
            switch (r)
            {
                case 5:
                    vr.Code += ".1";
                    no = "PENALTY|FOUL";
                    break;
                case 6:
                    vr.Code += ".2";
                    no = "PENALTY|HANDBALL";
                    break;
                case 7:
                    vr.Code += ".3";
                    no = "PENALTY|FOUL INSIDE PENALTY AREA";
                    break;
                case 8:
                    vr.Code += ".4";
                    no = "PENALTY|HANDBALL INSIDE PENALTY AREA";
                    break;
                case 3:
                    vr.Code += ".5";
                    no = "PENALTY";
                    break;
                case 4:
                    vr.Code += ".6";
                    no = "PENALTY";
                    break;
                case 1:
                    vr.Code += ".7";
                    no = "PENALTY";
                    break;
                case 2:
                    vr.Code += ".8";
                    no = "PENALTY";
                    break;

                default:
                    vr.Code += ".X";
                    no = "Info: No Valid Reason " + r;
                    break;
            }

            if (s == 2)
            {
                vr.Info = check;
                vr.BgColor = Colors.OrangeRed;
                return vr;
            }
            if (s == 3)
            {
                vr.Info = yes;
                vr.Code += ".1";
            }
            else
            {
                vr.Info = no;
                vr.Code += ".2";
            }

            return vr;
        }

        private VarReturn CheckVarRedCard(int r, int s, int re)
        {
            VarReturn vr = new VarReturn();
            string no;
            string outcome = ".2";
            if (r == 0)
            {
                vr.Code = "C1";
                if (s == 3)
                {
                    vr.Info = "Info: Check Over";
                    vr.BgColor = Colors.LightGreen;
                }
                else
                {
                    vr.Info = "Info: Red card check";
                    vr.BgColor = Colors.White;
                }

                return vr;
            }
            else
            {
                vr.Code = "C2";
            }

            if (s == 1 && re == 0)
            {
                vr.Code += ".0";
                vr.BgColor = Colors.Yellow;
                vr.Info = "RED CARD CHECK";
                return vr;
            }

            if (s == 3 && re == 0)
            {
                vr.Code += ".0.1";
                vr.BgColor = Colors.LightGreen;
                vr.Info = "CHECK OVER";
                return vr;
            }
            vr.BgColor = Colors.LightGreen;
            var check = "RED CARD REVIEW";
            var yes = "RED CARD CONFIRMED";
            switch (r)
            {
                case 5:
                    vr.Code += ".1";
                    if(re==6)
                        no = "YELLOW CARD GIVEN|RESCINDED RED CARD";
                    else if (re == 5)
                    {
                        no = "RESCINDED RED CARD";
                        outcome = ".3";
                    }
                    else
                    {
                        no = "RESCINDED RED CARD";
                        outcome = ".4";
                    }

                    break;
                case 13:
                    vr.Code += ".2";
                    if (re == 6)
                        no = "YELLOW CARD GIVEN|RESCINDED RED CARD";
                    else if (re == 5)
                    {
                        no = "RESCINDED RED CARD";
                        outcome = ".3";
                    }
                    else
                    {
                        no = "RESCINDED RED CARD";
                        outcome = ".4";
                    }

                    break;
                case 1:
                    vr.Code += ".3";
                    yes = "RED CARD CONFIRMED|NO OFFSIDE";
                    no = "RESCINDED RED CARD|OFFSIDE";
                    break;
                case 2:
                    vr.Code += ".4";
                    yes = "RED CARD CONFIRMED|NO ATTACKING FOUL";
                    no = "RESCINDED RED CARD|ATTACKING FOUL";
                    break;
                case 3:
                    vr.Code += ".5";
                    yes = "RED CARD CONFIRMED|NO ATTACKING HANDBALL";
                    no = "RESCINDED RED CARD|ATTACKING HANDBALL";
                    break;
                case 4:
                    vr.Code += ".6";
                    yes = "RED CARD CONFIRMED|NO BALL OUT OF PLAY";
                    no = "RESCINDED RED CARD|BALL OUT OF PLAY";
                    break;
                default:
                    vr.Code += ".X";
                    no = "Info: No Valid Reason " + r;
                    break;
            }

            if (s == 2)
            {
                vr.Info = check;
                vr.BgColor = Colors.OrangeRed;
                return vr;
            }
            if (s == 3)
            {
                vr.Info = yes;
                vr.Code += ".1";
            }
            else
            {
                vr.Info = no;
                /*if(re==6)
                    vr.code += ".2";
                else if(re==5)
                    vr.code += ".3";
                else
                    vr.code += ".4";*/
                vr.Code += outcome;
            }

            return vr;
        }

        private VarReturn CheckVarNoRedCard(int r, int s, int re)
        {
            VarReturn vr = new VarReturn();
            string no;
            string outcome = ".2";
            if (r == 0)
            {
                vr.Code = "C1";
                if (s == 3)
                {
                    vr.Info = "Info: Check Over";
                    vr.BgColor = Colors.LightGreen;
                }
                else
                {
                    vr.Info = "Info: Potential Red card check";
                    vr.BgColor = Colors.White;
                }

                return vr;
            }
            else
            {
                vr.Code = "C3";
            }

            if (s == 1 && re == 0)
            {
                vr.Code += ".0";
                vr.BgColor = Colors.Yellow;
                vr.Info = "POTENTIAL RED CARD CHECK";
                return vr;
            }

            if (s == 3 && re == 0)
            {
                vr.Code += ".0.1";
                vr.BgColor = Colors.LightGreen;
                vr.Info = "CHECK OVER";
                return vr;
            }
            vr.BgColor = Colors.LightGreen;
            var check = "POTENTIAL RED CARD REVIEW";
            var yes = "NO INFRINGEMENT FOUND";
            switch (r)
            {
                case 5:
                    vr.Code += ".1";
                    if (re == 7)
                        no = "RED CARD GIVEN";
                    else if (re == 6)
                    {
                        no = "YELLOW CARD GIVEN";
                        outcome = ".3";
                    }
                    else
                    {
                        no = "FOUL GIVEN";
                        outcome = ".4";
                    }

                    break;
                case 13:
                    vr.Code += ".2";
                    if (re == 6)
                    {
                        no = "YELLOW CARD GIVEN";
                        outcome = ".3";
                    }
                    else if (re == 5)
                    {
                        no = "FOUL GIVEN";
                        outcome = ".4";
                    }
                    else
                        no = "RED CARD GIVEN";
                    break;
                case 1:
                    vr.Code += ".3";
                    yes = "RED CARD NOT GIVEN";
                    no = "RED CARD GIVEN|NO OFFSIDE";
                    break;
                case 2:
                    vr.Code += ".4";
                    yes = "RED CARD NOT GIVEN";
                    no = "RED CARD GIVEN|NO ATTACKING FOUL";
                    break;
                case 3:
                    vr.Code += ".5";
                    yes = "RED CARD NOT GIVEN";
                    no = "RED CARD GIVEN|NO ATTACKING HANDBALL";
                    break;
                case 4:
                    vr.Code += ".6";
                    yes = "RED CARD NOT GIVEN";
                    no = "RED CARD GIVEN|NO BALL OUT OF PLAY";
                    break;
                default:
                    vr.Code += ".X";
                    no = "Info: No Valid Reason " + r;
                    break;
            }

            if (s == 2)
            {
                vr.Info = check;
                vr.BgColor = Colors.OrangeRed;
                return vr;
            }
            if (s == 3)
            {
                vr.Info = yes;
                vr.Code += ".1";
            }
            else
            {
                vr.Info = no;

                vr.Code += outcome;
            }

            return vr;
        }

        private VarReturn CheckVarGeneric(int r, int s, int re)
        {
            VarReturn vr = new VarReturn();
            string no;
            if (r == 0)
            {
                vr.Code = "D1";
                if (s == 3)
                {
                    vr.Info = "Info: Check Over";
                    vr.BgColor = Colors.LightGreen;
                }
                else
                {
                    vr.Info = "Info: Checking for potential mistaken identity";
                    vr.BgColor = Colors.White;
                }

                return vr;
            }
            else
            {
                vr.Code = "D2";
            }

            if (s == 1 && re == 0)
            {
                vr.Code += ".0";
                vr.BgColor = Colors.Yellow;
                vr.Info = "MISTAKEN IDENTITY CHECK";
                return vr;
            }

            if (s == 3 && re == 0)
            {
                vr.Code += ".0.1";
                vr.BgColor = Colors.LightGreen;
                vr.Info = "CHECK OVER";
                return vr;
            }
            vr.BgColor = Colors.LightGreen;
            var check = "MISTAKEN IDENTITY REVIEW";
            var yes = "Info: No Valid";
            switch (r)
            {
                case 9:
                    vr.Code += ".1";
                    yes = "CAUTIONED PLAYER CONFIRMED";
                    no = "CAUTIONED PLAYER CHANGED";
                    break;
                default:
                    vr.Code += ".X";
                    no = "Info: No Valid Reason " + r;
                    break;
            }

            if (s == 2)
            {
                vr.Info = check;
                vr.BgColor = Colors.OrangeRed;
                return vr;
            }
            if (s == 3)
            {
                vr.Info = yes;
                vr.Code += ".1";
            }
            else
            {
                vr.Info = no;
                vr.Code += ".2";
            }

            return vr;
        }

        private VarReturn CheckVarPenaltyKick(int r, int s, int re)
        {
            VarReturn vr = new VarReturn();
            string no;
            if (r == 0)
            {
                vr.Code = "E1";
                if (s == 3)
                {
                    vr.Info = "Info: Check Over";
                    vr.BgColor = Colors.LightGreen;
                }
                else
                {
                    vr.Info = "Info: Penalty kick check";
                    vr.BgColor = Colors.White;
                }

                return vr;
            }
            else
            {
                vr.Code = "E2";
            }

            if (s == 1 && re == 0)
            {
                vr.Code += ".0";
                vr.BgColor = Colors.Yellow;
                vr.Info = "PENALTY KICK CHECK";
                return vr;
            }

            if (s == 3 && re == 0)
            {
                vr.Code += ".0.1";
                vr.BgColor = Colors.LightGreen;
                vr.Info = "CHECK OVER";
                return vr;
            }
            vr.BgColor = Colors.LightGreen;
            var check = "PENALTY KICK REVIEW";
            var yes = "Info: No Valid";
            switch (r)
            {
                case 11:
                    vr.Code += ".1";
                    yes = "GOALKEEPER OFFENCE|PENALTY RETAKEN";
                    no = "NO GOALKEEPER OFFENCE";
                    break;
                case 12:
                    vr.Code += ".2";
                    yes = "IRREGULAR KICK|INDIRECT FREE KICK";
                    no = "REGULAR PENALTY KICK";
                    break;
                case 10:
                    vr.Code += ".3";
                    yes = re==9 ? "ENCROACHMENT|PENALTY RETAKEN" : "ENCROACHMENT|INDIRECT FREE KICK";
                    no = "NO ENCROACHMENT";
                    break;
                default:
                    vr.Code += ".X";
                    no = "Info: No Valid Reason " + r;
                    break;
            }

            if (s == 2)
            {
                vr.Info = check;
                vr.BgColor = Colors.OrangeRed;
                return vr;
            }

            if (r == 10)
            {
                if (s == 3)
                {
                    vr.Info = yes;
                    if (re == 9)
                        vr.Code += ".1";
                    else
                        vr.Code += ".2";
                }
                else
                {
                    vr.Info = no;
                    vr.Code += ".3";
                }
            }
            else
            {
                if (s == 3)
                {
                    vr.Info = yes;
                    vr.Code += ".1";
                }
                else
                {
                    vr.Info = no;
                    vr.Code += ".2";
                }
            }

            return vr;
        }

        private void Cb_var_testmsg_Click(object sender, RoutedEventArgs e)
        {
            _showtestmsg = cb_var_testmsg.IsChecked == true;
        }

        private void Cb_var_show_incomemsg_Click(object sender, RoutedEventArgs e)
        {
            _showincomemsg = cb_var_show_incomemsg.IsChecked == true;
        }
#endregion

        private void Btn_pushtest_info_Click(object sender, RoutedEventArgs e)
        {
            string data = tb_pushtest_info.Text;
            

            if (data == "")
            {
                GameEvent ge = new GameEvent
                {
                    Player = "PLAYER",
                    Team = "TEAM",
                    Time = "111:11",
                    Info = "99:99",
                    Typ = "GOAL"
                };
                ShowGameEvent(ge);
            }
            else
            {
                ParseEvent(data);
            }

            
        }

        private int GetStatIndex(List<EdataStats> list, string tid,string pid)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (pid != "")
                {
                    if (list[i].PlayerId == pid)
                        return i;
                }
                else
                {
                    if (list[i].TeamId == tid)
                        return i;
                }
            }

            if (pid != "")
            {
                EdataStats e = new EdataStats();
                e.PlayerId = pid;
                e.TeamId = tid;
                list.Add(e);
                return list.Count - 1;
            }
            EdataStats stats = new EdataStats();
            stats.TeamId = tid;
            list.Add(stats);
            return list.Count - 1;
        }
        private void btn_export_stat_match_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                EdataStatList stats = new EdataStatList();
                stats.MatchDay = _currentLive.OEJVEEVwwJ.knWq5UHeXk;
                stats.MatchID = _currentLive.k1ijhwtzDU;
                int index;
                
                foreach (DatazPfFlKGqYK stat in _statdataTeam)
                {
                    index = GetStatIndex(stats.StatsdataTeam, stat.J9MLCp6lNV, "");

                    foreach (mcOR4namdk statistic in stat.SsMWHmkazn)
                    {
                        EdataStat estat = new EdataStat();
                        estat.Name = statistic.G4Pzknee2I;
                        estat.Value=statistic.mZErow2drn;
                        stats.StatsdataTeam[index].Stats.Add(estat);

                    }
                }


                foreach (DatazPfFlKGqYK stat in _statdataPlayer)
                {
                    index = GetStatIndex(stats.Statsdata, stat.J9MLCp6lNV, stat.kKVUbuIcaq);
                    

                    foreach (mcOR4namdk statistic in stat.SsMWHmkazn)
                    {
                        EdataStat estat = new EdataStat();
                        estat.Name = statistic.G4Pzknee2I;
                        estat.Value = statistic.mZErow2drn;
                        stats.Statsdata[index].Stats.Add(estat);
                    }
                }

                SerializeHelper.SaveXml(stats, Path.Combine(tb_path_export.Text, "Stat_Match_" + _currentLive.k1ijhwtzDU + ".xml"));

            }
            catch (Exception exc)
            {
                LogMessageError("Match Stat Export", exc);
            }
        }

        private void Cb_var_exportjson_Click(object sender, RoutedEventArgs e)
        {
            _exportjson = cb_var_exportjson.IsChecked == true;
        }
    }

}
