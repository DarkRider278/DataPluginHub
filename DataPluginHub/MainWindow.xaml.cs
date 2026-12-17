using System.Runtime.Loader;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using log4net;
using PluginInterface;
using TcpServerPlugin;
using Path = System.IO.Path;

[assembly: log4net.Config.XmlConfigurator(ConfigFile = "logconfig.xml", Watch = true)]

namespace DataPluginHub
{
    /// <summary>
    /// Interaktionslogik für MainWindow.xaml
    /// </summary>
    public partial class MainWindow
    {
        private static readonly ILog Log = LogManager.GetLogger("MAIN");
        private readonly List<IPlugin> _plugins;

        private readonly List<Subscriber> _subscribers;

        private readonly List<Clientdata> _clients;

        private TcpServerMulti _tcpServer;

        private readonly DispatcherTimer _guiTimer;
        private bool _updateGui;
        private bool _supressmessage;
        private bool _logstacktrace;
        private bool _skipSave;
        private List<ExceData> _execute = new List<ExceData>();
        private bool _autoclose;
        private string _closemsg = "";
        private readonly object _subLock = new object();

        readonly object _lock=new object();
        public MainWindow()
        {
            _plugins=new List<IPlugin>();

            _subscribers=new List<Subscriber>();

            _clients=new List<Clientdata>();
            _updateGui = false;

            List<string> lp = new List<string>();
            List<ExceData> execute = new List<ExceData>();
            bool startserver = false;
            bool autoclose = false;
            bool printinfo = false;
            string closemsg = "";
            

            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1)
            {
                if (args[1].Contains("?") || args[1].Contains("help") || !args[1].StartsWith("/"))
                {
                    Console.WriteLine("\nDataPluginHub [/LP pluginfolder] [/SERVERSTART] [/EXC pluginname para] [/CLOSE [msg]] [/PINFO]");
                    Console.WriteLine("___________________________________________________________________________________________________________________\n");
                    Console.WriteLine("/LP\n\tLoad Plugin from folder");
                    Console.WriteLine("pluginfolder\n\tPlugin folder");
                    Console.WriteLine("/SERVERSTART\n\tStart server");
                    Console.WriteLine("/EXC\n\tExecute plugin command");
                    Console.WriteLine("pluginname\n\tPlugin name");
                    Console.WriteLine("para\n\tPlugin parameters, seperate by ###");
                    Console.WriteLine("/CLOSE\n\tAuto close after execution");
                    Console.WriteLine("msg\n\tSuccess close message");
                    Console.WriteLine("/PINFO\n\tPrint Plugin info");

                    Application.Current.Shutdown();
                    return;
                }

                
                int pc = 1;

                while(pc<args.Length)
                {
                    switch (args[pc])
                    {
                        case "/LP":
                        {
                            if (pc + 1 >= args.Length)
                            {
                                Log.Error("Missing Argument, Index: " + (pc + 1));
                                pc++;
                                continue;
                            }

                            if (args[pc + 1].StartsWith("/"))
                            {
                                Log.Error("Wrong Argument, Index: " + (pc + 1));
                                pc++;
                            }
                            else
                            {
                                lp.Add(args[pc + 1].Trim());
                                pc = pc + 2;
                            }
                            break;
                        }
                        case "/SERVERSTART":
                            startserver = true;
                            pc++;
                            break;
                        case "/PINFO":
                            printinfo = true;
                            pc++;
                            break;
                        case "/EXC":
                            if (pc + 1 >= args.Length)
                            {
                                Log.Error("Missing Argument, Index: " + (pc + 1));
                                pc++;
                                continue;
                            }
                            if (pc + 2 >= args.Length)
                            {
                                Log.Error("Missing Argument, Index: " + (pc + 2));
                                pc++;
                                continue;
                            }
                            if (args[pc + 1].StartsWith("/"))
                            {
                                Log.Error("Wrong Argument, Index: " + (pc + 1));
                                pc++;
                                continue;
                            }
                            if (args[pc + 2].StartsWith("/"))
                            {
                                Log.Error("Wrong Argument, Index: " + (pc + 2));
                                pc++;
                                continue;
                            }
                            execute.Add(new ExceData(args[pc + 1], args[pc + 2]));
                            pc = pc + 3;
                            break;
                        case "/CLOSE":
                            if (pc + 1 < args.Length)
                            {
                                if (!args[pc + 1].StartsWith("/"))
                                {
                                    closemsg = args[pc + 1];
                                    pc++;
                                }
                            }

                            autoclose = true;
                            pc++;
                            break;
                        default:
                            pc++;
                            break;
                    }

                }
            }

