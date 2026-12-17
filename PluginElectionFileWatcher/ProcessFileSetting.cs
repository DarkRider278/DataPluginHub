using System;
using System.Collections.Generic;
using System.Windows.Media;
using HelpUtility;
using PluginInterface;

namespace PluginElectionFileWatcher;

public class ProcessFileSetting
{
    private PluginBase _parent;
    private List<Candidate> _candidates = new List<Candidate>();
    private List<string> _sortHinner = new List<string>();
    private List<string> _sortFile = new List<string>();

    private string _textHinnerLeft1, _textHinnerLeft2, _textHinnerRight1, _textHinnerRight2;
    private string _defaultSort,_tickerEbene, _wahl, _rundenNorm, _rundenAlt;

    private string[] _sepnl = new[] { "\n", "\r" };
    private string[] _sepcomma = new[] { "," };
    private string _file;

    public ProcessFileSetting(PluginBase parent)
    {
        _parent = parent;
    }

    public string File
    {
        get { return _file; }
        set { _file = value; }
    }

    public List<string> SortHinner
    {
        get { return _sortHinner; }
    }

    public void Process()
    {
        try
        {
            _candidates.Clear();
            string data = System.IO.File.ReadAllText(File);
            string id = "";
            string value = "";

            string tmp = StringHelper.GetSubString(data, "<forname>", "</forname>");
            string[] lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                id = StringHelper.GetSubString(line, "=", ">");
                value = StringHelper.GetSubString(line, ">", "<");
                AddEntry(id, value, "fname");
            }

            tmp = StringHelper.GetSubString(data, "<name>", "</name>");
            lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                id = StringHelper.GetSubString(line, "=", ">");
                value = StringHelper.GetSubString(line, ">", "<");
                AddEntry(id, value, "name");
            }

