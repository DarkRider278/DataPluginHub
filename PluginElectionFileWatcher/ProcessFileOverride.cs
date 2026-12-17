using System;
using System.Globalization;
using HelpUtility;
using PluginInterface;

namespace PluginElectionFileWatcher;

class ProcessFileOverride:BProcess
{
    private string _aGrad;
    private string _subLeft;
    private string _subRight;

    private bool _readold, _readmandate;

    public ProcessFileOverride(PluginBase parent,string SmKey):base(parent,SmKey)
    {
        _parameters = "oldvalues ma";
    }

    public override void SetSetting(string key, object value)
    {
        switch (key.ToLower())
        {
            case "oldvalues":
                bool b = (bool)value;
                _readold = b;
                break;
            case "ma":
                b = (bool)value;
                _readmandate = b;
                break;
        }
    }

    public override void Process()
    {
        try
        {
            _datas.Clear();
            string[] wert, diff;
            string[] data = System.IO.File.ReadAllLines(_file);
            foreach (string line in data)
            {
                if (line.IndexOf("subleft", StringComparison.OrdinalIgnoreCase) != -1)
                {
                    _subLeft = StringHelper.GetSubString(line, "=", "/").Trim();
                    continue;
                }
                if (line.IndexOf("subright", StringComparison.OrdinalIgnoreCase) != -1)
                {
                    _subRight = StringHelper.GetSubString(line, "=", "/").Trim();
                    continue;
                }
                if (line.IndexOf("auszgrad", StringComparison.OrdinalIgnoreCase)!=-1)
                {
                    _aGrad = StringHelper.GetSubString(line, "=", "/").Trim();
                    continue;
                }

                string[] ws = new[] { "=" };
                if (line.IndexOf("wertnow", StringComparison.OrdinalIgnoreCase) != -1)
                {
                        
                    GKZData gkz = new GKZData("99999", "", _dataorder.Count);
                    string t = line.ToLower();
                    string[] entry = t.Split(new[] { " " },StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < entry.Length - 1; i = i + 2)
                    {
                        wert = entry[i].Split(ws,StringSplitOptions.None);
                        wert[0] = wert[0].Replace("wertnow", "");
                        if (_readmandate)
                        {
                            if (_readold)
                            {
                                diff = entry[i + 1].Split(ws, StringSplitOptions.None);
                                int i1, i2;
                                i1 = Int32.Parse(wert[1] == "" ? "0" : wert[1]);
                                i2 = Int32.Parse(diff[1] == "" ? "0" : diff[1]);
                                i1 = i1 - i2;
                                gkz.AddPartie(GetPartyIndex(wert[0]), i1);
                            }
                            else
                            {
                                gkz.AddPartie(GetPartyIndex(wert[0]),wert[1]);
                            }
                        }
                        else
                        {
                            double i1, i2;
                            if (_readold)
                            {
                                diff = entry[i + 1].Split(ws, StringSplitOptions.None);
                                i1 = double.Parse(wert[1] == "" ? "0" : wert[1].Replace(",", "."),
                                    CultureInfo.InvariantCulture);
                                i2 = double.Parse(diff[1] == "" ? "0" : diff[1].Replace(",", "."),
                                    CultureInfo.InvariantCulture);
                                i1 = i1 - i2;
                                gkz.SetPartiePercent(GetPartyIndex(wert[0]), i1/100.0);
                            }
                            else
                            {
                                i1 = double.Parse(wert[1] == "" ? "0" : wert[1].Replace(",", "."),
                                    CultureInfo.InvariantCulture);
                                gkz.SetPartiePercent(GetPartyIndex(wert[0]), i1 / 100.0);
                            }
                        }
                    }
                    _datas.Add(gkz);
                }
            }

        }
        catch (Exception e)
        {
            _parent.LogMessageError(e.Message,e);
        }
    }

    public override string GetGlobalData(string tc)
    {
        return StringHelper.GenerateVizArrayString(tc, _aGrad, _subLeft,_subRight);
    }
}