using System;
using InterfaceVizSMDistributor;
using PluginInterface;

namespace PluginGoalAlarm
{
    /// <summary>
    /// Interaction logic for PluginGoalAlarm.xaml
    /// </summary>
    public partial class PluginGoalAlarm : PluginBase
    {
        private IVizSMDistributor _sm;

        public PluginGoalAlarm()
        {
            _pluginName = "GOALALARM";
            _description = "Goal Alarm";
            _typ = 0;
            InitializeComponent();
        }

        public override string GetPluginInfo()
        {
            return "\n" + PluginName + ": " + Description + "\nSETDATA: <key>!<value>  (sent to VIZSMDISTRIBUTOR as TA_<key>)\n";
        }

        public override void SetData(string data)
        {
            string[] d = data.Split("!", StringSplitOptions.None);
            if (d.Length < 2)
            {
                LogMessageError("Invalid data, expected <key>!<value>: " + data);
                return;
            }

            _sm ??= GetPlugin("VIZSMDISTRIBUTOR") as IVizSMDistributor;
            if (_sm != null)
                _sm.SendData(1, "TA_" + d[0], d[1]);
            else
                LogMessageError("VizSMDistributor not found");

            // Second receiver group: always forward, independent of VizSM
            OnDataTrigger(data);
        }
    }
}
