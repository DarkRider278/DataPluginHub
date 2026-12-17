using System;
using System.Collections.Generic;
using HelpUtility;
using PluginInterface;

namespace PluginElectionFileWatcher;

class ProcessFileWM : BProcess
{
    private List<string> _search;
    private List<Motiv> _motiv;

    public ProcessFileWM(PluginBase parent,string SmKey):base(parent,SmKey)
    {
        _parameters = "";
        _search = new List<string>();
        _motiv = new List<Motiv>();
    }

    public override void SetSetting(string key, object value)
    {
        switch (key.ToLower())
        {
               
        }
    }

    public override void Process()
    {
        try
        {
            _datas.Clear();
            _search.Clear();
            _motiv.Clear(); 
            string data = System.IO.File.ReadAllText(_file);
            //data = data.ToLower();
            data = StringHelper.GetSubString(data, "forviz", "</worksheet>");
            List<string> lines = StringHelper.GetSubStrings(data,"<data", "themenblockende");



            string v,v2,v3;
            string l;

            Motiv mo;

            foreach (string line in lines)
            {
                l = line.Replace("&lt;", "<").Replace("&gt;", ">");
                v = StringHelper.GetSubString(l, "<search>", "</search>");

                if (string.IsNullOrEmpty(v))
                    continue;
                _search.Add(v);
                mo = new Motiv();
                _motiv.Add(mo);
                v = StringHelper.GetSubString(l, "<quest>", "</quest>");
                mo.Frage = v;
                v = StringHelper.GetSubString(l, "<info>", "</info>");
                mo.Zinfo = v;
                v = StringHelper.GetSubString(l, "<sublineleft>", "</sublineleft>");
                mo.Subleft = v;
                v = StringHelper.GetSubString(l, "<sublineright>", "</sublineright>");
                mo.Subright = v;

                for (int i = 1; i < 9; i++)
                {
                    v = StringHelper.GetSubString(l, "<antfield"+i+">", "</antfield" + i + ">");
                    if (string.IsNullOrEmpty(v))
                        continue;
                    v2 = StringHelper.GetSubString(l, "<vfield" + i + ">", "</vfield" + i + ">");
                    v3 = StringHelper.GetSubString(l, "<bfield" + i + ">", "</bfield" + i + ">");
                    mo.AddFeld(v,v2,v3);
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
        return "{" + tc + "} " + StringHelper.GenerateVizArrayString(_search.ToArray());
    }

    public List<string> GetMotiveData(string tc)
    {
        List<string> r = new List<string>();
        foreach (Motiv data in _motiv)
        {
            r.Add(data.GetData(tc));
        }

        return r;
    }
}

class Motiv
{
    private List<MotivData> _entry;
    private string _frage="";
    private string _zinfo = "";
    private string _subleft = "";
    private string _subright = "";

    public Motiv()
    {
        _entry = new List<MotivData>();
    }

    public void AddFeld(string t, string w, string c)
    {
        _entry.Add(new MotivData( t,  w,  c));
    }

    public string Zinfo
    {
        get { return _zinfo; }
        set { _zinfo = value; }
    }

    public string Subleft
    {
        get { return _subleft; }
        set { _subleft = value; }
    }

    public string Subright
    {
        get { return _subright; }
        set { _subright = value; }
    }

    public string Frage
    {
        get { return _frage; }
        set { _frage = value; }
    }

    public string GetData(string tc)
    {
        string r = StringHelper.GenerateVizArrayString(tc, Frage, _zinfo, _subleft, _subright);
        foreach (MotivData data in _entry)
        {
            r = r + " " + data;
        }

        return r;
    }
}

class MotivData
{
    private string _text;
    private string _wert;
    private string _color;

    public MotivData(string t, string w, string c)
    {
        _text = t;
        _wert = w;
        _color = c;
    }

    public override string ToString()
    {
        return StringHelper.GenerateVizArrayString(_text, _wert, _color);
    }
}