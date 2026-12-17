using System;
using System.Collections.Generic;
using System.Xml;
using HelpUtility;
using PluginInterface;

namespace PluginElectionFileWatcher;

class ProcessFileH:BProcess
{
    protected int[] _ordersort;


    private string _aGrad;
    private string _schwankung;

    private bool _pbez, _pwk, _pgem;

        

    private bool _readold,_readmandate;

    public ProcessFileH(PluginBase parent,string SmKey):base(parent,SmKey)
    {
        _ordersort = new int[20];
        for (int i = 0; i < 20; i++)
            _ordersort[i] = -1;
        _parameters = "filter oldvalues ma";
    }

    public override void SetSetting(string key, object value)
    {
        switch (key.ToLower())
        {
            case "hiorder":
                List<string> hinnerorder = (List<string>)value;

                // index for data
                int partypos = 0;
                foreach (string p in hinnerorder)
                {
                    for (int i = 0; i < _dataorder.Count; i++)
                    {
                        if (_dataorder[i] == p)
                        {
                            _ordersort[partypos] = i;
                            break;
                        }
                    }
                    partypos++;
                }
                break;
            case "filter":
                string f = ((string)value).ToLower();
                _pbez = f.Contains("bez");
                _pwk = f.Contains("wk");
                _pgem = f.Contains("gem");
                break;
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
            XmlDocument doc = new XmlDocument();
            doc.Load(_file);
            XmlElement root = doc.DocumentElement;
            if(root==null)
                return;
            XmlNode node;
            // index for data

            //global information
            node = root.SelectSingleNode("agrad");
            _aGrad = node.InnerText;
            node = root.SelectSingleNode("schwankungsbreite");
            _schwankung = node.InnerText;

            //data per GKZ
            //Bund
            node= root.SelectSingleNode("ergebnisse/bund");
            ProcessDataNode(node);
            //Länder
            node = root.SelectSingleNode("ergebnisse/laender");
            ProcessDataNode(node);
            //Wahlkreise
            if (_pwk)
            {
                node = root.SelectSingleNode("ergebnisse/wahlkreise");
                ProcessDataNode(node);
            }

            //Bezirke
            if (_pbez)
            {
                node = root.SelectSingleNode("ergebnisse/bezirke");
                ProcessDataNode(node);
            }

            //Gemeinden
            if (_pgem)
            {
                node = root.SelectSingleNode("ergebnisse/gemeinden");
                ProcessDataNode(node);
            }

        }
        catch (Exception e)
        {
            _parent.LogMessageError(e.Message,e);
        }
    }

    private string GetValueString(XmlNode node, string path)
    {
        return node.SelectSingleNode(path) != null ? node.SelectSingleNode(path).InnerText.Trim() : "";
    }

    private void ProcessDataNode(XmlNode node)
    {
        XmlNode tempnode;
        string des, gkz;
        bool valid;
        GKZData gkzc;
        string data;
        foreach (XmlNode item in node.ChildNodes)
        {
            string[] d = GetValueString(item, "bezeichnung").Split(new[] { "|" }, StringSplitOptions.None);
            des = d.Length > 1 ? d[1].Trim() : d[0];

            gkz = GetValueString(item, "gkz");
            valid = GetValueString(item, "is_valid").ToLower() == "true";
            gkzc = new GKZData(gkz, des, _dataorder.Count);
            gkzc.IsValid = valid;

            if (_readmandate)
            {
                if (_readold)
                {
                    tempnode = item.SelectSingleNode("regsitze_alt");
                    if (tempnode == null)
                        tempnode = item.SelectSingleNode("mandate_alt");
                        
                }
                else
                {
                    tempnode = item.SelectSingleNode("regsitze_akt");
                    if (tempnode == null)
                        tempnode = item.SelectSingleNode("mandate_akt");
                }
                if (tempnode != null)
                {
                    for (int i = 0; i < tempnode.ChildNodes.Count; i++)
                    {
                        data = tempnode.ChildNodes[i].InnerText;
                        if (i == 0)
                        {
                            gkzc.AddWb(data);
                        }
                        else if (i == 1)
                        {
                            gkzc.AddAbg(data);
                        }
                        else if (i == 2)
                        {
                            gkzc.AddValid(data);
                        }
                        else
                        {
                            if (_ordersort[i - 3] > -1)
                            {
                                gkzc.AddPartie(_ordersort[i - 3], data);
                            }
                        }
                    }
                    _datas.Add(gkzc);
                }
            }
            else
            {
                tempnode = item.SelectSingleNode(_readold ? "erg_alt" : "erg_akt");
                if (tempnode != null)
                {
                    for (int i = 0; i < tempnode.ChildNodes.Count; i++)
                    {
                        data = tempnode.ChildNodes[i].InnerText;
                        if (i == 0)
                        {
                            gkzc.AddWb(data);
                        }
                        else if (i == 1)
                        {
                            gkzc.AddAbg(data);
                        }
                        else if (i == 2)
                        {
                            gkzc.AddValid(data);
                        }
                        else
                        {
                            if (_ordersort[i - 3] > -1)
                            {
                                gkzc.AddPartie(_ordersort[i - 3], data);
                            }
                        }
                    }
                }

                tempnode = item.SelectSingleNode(_readold ? "erg_alt_p" : "erg_akt_p");

                if (tempnode != null)
                {
                    for (int i = 0; i < tempnode.ChildNodes.Count; i++)
                    {
                        data = tempnode.ChildNodes[i].InnerText;
                        if (i < 3)
                        {
                        }
                        else
                        {
                            if (_ordersort[i - 3] > -1)
                            {
                                gkzc.SetPartiePercent(_ordersort[i - 3], data);
                            }
                        }
                    }
                }

                _datas.Add(gkzc);
            }
        }
    }

    public override string GetGlobalData(string tc)
    {
        return StringHelper.GenerateVizArrayString(tc, _aGrad, _schwankung);
        //return $"({tc})({_aGrad})({_schwankung})".Replace("(", "{").Replace(")", "} ");
    }
}