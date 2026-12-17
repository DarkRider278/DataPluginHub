using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PluginInterface
{
    public class PluginBase :UserControl,IPlugin
    {
        protected Window _owner;
        // 1 = plugin gets its own tab in the main window (default); other values: no tab
        protected int _typ = 1;
        protected string _pluginName = "PLUGINBASE";
        protected string _description = "Plugin  Base";
        protected bool _activeSubscriber;
        protected string _pluginPath;

        private const string SettingPrefix = "s_";
        private const string SettingSeparator = "==";
        private const string EncodedPrefix = "b64:";

        public int Typ => _typ;

        public string PluginName
        {
            get => _pluginName;
            set => _pluginName = value;
        }

        public string Description
        {
            get => _description;
            set => _description = value;
        }

        public bool ActiveSubscriber
        {
            get => _activeSubscriber;
            set => _activeSubscriber = value;
        }

        public string PluginPath
        {
            get => _pluginPath;
            set => _pluginPath = value;
        }

        public Window Owner
        {
            get { return _owner; }
            set { _owner = value; }
        }


        /* public PluginBase():base()
        {

        }*/

        /// <summary>
        /// Settings are marked by Tag="s_NAME" or Tag="s_NAME;option" (option "text" for ComboBox)
        /// </summary>
        private static bool TryParseTag(FrameworkElement o, out string name, out string opt)
        {
            name = null;
            opt = "";
            string t = o.Tag?.ToString();
            if (string.IsNullOrEmpty(t) || !t.StartsWith(SettingPrefix, StringComparison.Ordinal))
                return false;
            t = t.Substring(SettingPrefix.Length);
            int i = t.IndexOf(';');
            if (i >= 0)
            {
                opt = t.Substring(i + 1).ToLower();
                t = t.Substring(0, i);
            }
            name = t;
            return name.Length > 0;
        }

        /// <summary>
        /// Values with line breaks (or '#' in list items) are stored as "b64:" + Base64(UTF-8),
        /// all other values stay plain text, so existing setting files remain valid.
        /// </summary>
        private static string Encode(string s, bool listItem)
        {
            if (s == null)
                return "";
            if (s.IndexOfAny(new[] { '\r', '\n' }) >= 0
                || (listItem && s.IndexOf('#') >= 0)
                || s.StartsWith(EncodedPrefix, StringComparison.Ordinal))
                return EncodedPrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
            return s;
        }

        private static string Decode(string s)
        {
            if (s.StartsWith(EncodedPrefix, StringComparison.Ordinal))
            {
                try
                {
                    return Encoding.UTF8.GetString(Convert.FromBase64String(s.Substring(EncodedPrefix.Length)));
                }
                catch (FormatException)
                {
                    return s;
                }
            }
            return s;
        }

        private static string ReadSetting(FrameworkElement o, string opt)
        {
            if (typeof(TextBox) == o.GetType())
                return Encode(((TextBox)o).Text, false);
            if (typeof(CheckBox) == o.GetType())
                return string.Format("{0}", ((CheckBox)o).IsChecked);
            if (typeof(RadioButton) == o.GetType())
                return string.Format("{0}", ((RadioButton)o).IsChecked);
            if (typeof(ListBox) == o.GetType())
            {
                StringBuilder rlb = new StringBuilder();
                foreach (object i in ((ListBox)o).Items)
                    rlb.Append(Encode(i?.ToString(), true)).Append('#');
                return rlb.ToString();
            }
            if (typeof(ComboBox) == o.GetType())
            {
                if (opt == "text")
                    return Encode(((ComboBox)o).Text, false);
                return ((ComboBox)o).SelectedIndex.ToString();
            }
            if (typeof(Label) == o.GetType())
                return Encode(string.Format("{0}", ((Label)o).Content), false);
            return null;
        }

        private static void WriteSetting(FrameworkElement o, string name, string opt, string value)
        {
            if (typeof(TextBox) == o.GetType())
            {
                ((TextBox)o).Text = Decode(value);
            }
            else if (typeof(CheckBox) == o.GetType())
            {
                if (value != "")
                    ((CheckBox)o).IsChecked = ParseBool(name, value);
            }
            else if (typeof(RadioButton) == o.GetType())
            {
                if (value != "")
                    ((RadioButton)o).IsChecked = ParseBool(name, value);
            }
            else if (typeof(ListBox) == o.GetType())
            {
                string[] a = value.Split(new[] { "#" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string s1 in a)
                    ((ListBox)o).Items.Add(Decode(s1));
            }
            else if (typeof(ComboBox) == o.GetType())
            {
                if (opt == "text")
                    ((ComboBox)o).Text = Decode(value);
                else if (value != "")
                {
                    if (!int.TryParse(value, out int index))
                        throw new FormatException(string.Format("Setting '{0}': invalid value '{1}' (integer expected)", name, value));
                    ((ComboBox)o).SelectedIndex = index;
                }
            }
            else if (typeof(Label) == o.GetType())
            {
                ((Label)o).Content = Decode(value);
            }
        }

        private static bool ParseBool(string name, string value)
        {
            if (!bool.TryParse(value, out bool b))
                throw new FormatException(string.Format("Setting '{0}': invalid value '{1}' (True/False expected)", name, value));
            return b;
        }

        /// <summary>
        /// Visit all setting candidates: panels (Grid, StackPanel, ...), GroupBox with panel content
        /// and TabControl items with panel content are searched recursively, null content is skipped.
        /// </summary>
        private static void VisitElements(object element, Action<FrameworkElement> action)
        {
            switch (element)
            {
                case null:
                    return;
                case Panel panel:
                    foreach (UIElement child in panel.Children)
                        VisitElements(child, action);
                    return;
                case GroupBox groupBox:
                    if (groupBox.Content is Panel)
                        VisitElements(groupBox.Content, action);
                    return;
                case TabControl tabControl:
                    foreach (object item in tabControl.Items)
                    {
                        if (item is TabItem tabItem && tabItem.Content is Panel)
                            VisitElements(tabItem.Content, action);
                    }
                    return;
                case FrameworkElement fe:
                    action(fe);
                    return;
            }
        }

        public virtual List<string> GetSettings()
        {
            List<string> r = new List<string>();
            if (!(this.Content is Panel))
            {
                LogMessageWarn("GetSettings: plugin content is not a Panel (Grid), no settings saved");
                return r;
            }

            VisitElements(this.Content, o =>
            {
                if (!TryParseTag(o, out string name, out string opt))
                    return;
                string v = ReadSetting(o, opt);
                if (v != null)
                    r.Add(name + SettingSeparator + v);
            });
            return r;
        }

        /// <summary>
        /// Apply settings (NAME==VALUE per line). An invalid value throws a FormatException,
        /// so the main program does not load the plugin with a wrong configuration.
        /// </summary>
        public virtual void SetSettings(List<string> setting)
        {
            Dictionary<string, string> values = new Dictionary<string, string>();
            foreach (string line in setting)
            {
                string l = line.TrimEnd('\r');
                int i = l.IndexOf(SettingSeparator, StringComparison.Ordinal);
                if (i <= 0)
                    continue;
                string key = l.Substring(0, i);
                if (!values.ContainsKey(key))
                    values.Add(key, l.Substring(i + SettingSeparator.Length));
            }

            if (!(this.Content is Panel))
            {
                LogMessageWarn("SetSettings: plugin content is not a Panel (Grid), no settings loaded");
                return;
            }

            VisitElements(this.Content, o =>
            {
                if (!TryParseTag(o, out string name, out string opt))
                    return;
                if (values.TryGetValue(name, out string value))
                    WriteSetting(o, name, opt, value);
            });
        }

        public virtual void Init()
        {
            
        }

        public virtual void Close()
        {

        }

        public virtual string GetData(string data)
        {
            return "";
        }

        public virtual void SetData(string data)
        {

        }

        public virtual void InternData(string source, string data)
        {
            
        }

        public virtual string GetPluginInfo()
        {
            return "\nNo Info for "+PluginName+"\n";
        }

        public event DataHandle OnData;
        public event LogMsg OnLogMsg;
        public event SendInternData OnInterData;
        public event GetOtherPlugin OnOtherPlugin;

        public void OnDataTrigger(string ret)
        {
            if (OnData != null)
                OnData(PluginName, ret);
        }

        public PluginBase GetPlugin(string name)
        {
            if (OnOtherPlugin != null)
                return OnOtherPlugin(name);
            return null;
        }

        public void OnInterDataTrigger(string target, string data)
        {
            if (OnInterData != null)
            {
                OnInterData(PluginName, target, data);
            }
        }

        public void LogMessageDebug(string msg, bool supress = false)
        {
            if (OnLogMsg != null)
            {
                OnLogMsg(0, PluginName, msg,"", supress);
            }
        }

        public void LogMessageInfo(string msg, bool supress = false)
        {
            if (OnLogMsg != null)
            {
                OnLogMsg(1, PluginName, msg,"", supress);
            }
        }

        public void LogMessageError(string msg,Exception exception,bool stacktrace=false)
        {
            if (OnLogMsg != null)
            {
                OnLogMsg(3, PluginName, msg+ " : "+exception.Message,stacktrace?exception.StackTrace:"");
            }
        }

        public void LogMessageError(string msg)
        {
            if (OnLogMsg != null)
            {
                OnLogMsg(3, PluginName, msg);
            }
        }

        public void LogMessageWarn(string msg, bool supress = false)
        {
            if (OnLogMsg != null)
            {
                OnLogMsg(2, PluginName, msg,"", supress);

            }
        }

        public PluginBase GetPlugin()
        {
            return this;
        }
    }
}
