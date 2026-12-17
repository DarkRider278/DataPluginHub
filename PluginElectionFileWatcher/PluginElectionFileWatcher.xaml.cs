using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using HelpUtility;
using InterfaceVizSMDistributor;
using PluginInterface;

namespace PluginElectionFileWatcher;

/// <summary>
/// Interaction logic for PluginATVWahlFileWatcher.xaml
/// </summary>
public partial class PluginElectionFileWatcher : PluginBase
{
    //Data Definitions


    // Key = SETTING_PARTY_(ID)
    // Value = {{TIMECODE}{VORNAME}{NAME}{FOTO1}{FOTO2}{COLOR1}{COLOR2}{COLORFONT}} 


    // Key = SETTING_ORDER
    // Value = {{TIMECODE}{ID1}{ID2}{ID3}...{ID20}}


    // Key = SETTING_SORT_HINNER | SETTING_SORT_SETTING
    // Value = {{TIMECODE}{ID1}{ID2}{ID3}...{ID20}}


    // Key = SETTING_ORDER_HAJEK
    // Value = {{TIMECODE}{ID1}{ID2}{ID3}...{ID8}}


    // Key = SETTING_DATA
    // Value = {{TIMECODE}{HINNERDEFAULTTEXTLEFT1}{HINNERDEFAULTTEXTLEFT2}{HINNERDEFAULTTEXTRIGHT1}{HINNERDEFAULTTEXTRIGHT2}{DEFAULTSORT}{WAHL}{TICKEREBENE}{RUNDUNG}{?RUNDUNGALT}{...}}


    // Key = DATA_HINNER_GENERAL
    // Value = {{TIMECODE}{AGRAD}{SCHWANKUNG}}


    // Key = DATA_OVERRIDE_GENERAL
    // Value = {{TIMECODE}{AGRAD}{SUBLEFT}{SUBRIGHT}}


    // Key = DATA_(WAHLER|HAJEK)_GENERAL
    // Value = {{TIMECODE}{SUCHWORT1}{SUCHWORT2}{SUCHWORT3}...}

    // Key = DATA_(HINNER|HINNEROLD|BMI|...)_G_(GKZ)
    // Value = {{TIMECODE}{BEZ}{VALID}{WB}{ABG}{GUL}}


    // Key = DATA_(HINNER|HINNEROLD|BMI|...)_P_(GKZ)
    // Value = {{TIMECODE}{VALUE1}{VALUE2}{VALUE3}...{VALUE20}}


    // Key = DATA_(HINNER|HINNEROLD|BMI|...)_S_(GKZ)
    // Value = {{TIMECODE}{VALUE1}{VALUE2}{VALUE3}...{VALUE20}}


    // Key = DATA_(HINNER|HINNEROLD|BMI|...)_M_(GKZ)
    // Value = {{TIMECODE}{VALUE1}{VALUE2}{VALUE3}...{VALUE20}}

  
    // Key = DATA_MOTIVE_(NR)
    // Value = {{TIMECODE}{FRAGE}{ZUSATZINFO}{SUBLEFT}{SUBRIGHT}{FELD1TEXT}{FELD1WERT}{FELD1FARBE}{FELD2TEXT}{FELD2WERT}{FELD2FARBE}...{FELD8TEXT}{FELD8WERT}{FELD8FARBE}}


    private ProcessFileSetting pfs;

    private ProcessFileH pfh;
    private ProcessFileB pfb;
    private ProcessFileOverride pfo;
    private ProcessFileWS pfw;
    private ProcessFileWM pfm;

    private List<string> _partyOrder;

    private IVizSMDistributor _vizSm;

    public PluginElectionFileWatcher()
    {
        _pluginName = "ELECTIONFILEWATCHER";
        _description = "Election File Watcher";
        InitializeComponent();


        _partyOrder = new List<string>();
        _partyOrder.Add("name1");
        _partyOrder.Add("name2");
        _partyOrder.Add("name3");

        _partyOrder.Add("sonst");

        pfs = new ProcessFileSetting(this);
        pfh = new ProcessFileH(this,"HI");
        pfb = new ProcessFileB(this, "B");
        pfo = new ProcessFileOverride(this, "OVERRIDE");
        pfw = new ProcessFileWS(this, "WA");
        pfm = new ProcessFileWM(this, "MO");
    }

    public override string GetPluginInfo()
    {
        return "\n" + PluginName + ": " + Description + "\n";
    }

