using System;
using System.Collections.Generic;
using System.Windows;

namespace PluginInterface
{

    public delegate void DataHandle(string pluginname, string data);
    /// <summary>
    /// Log message to console and file
    /// </summary>
    /// <param name="level">0-Debug 1-Info 2-Warning 3-Error</param>
    /// <param name="pluginname">Name of message sender</param>
    /// <param name="msg">Message to log</param>
    /// <param name="supressable">Supress message by maincontrol</param>
    /// <returns></returns>
    public delegate void LogMsg(int level,string pluginname, string msg,string stacktrace="",bool supressable=false);

    public delegate void SendInternData(string source, string target, string data);

    public delegate PluginBase GetOtherPlugin(string target);

    public interface IPlugin
    {
        Window Owner { get; set; }
        int Typ { get; }
        string PluginName { get; set; }
        string Description { get; set; }

        bool ActiveSubscriber { get; set; }

        List<string> GetSettings();
        void SetSettings(List<string> setting);
        string PluginPath { get; set; }

        void Init();
        void Close();
        string GetData(string data);
        void SetData(string data);

        void InternData(string source, string data);
        string GetPluginInfo();

        event DataHandle OnData;
        event LogMsg OnLogMsg;
        event SendInternData OnInterData;

        event GetOtherPlugin OnOtherPlugin;

        PluginBase GetPlugin();
    }
}