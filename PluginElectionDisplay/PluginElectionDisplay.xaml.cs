using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Timers;
using PluginInterface;

namespace PluginElectionDisplay
{
    /// <summary>
    /// Interaction logic for .xaml
    /// </summary>
    public partial class ElectionDisplay : PluginBase
    {
        string[] _split = new string[] { ";" };

        private readonly Timer _updateTimer;
        private ObservableCollection<DisplayData> _display;

        private Dictionary<string, string> _lines;
        private readonly object _lock = new object();
        private volatile bool _closed;

        public ElectionDisplay()
        {
            _pluginName = "ELECTIONDISPLAY";
            _description = "Election Display";
            Display = new ObservableCollection<DisplayData>();
            _lines = new Dictionary<string, string>();
            InitializeComponent();

            _updateTimer = new Timer(100) { AutoReset = false };
            _updateTimer.Elapsed += _updateTimer_Elapsed;
        }

        public ObservableCollection<DisplayData> Display
        {
            get { return _display; }
            set { _display = value; }
        }

        private delegate void NoParamDelegate();
        private void _updateTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            if (Dispatcher.CheckAccess())
            {
                UpdateList();
            }
            else
            {
                Dispatcher.BeginInvoke(new NoParamDelegate(UpdateList));
            }
        }

        void UpdateList()
        {

            string[] data;

            Display.Clear();
            lock (_lock)
            {
                foreach (KeyValuePair<string, string> keyValuePair in _lines)
                {
                    data = keyValuePair.Value.Split(_split, StringSplitOptions.None);
                    Display.Add(new DisplayData(data));
                }
            }
                 

        }

        public override void InternData(string source, string data)
        {
            if (data == "UPDATE")
            {
                if (!_closed)
                    _updateTimer.Start();
            }
            else
            {
                string[] d = data.Split(_split, StringSplitOptions.None);
                if (d.Length == 30)
                {
                    lock (_lock)
                    {
                        if (_lines.ContainsKey(d[0]))
                            _lines[d[0]] = data;
                        else
                            _lines.Add(d[0], data);
                    }
                            
                }
                else
                {
                    LogMessageWarn("Invalid data length received: " + d.Length);
                }
            }
        }

        public override string GetPluginInfo()
        {
            return "\n" + PluginName + ": " + Description + "\nINTERN: UPDATE, <gkz>;<description>;...\n";
        }

        public override void Close()
        {
            _closed = true;
            _updateTimer.Stop();
            _updateTimer.Dispose();
            base.Close();
        }
    }

    public class DisplayData
    {
        private string _gkz = "";
        private string _desc = "";
        private string _wb = "";
        private string _abg = "";
        private string _valid = "";
        private string _invalid = "";
        private string _pName_1 = "";
        private string _pCount_1 = "";
        private string _pName_2 = "";
        private string _pCount_2 = "";
        private string _pName_3 = "";
        private string _pCount_3 = "";
        private string _pName_4 = "";
        private string _pCount_4 = "";
        private string _pName_5 = "";
        private string _pCount_5 = "";
        private string _pName_6 = "";
        private string _pCount_6 = "";
        private string _pName_7 = "";
        private string _pCount_7 = "";
        private string _pName_8 = "";
        private string _pCount_8 = "";
        private string _pName_9 = "";
        private string _pCount_9 = "";
        private string _pName_10 = "";
        private string _pCount_10 = "";
        private string _pName_11 = "";
        private string _pCount_11 = "";
        private string _pName_12 = "";
        private string _pCount_12 = "";


        public DisplayData()
        {

        }

        public DisplayData(string[] data)
        {
            _gkz = data[0];
            _desc = data[1];
            _wb = data[2];
            _abg = data[3];
            _valid = data[4];
            _invalid = data[5];
            _pName_1 = data[6];
            _pCount_1 = data[7];
            _pName_2 = data[8];
            _pCount_2 = data[9];
            _pName_3 = data[10];
            _pCount_3 = data[11];
            _pName_4 = data[12];
            _pCount_4 = data[13];
            _pName_5 = data[14];
            _pCount_5 = data[15];
            _pName_6 = data[16];
            _pCount_6 = data[17];
            _pName_7 = data[18];
            _pCount_7 = data[19];
            _pName_8 = data[20];
            _pCount_8 = data[21];
            _pName_9 = data[22];
            _pCount_9 = data[23];
            _pName_10 = data[24];
            _pCount_10 = data[25];
            _pName_11 = data[26];
            _pCount_11 = data[27];
            _pName_12 = data[28];
            _pCount_12 = data[29];
        }
        

        public string Gkz
        {
            get { return _gkz; }
            set { _gkz = value; }
        }

        public string Wb
        {
            get { return _wb; }
            set { _wb = value; }
        }

        public string Valid
        {
            get { return _valid; }
            set { _valid = value; }
        }

        public string Invalid
        {
            get { return _invalid; }
            set { _invalid = value; }
        }

        public string Abg
        {
            get { return _abg; }
            set { _abg = value; }
        }

        public string PName1
        {
            get { return _pName_1; }
            set { _pName_1 = value; }
        }

        public string PCount1
        {
            get { return _pCount_1; }
            set { _pCount_1 = value; }
        }

        public string PName2
        {
            get { return _pName_2; }
            set { _pName_2 = value; }
        }

        public string PCount2
        {
            get { return _pCount_2; }
            set { _pCount_2 = value; }
        }

        public string PName3
        {
            get { return _pName_3; }
            set { _pName_3 = value; }
        }

        public string PCount3
        {
            get { return _pCount_3; }
            set { _pCount_3 = value; }
        }

        public string PName4
        {
            get { return _pName_4; }
            set { _pName_4 = value; }
        }

        public string PCount4
        {
            get { return _pCount_4; }
            set { _pCount_4 = value; }
        }

        public string PName5
        {
            get { return _pName_5; }
            set { _pName_5 = value; }
        }

        public string PCount5
        {
            get { return _pCount_5; }
            set { _pCount_5 = value; }
        }

        public string PName6
        {
            get { return _pName_6; }
            set { _pName_6 = value; }
        }

        public string PCount6
        {
            get { return _pCount_6; }
            set { _pCount_6 = value; }
        }

        public string PName7
        {
            get { return _pName_7; }
            set { _pName_7 = value; }
        }

        public string PCount7
        {
            get { return _pCount_7; }
            set { _pCount_7 = value; }
        }

        public string PName8
        {
            get { return _pName_8; }
            set { _pName_8 = value; }
        }

        public string PCount8
        {
            get { return _pCount_8; }
            set { _pCount_8 = value; }
        }

        public string PName9
        {
            get { return _pName_9; }
            set { _pName_9 = value; }
        }

        public string PCount9
        {
            get { return _pCount_9; }
            set { _pCount_9 = value; }
        }

        public string PName10
        {
            get { return _pName_10; }
            set { _pName_10 = value; }
        }

        public string PCount10
        {
            get { return _pCount_10; }
            set { _pCount_10 = value; }
        }

        public string PName11
        {
            get { return _pName_11; }
            set { _pName_11 = value; }
        }

        public string PCount11
        {
            get { return _pCount_11; }
            set { _pCount_11 = value; }
        }

        public string PName12
        {
            get { return _pName_12; }
            set { _pName_12 = value; }
        }

        public string PCount12
        {
            get { return _pCount_12; }
            set { _pCount_12 = value; }
        }

        public string Desc
        {
            get { return _desc; }
            set { _desc = value; }
        }
    }
}
