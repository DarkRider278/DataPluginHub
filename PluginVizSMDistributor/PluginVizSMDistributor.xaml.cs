using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VIZCommunicator;
using InterfaceVizSMDistributor;
using System.Threading.Tasks;
using HelpUtility;


namespace PluginVizSMDistributor
{
    /// <summary>
    /// Interaction logic for PluginVizSMDistributor.xaml
    /// </summary>
    public partial class PluginVizSMDistributor : IVizSMDistributor
    {
        private const int PoolCount = 4;

        private readonly PoolEntryList[] _pools = new PoolEntryList[PoolCount];

        public PluginVizSMDistributor()
        {
            _pluginName = "VIZSMDISTRIBUTOR";
            _description = "Viz SM Distributor";
            InitializeComponent();

            for (int i = 0; i < _pools.Length; i++)
            {
                _pools[i] = new PoolEntryList();
            }
        }

        private void Btn_viz_add_1_Click(object sender, RoutedEventArgs e)
        {
            if (!Int32.TryParse(tb_viz_port.Text, out int port) || port < 1 || port > 65535)
            {
                LogMessageError("Invalid port: " + tb_viz_port.Text);
                return;
            }

            if (string.IsNullOrWhiteSpace(tb_viz_adress.Text))
            {
                LogMessageError("Address is empty");
                return;
            }

            PoolEntry pe = new PoolEntry(tb_viz_description.Text, tb_viz_adress.Text.Trim(), port,
                rb_udp.IsChecked == true, rb_map_com.IsChecked == true ? 0 : 1);
            int p = Int32.Parse((string)((Button)sender).Tag);

            if (p >= 1 && p <= PoolCount)
            {
                _pools[p - 1].EntryList.Add(pe);
            }

            UpdatePoolList();
        }

        private void UpdatePoolList()
        {
            ListBox[] listBoxes = { lb_pool_1, lb_pool_2, lb_pool_3, lb_pool_4 };

            for (int i = 0; i < _pools.Length; i++)
            {
                listBoxes[i].Items.Clear();
                foreach (PoolEntry entry in _pools[i].EntryList)
                {
                    listBoxes[i].Items.Add(entry.Description);
                }
            }
        }

        private string PoolFile(int index)
        {
            return System.IO.Path.Combine(_pluginPath, "pool_" + (index + 1) + ".xml");
        }

        private void DisconnectAll()
        {
            foreach (PoolEntryList pool in _pools)
            {
                foreach (PoolEntry entry in pool.EntryList)
                {
                    entry.Disconnect();
                }
            }
        }

        public override List<string> GetSettings()
        {
            for (int i = 0; i < _pools.Length; i++)
            {
                SerializeHelper.SaveXml<PoolEntryList>(_pools[i], PoolFile(i));
            }

            return base.GetSettings();
        }

        public override void SetSettings(List<string> setting)
        {
            base.SetSettings(setting);

            DisconnectAll();
            for (int i = 0; i < _pools.Length; i++)
            {
                _pools[i] = SerializeHelper.LoadXml<PoolEntryList>(PoolFile(i));
            }

            UpdatePoolList();
        }

        public override void Close()
        {
            DisconnectAll();
            base.Close();
        }

        public override void InternData(string source, string data)
        {
            SetData(data);
        }

        private void Btn_viz_send_1_Click(object sender, RoutedEventArgs e)
        {
            int p = Int32.Parse((string)((Button)sender).Tag);
            SendData(p, tb_viz_test_key.Text, cb_viz_test_time.IsChecked == true ? DateTime.Now.ToLongTimeString() : tb_viz_test_value.Text);
        }

        private void Lb_pool_1_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int p = Int32.Parse((string)((ListBox)sender).Tag);

            int index = ((ListBox)sender).SelectedIndex;
            if (index < 0)
                return;

            PoolEntry pe = null;
            if (p >= 1 && p <= PoolCount)
            {
                pe = _pools[p - 1].EntryList[index];
            }

            if (pe != null)
            {
                tb_viz_adress.Text = pe.Adress;
                tb_viz_description.Text = pe.Description;
                tb_viz_port.Text = pe.Port.ToString();
                rb_tcp.IsChecked = !pe.UseUdp;
                rb_udp.IsChecked = pe.UseUdp;
                rb_map_com.IsChecked = pe.Map == 0;
                rb_map_system.IsChecked = pe.Map == 1;
            }
        }

