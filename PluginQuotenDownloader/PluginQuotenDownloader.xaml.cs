using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GraphQL;
using GraphQL.Client.Http;
using GraphQL.Client.Serializer.Newtonsoft;
using Microsoft.Win32;
using PluginInterface;
using Path = System.IO.Path;

namespace PluginQuotenDownloader
{
    /// <summary>
    /// Interaction logic for QuotenDownloader.xaml
    /// </summary>
    public partial class PluginQuotenDownloader : PluginBase
    {
        readonly DispatcherTimer _conTimer = new DispatcherTimer();
        readonly DispatcherTimer _conTimerRapid = new DispatcherTimer();
        private bool _rapidActive;
        private bool _busy;

        private string _queryComp = @"redacted";

        string queryQuoten = @"redacted";

        private GraphQLHttpClient _graphQlClient;

        string _url;
        private string _urn;
        string _pathExport;
        string _pathExport2;
        int _intervallMin;

        private int _rapidIntervallMin;
        private List<RapidTime> _rapidTimes = new List<RapidTime>();

        private readonly List<OddData> _odds;

        private string _lastOdds = "";

        private Dictionary<string, string> _teamTranslate;

        public PluginQuotenDownloader()
        {
            _pluginName = "QUOTENDL";
            _description = "Quoten Downloader";
            _conTimer.Tick += _conTimer_Tick;
            _conTimerRapid.Tick += _conTimerRapid_Tick;
            InitializeComponent();
            _graphQlClient = new GraphQLHttpClient("https://test.com/graphql", new NewtonsoftJsonSerializer());
            _odds = new List<OddData>();
            _teamTranslate = new Dictionary<string, string>();
        }

        public override List<string> GetSettings()
        {
            List<string> r = base.GetSettings();
            r.Add(string.Format("{0}=={1}", "timeconfig", tcg_time.GetConfig()));
            return r;
        }

        public override void Close()
        {
            _conTimer.Stop();
            _conTimerRapid.Stop();
            _graphQlClient?.Dispose();
            base.Close();
        }

        public override string GetPluginInfo()
        {
            return "\nPlugin: " + PluginName + "\n\n" +
                   "Description:\n" +
                   "Downloads odds via GraphQL and exports them as quoten.txt.\n\n" +
                   "External Commands:\n" +
                   "GETDATA ODDS\n\tReturns the last exported odds (empty before the first update)";
        }

        private void ReplaceClient(string url)
        {
            GraphQLHttpClient old = _graphQlClient;
            _graphQlClient = new GraphQLHttpClient(url, new NewtonsoftJsonSerializer());
            old?.Dispose();
        }

        public override void Init()
        {
            if (!File.Exists(Path.Combine(_pluginPath, "teams_dic.xml")))
            {
                Dictionary<string, string> di = new Dictionary<string, string>();
                di.Add("Key", "Value");
                string d = HelpUtility.SerializeHelper.SerializeDictonary<string, string>(di);
                File.WriteAllText(Path.Combine(_pluginPath, "teams_dic.xml"), d);
            }


            string t = File.ReadAllText(Path.Combine(_pluginPath, "teams_dic.xml"));
            _teamTranslate = HelpUtility.SerializeHelper.DeSerializeDictonary<string, string>(t);

        }

        public override void SetSettings(List<string> setting)
        {
            base.SetSettings(setting);
            foreach (string s in setting)
            {
                string[] s2 = s.Split(new[] { "==" }, StringSplitOptions.None);
                if (s2.Length > 1 && s2[0] == "timeconfig")
                    tcg_time.SetConfig(s2[1]);
            }
        }


        public override string GetData(string para)
        {
            switch (para)
            {
                case "ODDS":
                    return _lastOdds ?? "";
            }
            return "";
        }

        private void Btn_path_export_Click(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog fbd = new OpenFolderDialog { InitialDirectory = tb_path_export.Text };
            if (fbd.ShowDialog() == true)
            {
                tb_path_export.Text = fbd.FolderName;
            }
        }
        
