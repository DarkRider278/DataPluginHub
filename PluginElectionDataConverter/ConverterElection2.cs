using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HelpUtility;

namespace PluginElectionDataConverter
{
    internal class ConverterElection2 : ConverterBase
    {
        private ConverterSettingsElection2 _settings;

        public ConverterElection2(string filein, string fileout, PluginElectionDataConverter master, int outputlen)
            : base(filein, fileout, master, outputlen)
        {
            string sf = Path.Combine(_master.PluginPath, "config_el2.xml");
            if (!File.Exists(sf))
            {
                _settings = new ConverterSettingsElection2();
                _settings.SetDefault();
                SerializeHelper.SaveXml(_settings, sf);
            }
            _settings = SerializeHelper.LoadXml<ConverterSettingsElection2>(sf);
        }

        protected override List<string> PartieSort
        {
            get { return _settings.PartieSort; }
        }

        protected override int Parse()
        {
            // 0         1       2          3        4     5    6    7     8        9   10              11      12         13           14        15                  16
            string[] lines =File.ReadAllLines(_filein,Encoding.Default);
            int indexsprengel = -1;
            int indexbz = 0;
            int indexgem = 2;
            int indexabg = 9;
            int indexgueltig = 11;
            int indexungueltig = 12;
            int indexwb = 8;
            int indexpartei = 13;
            int offsetpartei = _settings.OffsetCountPartie;
            int offsetname = _settings.OffsetNamePartie;
            int blockpartei = _settings.BlockPartie;
            int index;

            List<string> llines = new List<string>();
            llines.AddRange(lines);
            if (_settings.Indexline > -1)
            {
                string filter = llines[_settings.Indexline-1];
                indexsprengel = GetFilterIndex(filter, _settings.IndexSprengel);
                int i;
                if ((i = GetFilterIndex(filter, _settings.IndexBzId)) > -1)
                    indexbz = i;
                else
                    _master.LogWarn("Index Not Found: " + _settings.IndexBzId);
                if ((i = GetFilterIndex(filter, _settings.IndexGemId)) > -1)
                    indexgem = i;
                else
                    _master.LogWarn("Index Not Found: " + _settings.IndexGemId);
                if ((i = GetFilterIndex(filter, _settings.IndexAbg)) > -1)
                    indexabg = i;
                else
                    _master.LogWarn("Index Not Found: " + _settings.IndexAbg);
                if ((i = GetFilterIndex(filter, _settings.IndexValid)) > -1)
                    indexgueltig = i;
                else
                    _master.LogWarn("Index Not Found: " + _settings.IndexValid);
                if ((i = GetFilterIndex(filter, _settings.IndexInvalid)) > -1)
                    indexungueltig = i;
                else
                    _master.LogWarn("Index Not Found: " + _settings.IndexInvalid);
                if ((i = GetFilterIndex(filter, _settings.IndexWb)) > -1)
                    indexwb = i;
                else
                    _master.LogWarn("Index Not Found: " + _settings.IndexWb);
                if ((i = GetFilterIndex(filter, _settings.IndexPartie)) > -1)
                    indexpartei = i;
                else
                    _master.LogWarn("Index Not Found: " + _settings.IndexPartie);
            }

            int r = _settings.RemoveLinesStart;
            for (int j = 0; j < r; j++)
            {
                llines.RemoveAt(0);
            }
            r = _settings.RemoveLinesEnd;
            for (int j = 0; j < r; j++)
            {
                llines.RemoveAt(llines.Count-1);
            }

            string[] data;
            int bl, bz, gem;
            int pi;
            foreach (string line in llines)
            {
                data=line.Split(new[] { ";" }, StringSplitOptions.None);

                bl = GetGKZData("70000","BL Tirol");
                bz = GetGKZData(data[indexbz], data[indexbz+1]);
                gem = GetGKZData(data[indexgem], data[indexgem+1]);

                if (indexsprengel > -1)
                {
                    string s = data[indexsprengel];
                    s = s.Trim();
                    if(!string.IsNullOrEmpty(s))
                        continue;
                }

                _gkzs[bl].AddAbg(data[indexabg]);
                _gkzs[bz].AddAbg(data[indexabg]);
                _gkzs[gem].AddAbg(data[indexabg]);

                _gkzs[bl].AddValid(data[indexgueltig]);
                _gkzs[bz].AddValid(data[indexgueltig]);
                _gkzs[gem].AddValid(data[indexgueltig]);

                _gkzs[bl].AddInvalid(data[indexungueltig]);
                _gkzs[bz].AddInvalid(data[indexungueltig]);
                _gkzs[gem].AddInvalid(data[indexungueltig]);

                _gkzs[bl].AddWb(data[indexwb]);
                _gkzs[bz].AddWb(data[indexwb]);
                _gkzs[gem].AddWb(data[indexwb]);
                index = indexpartei;
                for (int i = 0; i < _settings.PartieCount;i++)
                {
                    if (index + offsetpartei >= data.Length)
                    {
                        //_master.LogWarn(index + offsetpartei+">"+ data.Length);
                        continue;
                    }
                    pi = GetPartieIndex(data[index + offsetname]);
                    if (pi > -1)
                    {
                        _gkzs[bl].AddParties(pi, data[index + offsetpartei]);
                        _gkzs[bz].AddParties(pi, data[index + offsetpartei]);
                        _gkzs[gem].AddParties(pi, data[index + offsetpartei]);
                    }
                    else
                    {
                        _master.LogWarn("Unknow Name: "+ data[index + offsetname]);
                    }

                    index += blockpartei;
                }
            }

            return 1;
        }

