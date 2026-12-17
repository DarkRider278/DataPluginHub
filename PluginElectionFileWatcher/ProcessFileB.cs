using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HelpUtility;
using PluginInterface;

namespace PluginElectionFileWatcher;

public class ProcessFileB:BProcess
{
    private int _indexGkz=5;
    private int _indexWb=10;
    private int _indexAbg=17;
    private int _indexValid=31;
    private int _indexInvalid=24;
    private int _indexParties=38;

    private bool _ignore1Line = false;

    private bool _pbez, _pwk, _pgem;

    Regex regWK = new Regex(".[A-Z]000");

    private List<string[]> _bmiIndex;

    public ProcessFileB(PluginBase parent, string SmKey) : base(parent, SmKey)
    {
        _bmiIndex = new List<string[]>();
    }

    public override void Process()
    {
        try
        {
            _datas.Clear();
            int index;
            List<string> party;
            int pindex;
            bool line1 = true;
            string[] lines = System.IO.File.ReadAllLines(_file);
            string gkz;
            foreach (string line in lines)
            {
                if (_ignore1Line && line1)
                {
                    line1 = false;
                    continue;
                }

                gkz = line.Substring(_indexGkz, 5);

                if (gkz.EndsWith("0000"))
                {

                }
                else if (regWK.IsMatch(gkz))
                {
                    if(!_pwk)
                        continue;
                }
                else if (gkz.EndsWith("00"))
                {
                    if(!_pbez)
                        continue;
                }
                else if (gkz.EndsWith("99"))
                {
                    continue;
                }
                else
                {
                    if (!_pgem)
                        continue;
                }

                index = GetGKZDataIndex(gkz);
                _datas[index].ClearData();
                if (_indexWb > -1)
                    _datas[index].AddWb(line.Substring(_indexWb,7));
                if (_indexAbg > -1)
                    _datas[index].AddAbg(line.Substring(_indexAbg, 7));
                if (_indexValid > -1)
                    _datas[index].AddValid(line.Substring(_indexValid, 7));
                if (_indexInvalid > -1)
                    _datas[index].AddInvalid(line.Substring(_indexInvalid, 7));
                if (_indexParties > -1)
                {
                    party = StringHelper.SplitbyChars(line.Substring(_indexParties),7);
                    for (int i = 0; i < party.Count; i++)
                    {
                        pindex = GetPartyIndex(gkz.Substring(0,1), i+1);
                        if(pindex>-1)
                            _datas[index].AddPartie(pindex,party[i]);
                    }
                }
                _datas[index].CalcPercent();
            }
        }
        catch (Exception e)
        {
            _parent.LogMessageError(e.Message,e);
        }
    }

    private int GetPartyIndex(string blgkz,int bmiindex)
    {
        foreach (string[] bi in _bmiIndex)
        {
            if (bi[0] == blgkz)
            {
                if (bi[1] == bmiindex.ToString())
                {
                    for (int i = 0; i < _dataorder.Count; i++)
                    {
                        if (_dataorder[i] == bi[2])
                        {
                            return i;
                        }
                    }
                }
            }
        }
        return -1;
    }


    public new void SetSetting(string key, object value)
    {
        switch (key)
        {
            case "bindex":
                _bmiIndex = (List<string[]>)value;
                break;
            case "filter":
                string f = ((string)value).ToLower();
                _pbez = f.Contains("bez");
                _pwk = f.Contains("wk");
                _pgem = f.Contains("gem");
                break;
        }
    }
}