        private void Cb_download_Click(object sender, RoutedEventArgs e)
        {
            if (cb_download.IsChecked == true)
            {
                try
                {
                    _url = tb_path_server.Text;
                    _urn = tb_urn.Text;
                    _pathExport = tb_path_export.Text;
                    _pathExport2 = tb_path_export_2.Text;
                    _intervallMin = int.Parse(tb_intervall.Text);
                    _rapidIntervallMin = int.Parse(tb_rapid_interval.Text);
                    _rapidTimes.Clear();
                    int span = Convert.ToInt32(tb_rapid_span.Text);
                    foreach (object o in lb_rapid.Items)
                    {
                        string s = (string)o;
                        string[] s2 = s.Split(new[] { ":" }, StringSplitOptions.RemoveEmptyEntries);
                        if (s2.Length > 1 && int.TryParse(s2[0], out int h) && int.TryParse(s2[1], out int m)
                            && h >= 0 && h < 24 && m >= 0 && m < 60)
                            _rapidTimes.Add(new RapidTime(h, m, span));
                        else
                            LogMessageWarn("Invalid rapid time ignored: " + s);
                    }
                }
                catch (Exception exception)
                {
                    LogMessageError(exception.Message,exception);
                    cb_download.IsChecked = false;
                    return;
                }

                SetEnableGUI(false);


                if (_intervallMin < 1)
                    _intervallMin = 1;
                _conTimer.Interval = TimeSpan.FromMinutes(_intervallMin);
                if (cb_download_rapid.IsChecked == true)
                {
                    if (_rapidIntervallMin < 10)
                        _rapidIntervallMin = 10;
                    _conTimerRapid.Interval = TimeSpan.FromSeconds(_rapidIntervallMin);
                }

                try
                {
                    ReplaceClient(_url);
                }
                catch (Exception exception)
                {
                    LogMessageError("New Client:" + exception.Message,exception);
                }
                _rapidActive = false;
                _conTimer.Start();
                if (cb_download_rapid.IsChecked == true)
                    _conTimerRapid.Start();
            }
            else
            {
                _conTimer.Stop();
                _conTimerRapid.Stop();
                _rapidActive = false;
                ResetRapidUi();
                SetEnableGUI(true);
            }
        }

        void SetEnableGUI(bool onoff)
        {
            tb_urn.IsEnabled = onoff;
            tb_path_server.IsEnabled = onoff;
            tb_path_export.IsEnabled = onoff;
            tb_intervall.IsEnabled = onoff;
            btn_path_export.IsEnabled = onoff;
            tb_path_export_2.IsEnabled = onoff;
            btn_path_export_2.IsEnabled = onoff;

            tcg_time.IsEnabled = onoff;

            lb_rapid.IsEnabled = onoff;

            btn_rapid_add.IsEnabled = onoff;
            tb_rapid_m.IsEnabled = onoff;
            tb_rapid_h.IsEnabled = onoff;
            cb_download_rapid.IsEnabled = onoff;

            tb_rapid_interval.IsEnabled = onoff;
            tb_rapid_span.IsEnabled = onoff;


        }

        private void _conTimer_Tick(object sender, EventArgs e)
        {
            if (_rapidActive)
                return;
            if (tcg_time.IsValid())
            {
                GetOdds();
            }
            else
                LogMessageDebug("Ignore because No Time");
        }

        private void ResetRapidUi()
        {
            cb_download_rapid.Foreground = Brushes.Black;
            cb_download_rapid.FontWeight = FontWeights.Normal;
        }

        private void _conTimerRapid_Tick(object sender, EventArgs e)
        {
            DateTime dt = DateTime.Now;
            _rapidActive = _rapidTimes.Any(r => r.IsInSpan(dt));
            if (_rapidActive)
            {
                cb_download_rapid.Foreground=Brushes.Red;
                cb_download_rapid.FontWeight=FontWeights.Bold;
                GetOdds();
            }
            else
            {
                ResetRapidUi();
            }
        }

        private async void GetOdds()
        {
            if (_busy)
            {
                LogMessageDebug("Update skipped, previous update still running");
                return;
            }
            _busy = true;
            LogMessageInfo("Start Update");
            try
            {
                DateTime now=DateTime.Now;
                var requestOdds = new GraphQLRequest { Query = queryQuoten.Replace("##", _urn) };
                var graphQlResponseOdd = await _graphQlClient.SendQueryAsync<ResponseOddType>(requestOdds);

                if (graphQlResponseOdd.Errors != null && graphQlResponseOdd.Errors.Length > 0)
                {
                    LogMessageError("GraphQL error: " + graphQlResponseOdd.Errors[0].Message);
                    return;
                }
                ResponseOddType dataOdd = graphQlResponseOdd.Data;
                if (dataOdd?.competitions == null || dataOdd.competitions.Count < 1
                    || dataOdd.competitions[0].Events == null)
                {
                    LogMessageWarn("No Data found");
                    return;
                }
                foreach (EventsType eventsType in dataOdd.competitions[0].Events)
                {

                    OddData od = new OddData();
                    od.Game = eventsType.Name;
                    od.Time = now;
                    foreach (MarketsType marketsType in eventsType.Markets)
                    {
                        od.State = marketsType.Type.Translation.Value;
                        foreach (SelectionsType selectionsType in marketsType.Selections)
                        {
                            switch (selectionsType.Type.Urn)
                            {
                                case "selectiontype:1":
                                    od.T1 = selectionsType.Odds;
                                    break;
                                case "selectiontype:2":
                                    od.Draw = selectionsType.Odds;
                                    break;
                                case "selectiontype:3":
                                    od.T2 = selectionsType.Odds;
                                    break;
                            }

                        }
                    }

                    _odds.Remove(_odds.Find(item => item.Game == od.Game));
                    _odds.RemoveAll(OldOdd);
                    _odds.Add(od);
                }

                if (_odds.Count < 1)
                {
                    LogMessageInfo("No data available");
                }
                _odds.Sort(new SortbyGame());
                string outs="";
                foreach (OddData data in _odds)
                {
                    data.GameSky = TranslateTeamName(data.Game);
                    outs = outs + data + "\n";
                }

                _lastOdds = outs;
                LogMessageDebug("\n"+_lastOdds );
                File.WriteAllText(Path.Combine(_pathExport,"quoten.txt"),outs);
                File.WriteAllText(Path.Combine(_pathExport2, "quoten.txt"), outs);
                LogMessageInfo("Finish Update");
            }
            catch (Exception e)
            {
                LogMessageError("Update failed: "+e.Message,e,true);
            }
            finally
            {
                _busy = false;
            }
        }