        int GetFilterIndex(string l, string key)
        {
            string[] ls = l.Split(new[] { ";" }, StringSplitOptions.None);
            for (int i = 0; i < ls.Length; i++)
            {
                if (ls[i] == key)
                {
                    return i;
                }
            }

            try
            {
                int i = Int32.Parse(key);
                return i;
            }
            catch (Exception)
            {
            }

            return -1;
        }

    }

    public class ConverterSettingsElection2
    {
        private int _removeLinesStart = 2;
        private int _removeLinesEnd = 0;
        private int _indexline = 2;
        private string _indexSprengel = "Sprengel_Nb";
        private string _indexBzId = "Distric_Id";
        private string _indexGemId = "Community_Id";
        private string _indexWb = "Eligible voter";
        private string _indexAbg = "Votes cast";
        private string _indexValid = "Valid";
        private string _indexInvalid = "Invalid";
        private string _indexPartie = "Index";
        private int _offsetNamePartie = 1;
        private int _offsetCountPartie = 2;
        private int _blockPartie = 4;
        private int _partieCount = 9;
        private List<string> _partieSort = new List<string>();

        public ConverterSettingsElection2()
        {
        }

        public void SetDefault()
        {
            _partieSort.Add("Partie 1");
            _partieSort.Add("Partie 2");
            _partieSort.Add("Partie 3");
            _partieSort.Add("Partie 4");
            _partieSort.Add("Partie 5");
            _partieSort.Add("Partie 6");
            _partieSort.Add("Partie 7");
            _partieSort.Add("Partie 8");
            _partieSort.Add("Partie 9");
        }

        public int RemoveLinesStart
        {
            get { return _removeLinesStart; }
            set { _removeLinesStart = value; }
        }

        public int RemoveLinesEnd
        {
            get { return _removeLinesEnd; }
            set { _removeLinesEnd = value; }
        }

        public int Indexline
        {
            get { return _indexline; }
            set { _indexline = value; }
        }

        public string IndexBzId
        {
            get { return _indexBzId; }
            set { _indexBzId = value; }
        }

        public string IndexGemId
        {
            get { return _indexGemId; }
            set { _indexGemId = value; }
        }

        public string IndexWb
        {
            get { return _indexWb; }
            set { _indexWb = value; }
        }

        public string IndexAbg
        {
            get { return _indexAbg; }
            set { _indexAbg = value; }
        }

        public string IndexValid
        {
            get { return _indexValid; }
            set { _indexValid = value; }
        }

        public string IndexInvalid
        {
            get { return _indexInvalid; }
            set { _indexInvalid = value; }
        }

        public string IndexPartie
        {
            get { return _indexPartie; }
            set { _indexPartie = value; }
        }

        public int OffsetCountPartie
        {
            get { return _offsetCountPartie; }
            set { _offsetCountPartie = value; }
        }

        public int BlockPartie
        {
            get { return _blockPartie; }
            set { _blockPartie = value; }
        }

        public int PartieCount
        {
            get { return _partieCount; }
            set { _partieCount = value; }
        }

        public string IndexSprengel
        {
            get { return _indexSprengel; }
            set { _indexSprengel = value; }
        }

        public List<string> PartieSort
        {
            get { return _partieSort; }
            set { _partieSort = value; }
        }

        public int OffsetNamePartie
        {
            get { return _offsetNamePartie; }
            set { _offsetNamePartie = value; }
        }
    }
}
