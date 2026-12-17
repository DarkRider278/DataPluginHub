using System;
using System.Collections.Generic;
using System.Globalization;
using HelpUtility;

namespace PluginElectionFileWatcher;

public class GKZData
{
    private string _gid;
    private string _description;
    private int _voters;
    private int _counts;
    private int _valid;
    private int _invalid;
    private List<int> _parties;
    private List<string> _partiesPercent;
    private bool _isspregel;
    private bool _isValid;

    public GKZData(string gid, string description, int countparties = 12)
    {
        _gid = gid;
        _voters = 0;
        _counts = 0;
        _invalid = 0;
        _valid = 0;
        _description = description;
        _parties = new List<int>();
        _partiesPercent = new List<string>();
        for (int i = 0; i < countparties; i++)
        {
            _parties.Add(0);
            _partiesPercent.Add("0.0");
        }

        if (_gid.StartsWith("G") || _gid.StartsWith("g"))
            _gid=_gid.Remove(0, 1);

    }

    public void ClearData()
    {
        _voters = 0;
        _counts = 0;
        _invalid = 0;
        _valid = 0;
        for (int i = 0; i < _parties.Count; i++)
            _parties[i] = 0;
    }

    public string Gid
    {
        get { return _gid; }
    }

    public int Voters
    {
        get { return _voters; }
    }

    public int Counts
    {
        get { return _counts; }
    }

    public int Invalid
    {
        get { return _invalid; }
    }

    public bool Isspregel
    {
        get { return _isspregel; }
        set { _isspregel = value; }
    }

    public int Valid
    {
        get { return _valid; }
    }

    public string Description
    {
        get { return _description; }
        set { _description = value; }
    }

    public bool IsValid
    {
        get { return _isValid; }
        set { _isValid = value; }
    }

    public void AddWb(string value)
    {
        try
        {
            if (string.IsNullOrEmpty(value))
                return;
            int n = Int32.Parse(value);
            _voters += n;
        }
        catch (Exception)
        {
            // ignored
        }
    }
    public void AddWb(int value)
    {
        _voters += value;
    }
    public void AddAbg(string value)
    {
        try
        {
            if (string.IsNullOrEmpty(value))
                return;
            int n = Int32.Parse(value);
            _counts += n;
        }
        catch (Exception)
        {
            // ignored
        }
    }
    public void AddAbg(int value)
    {
        _counts += value;
    }
    public void AddInvalid(string value)
    {
        try
        {
            if (string.IsNullOrEmpty(value))
                return;
            int n = Int32.Parse(value);
            _invalid += n;
        }
        catch (Exception)
        {
            // ignored
        }
    }
    public void AddInvalid(int value)
    {
        _invalid += value;
    }

    public void AddValid(string value)
    {
        try
        {
            if (string.IsNullOrEmpty(value))
                return;
            int n = Int32.Parse(value);
            _valid += n;
        }
        catch (Exception)
        {
            // ignored
        }
    }
    public void AddValid(int value)
    {
        _valid += value;
    }
    public void AddPartie(int pos, string value)
    {
        try
        {
            if(pos<0||pos>=_parties.Count)
                return;
            if (string.IsNullOrEmpty(value))
                return;
            int n = Int32.Parse(value);
            _parties[pos] += n;
        }
        catch (Exception)
        {
            // ignored
        }
    }

    public void AddPartie(int pos, int value)
    {
        if (pos < 0 || pos >= _parties.Count)
            return;
        _parties[pos] += value;
    }

    public void SetPartiePercent(int pos, double value)
    {
        if (pos < 0 || pos >= _parties.Count)
            return;
        _partiesPercent[pos] = string.Format(CultureInfo.InvariantCulture, "{0:0.0000}",value);
    }

    public void SetPartiePercent(int pos, string value)
    {
        if (pos < 0 || pos >= _parties.Count)
            return;
        _partiesPercent[pos] = value;
    }

    public int GetParties(int pos)
    {
        return _parties[pos];
    }

    public void CalcPercent()
    {
        int s = _valid;
        if (s == 0)
            s = _counts;
        if (s == 0)
            s = 1;
        double s2 = s;
        for (int i = 0; i < _parties.Count; i++)
        {
            _partiesPercent[i] = string.Format("{0:0.00000}", _parties[i] / s2);
        }
    }


    string GetDistrict(string value)
    {
        switch (value)
        {
            case "701":
                return "70100";
            case "702":
                return "70200";
            case "703":
                return "70300";
            case "704":
                return "70400";
            case "705":
                return "70500";
            case "706":
                return "70600";
            case "707":
                return "70700";
            case "708":
                return "70800";
            case "709":
                return "70900";

        }
        return "CCCCC";
    }

    public string GetLine(int outputlen)
    {
        string tgkz = _gid;
        if (tgkz.Length < 5)
            tgkz = GetDistrict(_gid);
        string s = "";
        if (outputlen == 0)
        {
            s = string.Format("C{5:00}{6:00}{0}{1:0000000}{2:0000000}{3:0000000}{4:0000000}", tgkz, _voters, _counts, _invalid,
                _valid, DateTime.Now.Year.ToString().Remove(0,2), DateTime.Now.Month);
        }
        else
        {
            s = string.Format("{0}{5:0000}{6:00}0000000{1:0000000}00000000000000{2:0000000}{3:0000000}{4:0000000}", tgkz, _voters, _counts, _invalid,
                _valid, DateTime.Now.Year, DateTime.Now.Month);
        }
            
        foreach (int i in _parties)
        {
            s = string.Format("{0}{1:0000000}", s, i);
        }

        return s;
    }

    public string GetDisplay(List<string> partei)
    {
        string tgkz = _gid;
        if (tgkz.Length < 5)
            tgkz = GetDistrict(_gid);
        string s = string.Format("{0};{5};{1};{2};{3};{4}", tgkz, _voters, _counts, _invalid, _valid, _description);
        for (int i = 0; i < _parties.Count; i++)
            //foreach (int i in _parties)
        {
            if (i < partei.Count)
                tgkz = partei[i];
            else
                tgkz = "";

            s = string.Format("{0};{1};{2}", s, tgkz, _parties[i]);
        }

        return s;
    }
        
    // Get (GKZ) (Data Percent) (Data Votes)
    // Data: TC Description Valid WB ABG GUE (Values)
    public string[] GetDataArray(string tc)
    {
        string k = StringHelper.GenerateVizArrayString(tc, _description, _isValid, _voters, _counts, _valid);
        return new []{_gid,k,"{"+tc+"} "+StringHelper.GenerateVizArrayString(_partiesPercent.ToArray()), "{" + tc + "} " + StringHelper.GenerateVizArrayString(_parties.ToArray()) };
    }
}