            InitializeComponent();
            Height = SystemParameters.PrimaryScreenHeight / 2.0;
            Width= SystemParameters.PrimaryScreenWidth / 2.0;

            Log.Debug("DEBUG Message On");
            Log.Info("INFO Message On");
            Log.Warn("WARN Message On");
            Log.Error("ERROR Message On");
            Log.Fatal("FATAL Message On");

            //lp.Add("PluginAutoProjectArchive");
            LoadPlugins(lp);

            if (printinfo)
            {
                foreach (IPlugin plugin in _plugins)
                {
                    Console.Write(plugin.GetPluginInfo());
                    Console.WriteLine();
                }
                _skipSave = true;
                Application.Current.Shutdown();
                return;
            }

            _guiTimer = new DispatcherTimer();
            _guiTimer.Interval = new TimeSpan(0, 0, 0, 0, 200);
            _guiTimer.Tick += _guiTimer_Tick; ;
            _guiTimer.Start();

            LoadSettings();
            Log.Info("Init Complete");

            _execute = execute;
            _autoclose = autoclose;
            _closemsg = closemsg;
        }

        private void _guiTimer_Tick(object sender, EventArgs e)
        {
            
            lock (_lock)
            {
                if (lb_clients.Items.Count != _clients.Count || _updateGui)
                {
                    _updateGui = false;
                    lb_clients.Items.Clear();
                    foreach (Clientdata clientdata in _clients)
                    {
                        ListBoxItem lbi = new ListBoxItem();
                        lbi.Content = "Client: " + clientdata.ToSting();
                        lbi.Tag = clientdata.ID;
                        lb_clients.Items.Add(lbi);
                    }
                    
                }

                foreach (Clientdata item in _clients)
                {
                    string tt = "Client " + item.ID;
                    if (item.IsCC)
                        tt = tt + "\nis Control Center";
                    foreach (string s in item.Subs)
                    {
                        tt = tt + "\nSubcript for " + s;
                    }

                    foreach (ListBoxItem boxItem in lb_clients.Items)
                    {
                        if (Equals(boxItem.Tag, item.ID))
                        {
                            boxItem.ToolTip = tt;
                            break;
                        }
                    }
                }
            }
        }

        private void _tcpServer_ReceiveMsg(TcpClientData sender, string msg)
        {
            try
            {
                HandleMessage(sender, msg);
            }
            catch (IndexOutOfRangeException)
            {
                Log.WarnFormat("Invalid Protocol Parameter: {0}", msg);
            }
            catch (Exception exception)
            {
                Log.ErrorFormat("Error handling message '{0}': {1}", msg, exception.Message);
            }
        }