        string TranslateTeamName(string data)
        {
            string[] t = data.Split(new string[] { ":" }, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length < 2)
            {
                return data;
            }
            else
            {
                string t1, t2;
                t1 = t[0].Trim();
                t2 = t[1].Trim();
                if (_teamTranslate.TryGetValue(t1, out string n1))
                    t1 = n1;
                if (_teamTranslate.TryGetValue(t2, out string n2))
                    t2 = n2;
                return t1 + ";" + t2;
            }
        }

        

        private static bool OldOdd(OddData o)
        {
            return o.Time < DateTime.Now.AddDays(-7);
        }

        public class SortbyGame : IComparer<OddData>
        {
            public int Compare(OddData x, OddData y)
            {
                return string.Compare(x.Game, y.Game, StringComparison.CurrentCulture);
            }
        }

        public class OddData
        {
            public DateTime Time;
            public string Game;
            public string GameSky;
            public string State;
            public double T1;
            public double Draw;
            public double T2;
            public bool Del;

            public override string ToString()
            {
                CultureInfo de = CultureInfo.GetCultureInfo("de-DE");
                return string.Format(de, "{0};{1};{2};{3:##0.00};{4:##0.00};{5:##0.00}", Time.ToString("t", de), GameSky,
                    State, T1, Draw, T2);
            }
        }

        public class ResponseOddType
        {
            public List<CompetitionsOddType> competitions { get; set; }
        }

        public class CompetitionsOddType
        {
            public string Name { get; set; }
            public List<EventsType> Events;
        }


        public class EventsType
        {
            public string Name { get; set; }
            public List<MarketsType> Markets;
        }

        public class MarketsType
        {
            public MarketsTypType Type { get; set; }
            public List<SelectionsType> Selections;
        }

        public class MarketsTypType
        {
            public string Urn { get; set; }
            public TranslationType Translation;
        }

        public class TranslationType
        {
            public string Value { get; set; }
        }

        public class SelectionsType
        {
            public double Odds { get; set; }
            public SelectionsTypType Type { get; set; }
        }

        public class SelectionsTypType
        {
            public string Urn { get; set; }

        }

        private void Btn_update_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _url = tb_path_server.Text;
                _urn = tb_urn.Text;
                _pathExport = tb_path_export.Text;
                _pathExport2 = tb_path_export_2.Text;
                LogMessageInfo("AutoUpdate Now: "+tcg_time.IsValid());
                if(cb_download.IsChecked==false)
                    ReplaceClient(_url);
                GetOdds();
            }
            catch (Exception exception)
            {
                LogMessageError("Manual:" + exception.Message,exception);
            }
            
        }

        private void Btn_path_export_2_Click(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog fbd = new OpenFolderDialog { InitialDirectory = tb_path_export_2.Text };
            if (fbd.ShowDialog() == true)
            {
                tb_path_export_2.Text = fbd.FolderName;
            }
        }

        private void Btn_rapid_add_Click(object sender, RoutedEventArgs e)
        {
            string t = tb_rapid_h.Text + ":" + (tb_rapid_m.Text.Length == 1 ? "0" : "") + tb_rapid_m.Text;
            lb_rapid.Items.Add(t);
        }

        private void Lb_rapid_KeyUp(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Delete)
            {
                int i = lb_rapid.SelectedIndex;
                if (i > -1)
                {
                    lb_rapid.Items.RemoveAt(i);
                }
            }
        }
    }

    public class RapidTime
    {
        private readonly int _center;
        private readonly int _span;

        public RapidTime(int h, int m, int span)
        {
            _center = h * 60 + m;
            _span = span;
        }

        // Time of day only, wraps around midnight
        public bool IsInSpan(DateTime dt)
        {
            double d = ((dt.TimeOfDay.TotalMinutes - _center + 720) % 1440 + 1440) % 1440 - 720;
            return Math.Abs(d) <= _span;
        }
    }

    
}
