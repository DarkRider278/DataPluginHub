using System;
using System.Collections.Generic;
using System.Xml;
using HelpUtility;
using PluginInterface;

namespace PluginElectionFileWatcher;

class ProcessFileWS : BProcess
{
    private List<string> _search;

    public ProcessFileWS(PluginBase parent,string SmKey):base(parent,SmKey)
    {
        _parameters = "";
        _search = new List<string>();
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
            string data = System.IO.File.ReadAllText(_file);
            data = data.ToLower();
            data = StringHelper.GetSubString(data, "forviz", "</worksheet>");
            List<string> lines = StringHelper.GetSubStrings(data,"<data", "/zeilenende");

            XmlDocument x = new XmlDocument();
            XmlNode root;
            int fakegkz = 0;
            bool valid;
            string v;
            double dv;
            foreach (string line in lines)
            {
                valid = false;
                GKZData gkz = new GKZData(fakegkz.ToString(), "", _dataorder.Count);
                x.LoadXml("<data " + line.Replace("&lt;", "<").Replace("&gt;", ">").Replace("ss:","") + "/data>");
                root = x.DocumentElement;
                foreach (XmlNode ele in root.ChildNodes)
                {
                    if (ele.Name == "suchbegriff")
                    {
                        v = ele.InnerText.Trim();
                        if(string.IsNullOrEmpty(v))
                            continue;
                        valid = true;
                        _search.Add(v);
                        gkz.Description = v;
                    }
                    else
                    {
                        v = ele.InnerText;
                        if (v == "")
                            v = "0";
                        dv = 0;
                        try
                        {
                            dv = double.Parse(v);
                        }
                        catch
                        { }

                        gkz.SetPartiePercent(GetPartyIndex(ele.Name),dv/100.0);
                    }
                }

                if (valid)
                {
                    _datas.Add(gkz);
                    fakegkz++;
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
}