            tmp = StringHelper.GetSubString(data, "<photoUUID>", "</photoUUID>");
            lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                id = StringHelper.GetSubString(line, "=", ">");
                value = StringHelper.GetSubString(line, ">", "</");
                AddEntry(id, value, "logo");
            }

            tmp = StringHelper.GetSubString(data, "<candInclBgUUID>", "</candInclBgUUID>");
            lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                id = StringHelper.GetSubString(line, "=", ">");
                value = StringHelper.GetSubString(line, ">", "</");
                AddEntry(id, value, "photo");
            }

            tmp = StringHelper.GetSubString(data, "<colortableRGB>", "</colortableRGB>");
            lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                id = StringHelper.GetSubString(line, "=", ">");
                value = StringHelper.GetSubString(line, ">", "</");
                AddEntry(id, value, "color1");
            }

            tmp = StringHelper.GetSubString(data, "<colortable2RGB>", "</colortable2RGB>");
            lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                id = StringHelper.GetSubString(line, "=", ">");
                value = StringHelper.GetSubString(line, ">", "</");
                AddEntry(id, value, "color2");
            }

            tmp = StringHelper.GetSubString(data, "<colortableFRGB>", "</colortableFRGB>");
            lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                id = StringHelper.GetSubString(line, "=", ">");
                value = StringHelper.GetSubString(line, ">", "</");
                AddEntry(id, value, "color3");
            }

            tmp = StringHelper.GetSubString(data, "<haRanking>", "</haRanking>");
            tmp = StringHelper.GetSubString(tmp, "<id=set>", "</");
            _defaultSort = tmp;

            tmp = StringHelper.GetSubString(data, "<election>", "</election>");
            _wahl = tmp;

            tmp = StringHelper.GetSubString(data, "<tickerlevel>", "</tickerlevel>");
            _tickerEbene = tmp;

            tmp = StringHelper.GetSubString(data, "<roundingNorm>", "</roundingNorm>");
            _rundenNorm = tmp;

            tmp = StringHelper.GetSubString(data, "<roundingAlt>", "</roundingAlt>");
            _rundenAlt = tmp;

            string tmp2 = StringHelper.GetSubString(data, "<hiDefaultText>", "</hiDefaultText>");
            tmp = StringHelper.GetSubString(tmp2, "<id=left1>", "</");
            _textHinnerLeft1 = tmp;
            tmp = StringHelper.GetSubString(tmp2, "<id=left2>", "</");
            _textHinnerLeft2 = tmp;
            tmp = StringHelper.GetSubString(tmp2, "<id=right1>", "</");
            _textHinnerRight1 = tmp;
            tmp = StringHelper.GetSubString(tmp2, "<id=right2>", "</");
            _textHinnerRight2 = tmp;

            tmp = StringHelper.GetSubString(data, "<hiRanking>", "</hiRanking>");
            tmp = StringHelper.GetSubString(tmp, "<id=set>", "</");
            lines = tmp.Split(_sepcomma, StringSplitOptions.RemoveEmptyEntries);
            SortHinner.Clear();
            foreach (string line in lines)
            {
                SortHinner.Add(line);
            }

            tmp = StringHelper.GetSubString(data, "<ranking>", "</ranking>");
            lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

            _sortFile.Clear();
            int index = 0;
            foreach (string line in lines)
            {
                id = StringHelper.GetSubString(line, "=", ">");
                value = StringHelper.GetSubString(line, ">", "</");
                try
                {
                    index = int.Parse(id);
                    if (index > _sortFile.Count)
                        _sortFile.Add(value);
                    else
                        _sortFile.Insert(index - 1, value);
                }
                catch (Exception e)
                {
                    _parent.LogMessageWarn("Read Order " + e.Message);
                }
            }

        }
        catch (Exception e)
        {
            _parent.LogMessageError(e.Message, e);
        }
    }

    void AddEntry(string id, string value, string typ)
    {
        if (id == "")
            return;
        Candidate c = null;
        for (int i = 0; i < _candidates.Count; i++)
        {
            if (_candidates[i].ID == id)
            {
                c = _candidates[i];
                break;
            }
        }

        if (c == null)
        {
            c = new Candidate(id);
            _candidates.Add(c);
        }

        switch (typ)
        {
            case "fname":
                c.Forname = value;
                break;
            case "name":
                c.Name = value;
                break;
            case "logo":
                c.Logo = value;
                break;
            case "photo":
                c.Photo = value;
                break;
            case "color1":
                c.Color1 = TryParseColor(value, c.Color1);
                break;
            case "color2":
                c.Color2 = TryParseColor(value, c.Color2);
                break;
            case "color3":
                c.Color3 = TryParseColor(value, c.Color3);
                break;
        }
    }

    private Color TryParseColor(string value, Color fallback)
    {
        string[] co = value.Split(_sepcomma, StringSplitOptions.RemoveEmptyEntries);
        try
        {
            return Color.FromRgb(byte.Parse(co[0]), byte.Parse(co[1]), byte.Parse(co[2]));
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    public List<string[]> GetCandidates(string tc)
    {
        List<string[]> r = new List<string[]>();
        foreach (Candidate candidate in _candidates)
        {
            r.Add(candidate.GetSMData(tc));
        }
        return r;
    }

    public string GetSortFile(string tc)
    {
        return "{" + tc + "} "+StringHelper.GenerateVizArrayString(_sortFile.ToArray());
    }
    public string GetSortHinner(string tc)
    {
        return "{" + tc + "} " + StringHelper.GenerateVizArrayString(SortHinner.ToArray());
    }

    public string GetSettings(string tc)
    {
        return StringHelper.GenerateVizArrayString(tc, _textHinnerLeft1, _textHinnerLeft2, _textHinnerRight1,
            _textHinnerRight2, _defaultSort, _wahl, _tickerEbene, _rundenNorm, _rundenAlt);
    }


    public List<string[]> GetBmiIndex(string set = "bIndex")
    {
        List<string[]> re = new List<string[]>();
        try
        {
            string data = System.IO.File.ReadAllText(File);

            string tmp = StringHelper.GetSubString(data, "<" + set + ">", "</" + set + ">");

            List<string> r = StringHelper.GetSubStrings(tmp, "<id", "</id>");

            foreach (string s in r)
            {
                string id = StringHelper.GetSubString(s, "=", ">");
                string[] lines = s.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

                foreach (string line in lines)
                {
                    string gk = StringHelper.GetSubString(line, "gid=", ">");
                    if (gk == "")
                        continue;
                    string value = StringHelper.GetSubString(line, ">", "</");

                    re.Add(new string[] { gk, value, id });
                }
            }
        }
        catch(Exception e)
        {
            _parent.LogMessageError(e.Message, e);
        }
        return re;
    }
}

public class Candidate
{
    private string _id;
    private string _name;
    private string _forname;
    private string _logo;
    private string _photo;
    private Color _color1 = Colors.Black;
    private Color _color2 = Colors.White;
    private Color _color3 = Color.FromRgb(235, 235, 235);

    public Candidate(string id)
    {
        _id = id;
    }

    public string Name
    {
        get { return _name; }
        set { _name = value; }
    }

    public string Forname
    {
        get { return _forname; }
        set { _forname = value; }
    }

    public string Logo
    {
        get { return _logo; }
        set { _logo = value; }
    }

    public string Photo
    {
        get { return _photo; }
        set { _photo = value; }
    }

    public Color Color1
    {
        get { return _color1; }
        set { _color1 = value; }
    }

    public Color Color2
    {
        get { return _color2; }
        set { _color2 = value; }
    }

    public string ID
    {
        get { return _id; }
        set { _id = value; }
    }

    public Color Color3
    {
        get { return _color3; }
        set { _color3 = value; }
    }

    private string Color2String(Color c)
    {
        return string.Format("{0},{1},{2}", c.R, c.G, c.B);
    }

    public string[] GetSMData(string tc)
    {
        string[] r = new string[2];
        r[0] = _id;
        r[1] = StringHelper.GenerateVizArrayString(tc, _forname, _name, _photo, _logo, Color2String(_color1), Color2String(_color2), Color2String(_color3));
        return r;
    }
}