        private void Lb_pool_1_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete)
            {
                int p = Int32.Parse((string)((ListBox)sender).Tag);

                int index = ((ListBox)sender).SelectedIndex;
                if (index < 0)
                    return;

                if (p >= 1 && p <= PoolCount)
                {
                    PoolEntry pe = _pools[p - 1].EntryList[index];
                    pe.Disconnect();
                    _pools[p - 1].EntryList.RemoveAt(index);
                }

                UpdatePoolList();
            }
        }

        private void Lb_pool_1_MouseUp(object sender, MouseButtonEventArgs e)
        {
            Lb_pool_1_SelectionChanged(sender, null);
        }

        public override void SetData(string data)
        {
            try
            {
                // The value may be empty or contain "###", so split into 3 parts only and keep empty entries
                string[] parts = data.Split(new[] { "###" }, 3, StringSplitOptions.None);
                if (parts.Length < 3)
                {
                    LogMessageError("Set Data : expected POOL###KEY###VALUE, got: " + data);
                    return;
                }

                SendData(Int32.Parse(parts[0]), parts[1], parts[2]);
            }
            catch (Exception e)
            {
                LogMessageError("Set Data : " + e.Message);
            }
        }

        public void EntryError(string msg)
        {
            LogMessageError(msg);
        }

        public bool SendData(int pool, string key, string value)
        {
            if (pool == 0)
            {
                bool r = true;
                for (int i = 1; i <= PoolCount; i++)
                {
                    r &= SendData(i, key, value);
                }
                return r;
            }

            if (pool < 1 || pool > PoolCount)
            {
                LogMessageError("Invalid pool: " + pool);
                return false;
            }

            bool ok = true;
            foreach (PoolEntry pe in _pools[pool - 1].EntryList)
            {
                try
                {
                    pe.Init(this);

                    if (!pe.Active)
                        pe.Connect();
                    _ = pe.Send(key, value);
                }
                catch (Exception e)
                {
                    LogMessageError("Process external Data (" + pe.Description + ") : " + e.Message);
                    ok = false;
                }
            }

            return ok;
        }

        public override string GetPluginInfo()
        {
            string s =
                "\nPlugin: " + PluginName + "\n\n" +
                "Description:\n" +
                "Send SM commands to Viz machine.\n\n" +
                "External Commands:\n" +
                "POOL###KEY###VALUE\n\tSend Key/Value to Machine in Pool(1-4), 0 = all pools (VALUE may be empty)";
            return s;
        }
    }

    public class PoolEntryList
    {
        private List<PoolEntry> _entryList;

        public PoolEntryList()
        {
            _entryList = new List<PoolEntry>();
        }

        public List<PoolEntry> EntryList
        {
            get { return _entryList; }
            set { _entryList = value; }
        }
    }

    public class PoolEntry
    {
        private VIZCommunicator.VizSharedMemoryCommands _commmands;
        private PluginVizSMDistributor _master;

        public PoolEntry()
        { }

        public PoolEntry(string desc, string adr, int port, bool useudp, int map)
        {
            Description = desc;
            Adress = adr;
            Port = port;
            UseUdp = useudp;
            Map = map;
        }

        public bool Active
        {
            get { return _commmands != null && _commmands.Active; }
        }

        public string Description { get; set; }

        public string Adress { get; set; }

        public int Port { get; set; }

        public bool UseUdp { get; set; }

        // 0 = Com, 1 = System
        public int Map { get; set; }

        public void Init(PluginVizSMDistributor master)
        {
            if (_commmands == null)
            {
                _commmands = new VizSharedMemoryCommands();
                _commmands.RemoteMachine = Adress;
                _commmands.RemotePort = Port;
                _commmands.UseUdp = UseUdp;
                _master = master;
            }
        }

        public void Connect()
        {
            if (_commmands != null)
            {
                _commmands.Active = true;
            }
        }

        public void Disconnect()
        {
            VizSharedMemoryCommands commands = _commmands;
            _commmands = null;
            if (commands == null)
                return;

            try
            {
                commands.Active = false;
                commands.Dispose();
            }
            catch (Exception e)
            {
                _master?.EntryError("Disconnect (" + Description + ") : " + e.Message);
            }
        }

        public async Task Send(string key, string value)
        {
            VizSharedMemoryCommands commands = _commmands;
            await Task.Run(() => Runner(commands, key, value));
        }

        private void Runner(VizSharedMemoryCommands commands, string key, string value)
        {
            try
            {
                switch (Map)
                {
                    case 0:
                        commands.SetSmVizCommunication(key, value);
                        break;
                    case 1:
                        commands.SetSmSystem(key, value);
                        break;
                }
            }
            catch (Exception e)
            {
                _master?.EntryError(e.Message);
            }
        }
    }
}