        private void HandleMessage(TcpClientData sender, string msg)
        {
            //CMD|PLUGIN|PARA1|PARA2|...
            string[] data = msg.Split(new[] {"|"}, StringSplitOptions.RemoveEmptyEntries);
            if(data.Length<1)
                return;
            Log.InfoFormat("Get External Command: {0}",msg);
            switch (data[0])
            {
                case "CCPROTOCOL":
                    sender.SetCCProtocol(2,3);
                    UpdateClientData(sender.ID,"CC","");
                    break;
                case "ENCODING":
                    Log.InfoFormat("Set Client Encoding to {0}", data[1]);
                    switch (data[1])
                    {
                        case "UTF8":
                            sender.Encoding=Encoding.UTF8;
                            break;
                        case "LATIN":
                            sender.Encoding=Encoding.Latin1;
                            break;
                        case "ASCII":
                            sender.Encoding=Encoding.ASCII;
                            break;
                        case "UTF16":
                        case "UNICODE":
                            sender.Encoding = Encoding.Unicode;
                            break;
                        case "UTF32":
                            sender.Encoding = Encoding.UTF32;
                            break;
                        default:
                            Log.WarnFormat("Unkown Client Encoding: {0} -> no Change", data[1]);
                            break;
                    }
                    break;
                case "ECHO":
                case "PING":
                    Log.Info("Echoing...");
                    if(data.Length>1)
                        sender.WriteData(data[1]);
                    else
                        sender.WriteData(DateTime.Now.ToLongTimeString());
                    break;
                case "EXIT":
                    RemoveSubcriber(sender, "ALLSUB");
                    UpdateClientData(sender.ID, "EXIT", "");
                    sender.Dispose();
                    break;
                case "GETDATA":
                    bool found = false;
                    foreach (IPlugin plugin in _plugins)
                    {
                        if (plugin.PluginName == data[1])
                        {
                            found = true;
                            sender.WriteData(plugin.GetData(msg));
                        }
                    }
                    if (!found)
                    {
                        Log.WarnFormat("GETDATA: Plugin {0} not found", data[1]);
                        sender.WriteData("ERROR|GETDATA|" + data[1] + "|Plugin not found");
                    }
                    break;
                case "SETDATA":
                    foreach (IPlugin plugin in _plugins)
                    {
                        if (plugin.PluginName == data[1])
                        {
                            if(data.Length>2)
                                plugin.SetData(data[2]);
                            else
                                Log.Warn("SETDATA -> No Payload");
                        }
                    }
                    break;
                case "SUBSCRIBE":
                    AddSubcriber(sender,data[1]);
                    UpdateClientData(sender.ID, "SUB", data[1]);
                    break;
                case "UNSUBSCRIBE":
                    RemoveSubcriber(sender,data[1]);
                    UpdateClientData(sender.ID, "USUB", data[1]);
                    break;
                case "SETNAME":
                    UpdateClientData(sender.ID, "NAME", data[1]);
                    sender.Name = data[1];
                    _updateGui = true;
                    break;
                    
            }
            
        }

        private void UpdateClientData(string id, string what, string info)
        {
            lock (_lock)
            {
                for (int i = 0; i < _clients.Count; i++)
                {
                    if (_clients[i].ID == id)
                    {
                        switch (what)
                        {
                            case "CC":
                                _clients[i].IsCC = true;
                                break;
                            case "SUB":
                                if (!_clients[i].Subs.Contains(info))
                                    _clients[i].Subs.Add(info);
                                break;
                            case "USUB":
                                _clients[i].Subs.Remove(info);
                                break;
                            case "EXIT":
                                _clients.RemoveAt(i);
                                break;
                            case "NAME":
                                _clients[i].Name = info;
                                break;
                        }

                        break;
                    }
                }
            }
        }

        private void AddSubcriber(TcpClientData client, string plugin)
        {
            lock (_subLock)
            {
                Subscriber s = _subscribers.FirstOrDefault(x => x.PluginName == plugin);
                if (s == null)
                {
                    s = new Subscriber(plugin);
                    _subscribers.Add(s);
                }
                s.AddClient(client);
            }
            OnOffSubscriber(plugin, true);
            Log.InfoFormat("Add Subcriber for Plugin {0}", plugin);
        }

        private void RemoveSubcriber(TcpClientData client, string plugin)
        {
            List<string> emptied = new List<string>();
            lock (_subLock)
            {
                foreach (Subscriber subcriber in _subscribers)
                {
                    if (plugin != "ALLSUB" && subcriber.PluginName != plugin)
                        continue;

                    if (subcriber.RemoveClient(client))
                    {
                        Log.InfoFormat("Remove Subcriber for Plugin {0}", subcriber.PluginName);
                        if (subcriber.Client.Count < 1)
                            emptied.Add(subcriber.PluginName);
                    }

                    if (plugin != "ALLSUB")
                        break;
                }
            }

            foreach (string name in emptied)
                OnOffSubscriber(name, false);
        }

        private void OnOffSubscriber(string plugin, bool onoff)
        {
            foreach (IPlugin plugin1 in _plugins)
            {
                if (plugin1.PluginName == plugin)
                {
                    plugin1.ActiveSubscriber = onoff;
                    return;
                }

            }
        }