    private void Btn_file_open_hi_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog ofd = new OpenFileDialog();
        ofd.InitialDirectory = Path.GetDirectoryName(tb_file_hi.Text);
        if (ofd.ShowDialog() == true)
        {
            tb_file_hi.Text = ofd.FileName;
                
        }
    }

    private void Btn_clear_Click(object sender, RoutedEventArgs e)
    {
    }

    private void Btn_file_open_setting_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog ofd = new OpenFileDialog();
        ofd.InitialDirectory = Path.GetDirectoryName(tb_file_setting.Text);
        if (ofd.ShowDialog() == true)
        {
            tb_file_setting.Text = ofd.FileName;
            pfs.File = ofd.FileName;
        }
    }

    private void Btn_file_open_b_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog ofd = new OpenFileDialog();
        ofd.InitialDirectory = Path.GetDirectoryName(tb_file_b.Text);
        if (ofd.ShowDialog() == true)
        {
            tb_file_b.Text = ofd.FileName;
        }
    }

    private void Btn_file_open_haw_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog ofd = new OpenFileDialog();
        ofd.InitialDirectory = Path.GetDirectoryName(tb_file_haw.Text);
        if (ofd.ShowDialog() == true)
        {
            tb_file_haw.Text = ofd.FileName;
        }
    }

    private void Btn_file_open_hau_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog ofd = new OpenFileDialog();
        ofd.InitialDirectory = Path.GetDirectoryName(tb_file_hau.Text);
        if (ofd.ShowDialog() == true)
        {
            tb_file_hau.Text = ofd.FileName;
        }
    }

    private void Btn_file_excute_Update_Click(object sender, RoutedEventArgs e)
    {
            
    }

    string GetCurrentTC()
    {
        DateTime dt=DateTime.Now;
        return string.Format("{0}:{1:00}:{2:00}", dt.Hour, dt.Minute, dt.Second);
    }

    private void Btn_update_settings_Click(object sender, RoutedEventArgs e)
    {
        pfs.File = tb_file_setting.Text;
        pfs.Process();

        pfh.SetDataOrder(_partyOrder);
        pfb.SetDataOrder(_partyOrder);
        pfo.SetDataOrder(_partyOrder);
        pfw.SetDataOrder(_partyOrder);

        pfb.SetSetting("bindex",pfs.GetBmiIndex());

        string tc = GetCurrentTC();
        List<string[]> l = pfs.GetCandidates(tc);

        SendSmData("SETTING_ORDER","{"+tc+"} "+StringHelper.GenerateVizArrayString(_partyOrder.ToArray()));

        SendSmData("SETTING_DATA", pfs.GetSettings(tc));
        SendSmData("SETTING_SORT_SETTING", pfs.GetSortFile(tc));
        SendSmData("SETTING_SORT_HINNER", pfs.GetSortHinner(tc));
            
        foreach (string[] strings in l)
        {
            SendSmData("SETTING_PARTY_" + strings[0], strings[1]);
        }

    }

    private void Btn_update_hi_Click(object sender, RoutedEventArgs e)
    {
        string k = pfh.SmKey;
        pfh.File = tb_file_hi.Text;
        pfh.SetSetting("hiorder",pfs.SortHinner);

        pfh.SetSetting("ma", false);
        pfh.SetSetting("filter","wk bez gem");
        pfh.Process();

        string tc = GetCurrentTC();

        SendSmData("DATA_" + k + "_GENERAL", pfh.GetGlobalData(tc));
        List<string[]> l = pfh.GetGkzData(tc);
        foreach (string[] strings in l)
        {
            SendSmData("DATA_" + k + "_G_" + strings[0] , strings[1]);
            SendSmData("DATA_" + k + "_P_" + strings[0] , strings[2]);
            SendSmData("DATA_" + k + "_S_" + strings[0] , strings[3]);
        }

        pfh.SetSetting("filter", "");
        pfh.SetSetting("ma",true);
        pfh.Process();
        l = pfh.GetGkzData(tc);
        foreach (string[] strings in l)
        {
            SendSmData("DATA_"+k+"_M_" + strings[0], strings[2]);
        }
    }

    private void SendSmData(string key, string value)
    {
        if (_vizSm == null)
        {
            _vizSm = (IVizSMDistributor)GetPlugin("VIZSMDISTRIBUTOR");
        }
        if (_vizSm == null)
            return;
        _vizSm.SendData(1, key, value);
    }

    private void Btn_update_b_Click(object sender, RoutedEventArgs e)
    {
        string k = pfb.SmKey;
        pfb.File = tb_file_b.Text;
        pfb.SetSetting("filter", "wk bez gem");

        pfb.Process();

        string tc = GetCurrentTC();

        SendSmData("DATA_" + k + "_GENERAL", pfb.GetGlobalData(tc));
        List<string[]> l = pfb.GetGkzData(tc);
        foreach (string[] strings in l)
        {
            SendSmData("DATA_" + k + "_G_" + strings[0], strings[1]);
            SendSmData("DATA_" + k + "_P_" + strings[0], strings[2]);
            SendSmData("DATA_" + k + "_S_" + strings[0], strings[3]);
        }
    }

    private void Btn_file_open_override_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog ofd = new OpenFileDialog();
        ofd.InitialDirectory = Path.GetDirectoryName(tb_file_override.Text);
        if (ofd.ShowDialog() == true)
        {
            tb_file_override.Text = ofd.FileName;
        }
    }

    private void Btn_update_override_Click(object sender, RoutedEventArgs e)
    {
        string k = pfo.SmKey;
        pfo.File = tb_file_override.Text;

        pfo.Process();

        string tc = GetCurrentTC();

        SendSmData("DATA_" + k + "_GENERAL", pfo.GetGlobalData(tc));
        List<string[]> l = pfo.GetGkzData(tc);
        foreach (string[] strings in l)
        {
            SendSmData("DATA_" + k + "_P_" + strings[0], strings[2]);
        }
    }

    private void Btn_update_haw_Click(object sender, RoutedEventArgs e)
    {

        string k = pfw.SmKey;
        pfw.File = tb_file_haw.Text;

        pfw.Process();

        string tc = GetCurrentTC();
        SendSmData("DATA_" + k + "_GENERAL", pfw.GetGlobalData(tc));
        List<string[]> l = pfw.GetGkzData(tc);
        foreach (string[] strings in l)
        {
            SendSmData("DATA_" + k + "_P_" + strings[0], strings[2]);
        }
    }

    private void Btn_update_hau_Click(object sender, RoutedEventArgs e)
    {
        string k = pfm.SmKey;
        pfm.File = tb_file_hau.Text;

        pfm.Process();

        string tc = GetCurrentTC();
        SendSmData("DATA_" + k + "_GENERAL", pfm.GetGlobalData(tc));
        List<string> l = pfm.GetMotiveData(tc);
        int c = 0;
        foreach (string strings in l)
        {
            SendSmData("DATA_" + k + "_" + c++, strings);
        }
    }


}