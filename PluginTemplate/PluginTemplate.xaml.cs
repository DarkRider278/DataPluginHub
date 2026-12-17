using System;
using System.Collections.Generic;
using PluginInterface;

namespace PluginTemplate
{
    /// <summary>
    /// Copy &amp; paste template for new plugins.
    /// Rename: project, namespace, class, XAML (x:Class) and set PluginName/Description in the constructor.
    /// A plugin folder may be copied and loaded several times, the name is then overridden via "&lt;PluginDll&gt;.dll.ini":
    /// PLUGINNAME==MYNAME2  (uppercase letters/digits, starts with a letter, min. 3 chars)
    /// DESCRIPTION==Tab header
    /// </summary>
    public partial class PluginTemplate : PluginBase
    {
        public PluginTemplate()
        {
            InitializeComponent();
            _pluginName = "PLUGINTEMPLATE";   // unique, uppercase, used in the TCP protocol
            _description = "Plugin Template"; // tab header
            // _typ = 1 (default) -> plugin gets a tab; any other value -> no tab
        }

        // Settings: mark controls in the XAML with Tag="s_NAME" (ComboBox: Tag="s_NAME;text" stores the text instead of the index).
        // Supported: TextBox, CheckBox, RadioButton, ListBox, ComboBox, Label. The root content must be a Grid/Panel.
        // Settings are loaded before Init() and saved by the main program. An invalid value prevents the plugin from loading.

        /// <summary>Called by the main program after all plugins are loaded.</summary>
        public override void Init()
        {
        }

        /// <summary>Called on shutdown.</summary>
        public override void Close()
        {
        }

        /// <summary>Command GETDATA|PLUGINNAME|data -> returned to the caller.</summary>
        public override string GetData(string data)
        {
            return "";
        }

        /// <summary>Command SETDATA|PLUGINNAME|data</summary>
        public override void SetData(string data)
        {
        }

        /// <summary>Message from another plugin or the command line (source = sender).</summary>
        public override void InternData(string source, string data)
        {
        }

        public override string GetPluginInfo()
        {
            return "\n" + PluginName + ": " + Description + "\n";
        }

        // Helpers from PluginBase:
        //   OnDataTrigger(text)            send data to all subscribed TCP clients
        //   LogMessageInfo/Debug/Warn/Error(...)   log via main program
        //   OnInterDataTrigger(target, data)       send data to another plugin
        //   GetPlugin("OTHERNAME")                 get another plugin (cast to its interface)
    }
}
