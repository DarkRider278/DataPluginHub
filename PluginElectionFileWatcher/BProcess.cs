using System.Collections.Generic;
using PluginInterface;

namespace PluginElectionFileWatcher;

public abstract class BProcess
{
    protected string _file;

    protected PluginBase _parent;
    protected string[] _sepnl = new[] { "\n", "\r" };
    protected string[] _sepcomma = new[] { "," };

    protected string _parameters = "";

    protected List<string> _dataorder = new List<string>();

    private string _smKey = "AAA";

    protected List<GKZData> _datas;

    public string File
    {
        get { return _file; }
        set { _file = value; }
    }

    public string SmKey
    {
        get { return _smKey; }
    }

    protected string Parameters
    {
        get { return _parameters; }
    }

    protected BProcess(PluginBase parent,string SmKey)
    {
        _parent = parent;
        _smKey = SmKey;
        _datas = new List<GKZData>();
    }

    public void SetDataOrder(List<string> dataorder)
    {
        _dataorder = dataorder;
    }

    protected int GetPartyIndex(string partyname)
    {
        for (int i = 0; i < _dataorder.Count; i++)
        {
            if (_dataorder[i] == partyname)
                return i;
        }
        return -1;
    }

    public virtual void SetSetting(string key, object value)
    {

    }

    public abstract void  Process();

    public virtual string GetGlobalData(string tc)
    {
        return "{" + tc + "}";
    }

    protected int GetGKZDataIndex(string id, string description="")
    {
        for (int i = 0; i < _datas.Count; i++)
        {
            if (_datas[i].Gid == id)
                return i;
        }
        _datas.Add(new GKZData(id, description, _dataorder.Count));
        return _datas.Count - 1;
    }

    public virtual List<string[]> GetGkzData(string tc)
    {
        List<string[]> r = new List<string[]>();
        foreach (GKZData data in _datas)
        {
            r.Add(data.GetDataArray(tc));
        }

        return r;
    }
}