        private void _tcpServer_ClientConnected(TcpClientData sender, string msg)
        {
            Log.Info(msg);
            Clientdata cd=new Clientdata(sender.ID);
            lock (_lock)
            {
                
                _clients.Add(cd);
            }
        }

        private static PluginLoadContext _currentContext;
        private static readonly List<PluginLoadContext> _contexts = new List<PluginLoadContext>();

        static MainWindow()
        {
            // WPF resolves pack URIs (XAML resources) through the default context, so fall back to the plugin contexts
            AssemblyLoadContext.Default.Resolving += (ctx, name) =>
            {
                if (name.Name == null)
                    return null;
                List<PluginLoadContext> candidates = new List<PluginLoadContext>();
                if (_currentContext != null)
                    candidates.Add(_currentContext);
                candidates.AddRange(_contexts);
                foreach (PluginLoadContext c in candidates)
                {
                    Assembly found = c.TryLoad(name);
                    if (found != null)
                        return found;
                }
                return null;
            };
        }

        private void LoadPlugins(List<string> folder)
        {
            Log.Info("Loading Plugins...");

            string[] subpath =  Directory.GetDirectories(AppDomain.CurrentDomain.BaseDirectory, "*", SearchOption.TopDirectoryOnly);
            foreach (string path in subpath)
            {
                if (folder.Count > 0)
                {
                    bool use = false;
                    string dirName = Path.GetFileName(path);

                    foreach (string s in folder)
                    {
                        if (dirName.Equals(s.Trim().TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                        {
                            use = true;
                            break;
                        }
                    }

                    if(!use)
                        continue;
                }
                    
                if (path.Contains(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"_")))
                {
                    Log.InfoFormat("Ignoring Path: {0}",path);
                    continue;
                }
                //if(path.Contains("\\amd64")||path.Contains("\\i386"))
                //    continue;
                Regex alphanumeric=new Regex("^[A-Z]+[A-Z0-9]{2,}$"); 
                var loaded = false;
                string[] ps = Directory.GetFiles(path, "*.dll");
                foreach (string s in ps)
                {
                    if (s.Contains("PluginInterface",StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!ReferencesPluginInterface(s))
                        continue;
                    try
                    {
                        _currentContext = new PluginLoadContext(s);
                        _contexts.Add(_currentContext);
                        Assembly a = _currentContext.LoadFromAssemblyPath(s);
                        Type[] t = a.GetExportedTypes();
                        foreach (Type type in t)
                        {
                            if (typeof(IPlugin).IsAssignableFrom(type))
                            {
                                System.Diagnostics.FileVersionInfo fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(a.Location);
                                string version = fvi.FileVersion;
                                Log.InfoFormat("Load Plugin: {0} Version: {1}", Path.GetFileName(s),version);
                                IPlugin p = (IPlugin) Activator.CreateInstance(type);
                                string pppp = Path.Combine(path, Path.GetFileName(s) + ".ini");
                                if (File.Exists(pppp))
                                {
                                    string d = File.ReadAllText(pppp);
                                    string[] setting = d.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                    foreach (string set in setting)
                                    {
                                        try
                                        {
                                            string[] s2 = set.Split(new[] { "==" }, StringSplitOptions.None);
                                            if (s2[0] == "PLUGINNAME")
                                            {
                                                if (alphanumeric.IsMatch(s2[1].Trim()))
                                                {
                                                    p.PluginName = s2[1].Trim();
                                                    Log.InfoFormat("Plugin {0} has new name:{1}", Path.GetFileName(s),s2[1].Trim());
                                                }
                                                else
                                                {
                                                    Log.Warn("New PLUGINNAME has not correct format, only uppercase and numbers, start with 1 letter, minimun 3 chars");
                                                }
                                            }
                                            if (s2[0] == "DESCRIPTION")
                                            {
                                                if(!String.IsNullOrEmpty(s2[1].Trim()))
                                                    p.Description = s2[1].Trim();
                                            }
                                        }
                                        catch (Exception exception)
                                        {
                                            Log.WarnFormat("Invalid ini line '{0}' in {1}: {2}", set.Trim(), pppp, exception.Message);
                                        }
                                    }
                                }
                                p.PluginPath = path;
                                if (_plugins.Any(x => x.PluginName == p.PluginName))
                                    Log.WarnFormat("Duplicate PluginName {0} in {1}, set a unique PLUGINNAME in {2}.ini", p.PluginName, path, Path.GetFileName(s));

                                if (File.Exists(Path.Combine(path, "setting.ini")))
                                {
                                    p.SetSettings(new List<string>(File.ReadAllText(Path.Combine(path, "setting.ini")).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)));
                                }

                                
                                p.OnData += P_OnData;
                                p.OnLogMsg += P_OnOnLogMsg;
                                p.OnInterData += P_OnInterData;
                                p.OnOtherPlugin += P_OnOtherPlugin;
                                p.Owner = this;
                                _plugins.Add(p);
                                if (p.Typ == 1)
                                {
                                    TabItem ti = new TabItem();
                                    ti.Header = p.Description;
                                    ti.Content = p;
                                    ((UserControl) ti.Content).Width = Double.NaN;
                                    ((UserControl) ti.Content).Height = Double.NaN;
                                    tc_addins.Items.Add(ti);
                                }

                                //p.Init();
                                loaded = true;
                                break;
                            }
                        }

                        if (loaded)
                            break;
                    }
                    catch (BadImageFormatException)
                    {
                        Log.Info("No Plugin Dll: "+s);
                    }
                    catch (Exception e)
                    {
                        Log.ErrorFormat("Dll Load Error {0}:{1}{2}",s,e.Message,e.InnerException != null ? " -> " + e.InnerException : "");
                    }
                }
            }
        }

        private static bool ReferencesPluginInterface(string file)
        {
            try
            {
                using (FileStream fs = File.OpenRead(file))
                using (PEReader pe = new PEReader(fs))
                {
                    if (!pe.HasMetadata)
                        return false;
                    MetadataReader md = pe.GetMetadataReader();
                    foreach (AssemblyReferenceHandle handle in md.AssemblyReferences)
                    {
                        string name = md.GetString(md.GetAssemblyReference(handle).Name);
                        if (name.Equals("PluginInterface", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            catch (Exception exception)
            {
                Log.DebugFormat("Skip {0}: {1}", file, exception.Message);
            }
            return false;
        }

        private PluginBase P_OnOtherPlugin(string target)
        {
            foreach (IPlugin p in _plugins)
            {
                if (p.PluginName == target)
                {
                    return p.GetPlugin();
                }
            }

            return null;
        }

        private void P_OnInterData(string source, string target, string data)
        {
            foreach (IPlugin p in _plugins)
            {
                if (p.PluginName == target)
                {
                    p.InternData(source,data);
                }
            }
        }

        private void P_OnOnLogMsg(int level, string pluginname, string msg,string stacktrace,bool supress)
        {
            if (_supressmessage && supress)
                return;
            switch (level)
            {
                case 0:
                    Log.DebugFormat("{0} - {1}",pluginname,msg);
                    break;
                case 1:
                    Log.InfoFormat("{0} - {1}", pluginname, msg);
                    break;
                case 2:
                    Log.WarnFormat("{0} - {1}", pluginname, msg);
                    break;
                case 3:
                    Log.ErrorFormat("{0} - {1}", pluginname, msg);
                    if(_logstacktrace && !string.IsNullOrEmpty(stacktrace))
                        Log.Error(stacktrace);
                    break;
            }
        }

        private void P_OnData(string pluginname, string data)
        {
            TcpClientData[] clients;
            lock (_subLock)
            {
                Subscriber subscriber = _subscribers.FirstOrDefault(s => s.PluginName == pluginname);
                if (subscriber == null)
                    return;
                clients = subscriber.Client.ToArray();
            }

            bool repeat = false;
            for (int i = clients.Length - 1; i >= 0; i--)
            {
                TcpClientData clientData = clients[i];
                try
                {
                    clientData.WriteData(data);
                }
                catch (Exception exception)
                {
                    Log.WarnFormat("Write to client {0} failed: {1}", clientData.IDName, exception.Message);
                    continue;
                }
                if (!_supressmessage)
                {
                    if (repeat)
                        Log.DebugFormat("Repeat OUT {0} -> {1}", pluginname, clientData.IDName);
                    else
                    {
                        Log.DebugFormat("OUT {0} -> {1} : {2}", pluginname, clientData.IDName, data);
                        repeat = true;
                    }
                }
            }
        }

        private void Wnd_main_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _guiTimer?.Stop();
            if (!_skipSave)
                SaveAllSettings();
            //foreach (var item in tc_addins.Items)
            if (_tcpServer != null)
            {
                _tcpServer.Dispose();
                _tcpServer = null;
                Log.Info("TCP Server Closing");
            }
            foreach (IPlugin p in _plugins)
            {
                string name = "";
                try
                {
                    name = p.PluginName;
                    p.Close();
                }
                catch (Exception exception)
                {
                    Log.Error("Error on Close " + name + ": " + exception.Message);
                    MessageBox.Show("Error Close: " + name + "" + exception.Message, "Error", MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }

        }

        private void SaveAllSettings()
        {
            string s = string.Format("serverport=={0}", tb_serverport.Text);
            s = string.Format("{2}\n{0}=={1}", "supresslog", cb_supress.IsChecked, s);
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "setting.ini"), s);

            foreach (IPlugin p in _plugins)
            {
                string name="";
                try
                {
                    name = "No Name";
                    string path = p.PluginPath;
                    name = p.PluginName;
                    List<string> set = p.GetSettings();
                    File.WriteAllText(Path.Combine(path, "setting.ini"), string.Join("\n", set));
                }
                catch (Exception exception)
                {
                    Log.Error("Error on Save Setting "+name +": " + exception.Message);
                    MessageBox.Show("Error on Save Setting: " + name + "" + exception.Message, "Error", MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private void LoadSettings()
        {
            string s0 = "";
            if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "setting.ini")))
                s0=File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"setting.ini"));
            string[] set = s0.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string s in set)
            {
                try
                {
                    string[] s2 = s.Split(new[] {"=="}, StringSplitOptions.None);
                    switch (s2[0])
                    {
                        case "serverport":
                            tb_serverport.Text = s2[1];
                            break;
                        case "supresslog":
                            cb_supress.IsChecked=Boolean.Parse(s2[1]);
                            _supressmessage = cb_supress.IsChecked == true;
                            break;
                    }
                }
                catch (Exception exception)
                {
                    Log.WarnFormat("Invalid setting line '{0}': {1}", s.Trim(), exception.Message);
                }
            }
        }

        private void Btn_server_Click(object sender, RoutedEventArgs e)
        {
            if (_tcpServer!=null)
            {
                _tcpServer.Dispose();
                _tcpServer = null;
                Log.Info("TCP Server Closing");
                btn_server.Content = "Start Server";
            }
            else
            {
                try
                {
                    _tcpServer = new TcpServerMulti(Int32.Parse(tb_serverport.Text));
                    _tcpServer.ClientConnected += _tcpServer_ClientConnected;
                    _tcpServer.ReceiveMsg += _tcpServer_ReceiveMsg;
                    _tcpServer.ClientTerminated += _tcpServer_ClientTerminated;
                    _tcpServer.UseEndCode = true;
                    //_tcpServer.Encoding=Encoding.UTF8;
                    Log.Info("TCP Server Starting");
                    btn_server.Content = "Stop Server";
                }
                catch (Exception exception)
                {
                    Log.ErrorFormat("Error Starting Server: {0}",exception.Message);
                }
                
            }
        }

        private void _tcpServer_ClientTerminated(TcpClientData sender)
        {
            RemoveSubcriber(sender, "ALLSUB");
            lock (_lock)
            {
                for (int i = 0; i < _clients.Count; i++)
                {
                    if (_clients[i].ID == sender.ID)
                    {
                        _clients.RemoveAt(i);
                        return;
                    }
                }
            }
        }

        private void Cb_supress_Click(object sender, RoutedEventArgs e)
        {
            _supressmessage = cb_supress.IsChecked == true;
        }

        private void Btn_save_settings_Click(object sender, RoutedEventArgs e)
        {
            Log.Info("Manual Plugin Save");
            SaveAllSettings();
        }

        private void Cb_supress_Copy_Click(object sender, RoutedEventArgs e)
        {
            _logstacktrace = cb_logstacktrace.IsChecked == true;
        }

        private void Wnd_main_Loaded(object sender, RoutedEventArgs e)
        {
            foreach (IPlugin p in _plugins)
            {
                try
                {
                    p.Init();
                }
                catch (Exception exception)
                {
                    Log.ErrorFormat("Init of plugin {0} failed: {1}", p.PluginName, exception.Message);
                }
            }

            if (_execute.Count > 0)
            {
                Log.Info("Execute Commands");
                foreach (ExceData data in _execute)
                {
                    Log.InfoFormat("Execute: {0} -> {1}", data.Name, data.Para);
                    try
                    {
                        P_OnInterData("CMDLINE", data.Name, data.Para);
                    }
                    catch (Exception exception)
                    {
                        Log.ErrorFormat("Execute {0} failed: {1}", data.Name, exception.Message);
                    }
                }
                Log.Info("Finish Execute Commands");
            }

            if (_autoclose)
            {
                if (_closemsg != "")
                {
                    MessageBox.Show(_closemsg, "Close", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                Close();
            }
        }
    }

    public class Clientdata
    {
        public string ID { get; set; }

        public string Name { get; set; }
        public bool IsCC { get; set; }
        public List<string> Subs { get; set; }

        public Clientdata(string id)
        {
            ID = id;
            IsCC = false;
            Subs=new List<string>();
            Name = "";
        }

        public string ToSting()
        {
            return ID + (Name != "" ? " - " + Name : "");
        }
    }

    public class ExceData
    {
        public string Name { get; set; }
        public string Para { get; set; }
        public ExceData(string name,string para)
        {
            Name = name;
            Para = para;
        }
    }

    /// <summary>
    /// Own load context per plugin folder: every plugin gets its own dependency DLLs (via .deps.json or its folder),
    /// only PluginInterface is shared with the main program.
    /// </summary>
    public class PluginLoadContext : AssemblyLoadContext
    {
        private readonly string _folder;
        private readonly AssemblyDependencyResolver _resolver;

        public PluginLoadContext(string pluginDll) : base(Path.GetFileNameWithoutExtension(pluginDll))
        {
            _folder = Path.GetDirectoryName(pluginDll);
            _resolver = new AssemblyDependencyResolver(pluginDll);
        }

        public Assembly TryLoad(AssemblyName assemblyName)
        {
            // Direct lookup in this plugin folder without falling back to the default context
            Assembly loaded = Assemblies.FirstOrDefault(a => string.Equals(a.GetName().Name, assemblyName.Name, StringComparison.OrdinalIgnoreCase));
            return loaded ?? Load(assemblyName);
        }

        // Contract assemblies shared between plugins (e.g. InterfaceVizSMDistributor) must exist only once,
        // otherwise casts between plugins fail. Convention: assembly name starts with "Interface"; the first loaded copy wins.
        private static readonly Dictionary<string, Assembly> SharedAssemblies = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        protected override Assembly Load(AssemblyName assemblyName)
        {
            if (string.Equals(assemblyName.Name, "PluginInterface", StringComparison.OrdinalIgnoreCase))
                return null;

            bool shared = assemblyName.Name != null && assemblyName.Name.StartsWith("Interface", StringComparison.OrdinalIgnoreCase);
            if (shared)
            {
                lock (SharedAssemblies)
                {
                    if (SharedAssemblies.TryGetValue(assemblyName.Name, out Assembly existing))
                        return existing;
                    Assembly loaded = LoadFromPlugin(assemblyName);
                    if (loaded != null)
                        SharedAssemblies[assemblyName.Name] = loaded;
                    return loaded;
                }
            }
            return LoadFromPlugin(assemblyName);
        }

        private Assembly LoadFromPlugin(AssemblyName assemblyName)
        {
            string path = _resolver.ResolveAssemblyToPath(assemblyName);
            if (path == null && assemblyName.Name != null)
            {
                string candidate = Path.Combine(_folder, assemblyName.Name + ".dll");
                if (File.Exists(candidate))
                    path = candidate;
            }
            return path != null ? LoadFromAssemblyPath(path) : null;
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            string path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            return path != null ? LoadUnmanagedDllFromPath(path) : IntPtr.Zero;
        }
    }
}