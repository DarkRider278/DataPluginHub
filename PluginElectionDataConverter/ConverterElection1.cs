using System;
using System.Collections.Generic;
using System.IO;
using HelpUtility;
using Newtonsoft.Json;

namespace PluginElectionDataConverter
{
    internal class ConverterElection1 : ConverterBase
    {
        private ConverterSettingsElection1 _settings;

        public ConverterElection1(string filein, string fileout, PluginElectionDataConverter master, int outputlen)
            : base(filein, fileout, master, outputlen)
        {
            string sf = Path.Combine(_master.PluginPath, "config_el1.xml");
            if (!File.Exists(sf))
            {
                _settings = new ConverterSettingsElection1();
                _settings.SetDefault();
                SerializeHelper.SaveXml(_settings, sf);
            }
            _settings = SerializeHelper.LoadXml<ConverterSettingsElection1>(sf);
        }

        protected override List<string> PartieSort
        {
            get { return _settings.PartieSort; }
        }

        protected override int Parse()
        {
            string data = File.ReadAllText(_filein);
            JsonElection1 js = JsonConvert.DeserializeObject<JsonElection1>(data);
            if (js == null || js.Wien == null)
            {
                _master.LogError("Json is NULL");
                return -1;
            }

            int gkzindex = GetGKZData("90000", "BL");
            _gkzs[gkzindex].AddAbg(js.Wien.VotesCast);
            _gkzs[gkzindex].AddValid(js.Wien.Valid);
            _gkzs[gkzindex].AddInvalid(js.Wien.Invalid);
            _gkzs[gkzindex].AddWb(js.Wien.EligibleVoter);
            AddResults(gkzindex, js.Wien.Result);

            foreach (JsonElection1_WK wahlkreise in js.Wien.WKs ?? new List<JsonElection1_WK>())
            {
                gkzindex = GetGKZData(GetWahlkreis(wahlkreise.WK), wahlkreise.WK);
                _gkzs[gkzindex].AddAbg(wahlkreise.VotesCast);
                _gkzs[gkzindex].AddValid(wahlkreise.Valid);
                _gkzs[gkzindex].AddInvalid(wahlkreise.Invalid);
                _gkzs[gkzindex].AddWb(wahlkreise.EligibleVoter);
                AddResults(gkzindex, wahlkreise.Result);

                foreach (JsonElection1_B bezirke in wahlkreise.Districts ?? new List<JsonElection1_B>())
                {
                    gkzindex = GetGKZData(bezirke.DistrictCode, bezirke.District);
                    _gkzs[gkzindex].AddAbg(bezirke.VotesCast);
                    _gkzs[gkzindex].AddValid(bezirke.Valid);
                    _gkzs[gkzindex].AddInvalid(bezirke.Invalid);
                    _gkzs[gkzindex].AddWb(bezirke.EligibleVoter);
                    AddResults(gkzindex, bezirke.Result);
                }
            }
            return 1;
        }

        void AddResults(int gkzindex, List<JsonElection1_Result> results)
        {
            foreach (JsonElection1_Result ergebnis in results ?? new List<JsonElection1_Result>())
            {
                int pi = GetPartieIndex(ergebnis.Name);
                if (pi > -1)
                    _gkzs[gkzindex].AddParties(pi, ergebnis.Votes);
                else
                    _master.LogWarn("Unknow Name: " + ergebnis.Name);
            }
        }

        string GetWahlkreis(string value)
        {
            switch (value)
            {
                case "W1":
                    return "9A000";
                case "W2":
                    return "9B000";
                case "W3":
                    return "9C000";
                case "W4":
                    return "9D000";
                case "W5":
                    return "9E000";
                case "W6":
                    return "9F000";
                case "W7":
                    return "9G000";
            }
            _master.LogError("WK not found: " + value);
            return "BBBBB";
        }
    }

    public class ConverterSettingsElection1
    {
        private List<string> _partieSort = new List<string>();

        public ConverterSettingsElection1()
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
        }

        public List<string> PartieSort
        {
            get { return _partieSort; }
            set { _partieSort = value; }
        }

    }

    class JsonElection1
    {
        public string LongName { get; set; }
        public string Timestamp { get; set; }
        public JsonElection1_W Wien { get; set; }
    }

    public class JsonElection1_W
    {
        public string LWK { get; set; }
        public int EligibleVoter { get; set; }
        public int VotesCast { get; set; }
        public int Valid { get; set; }
        public int Invalid { get; set; }
        public List<JsonElection1_Result> Result { get; set; }
        public List<JsonElection1_WK> WKs { get; set; }
    }

    public class JsonElection1_WK
    {
        public string Typ { get; set; }
        public string WK { get; set; }
        public int EligibleVoter { get; set; }
        public int VotesCast { get; set; }
        public int Valid { get; set; }
        public int Invalid { get; set; }
        public List<JsonElection1_Result> Result { get; set; }
        public List<JsonElection1_B> Districts { get; set; }
    }

    public class JsonElection1_Result
    {
        public string Name { get; set; }
        public int Votes { get; set; }
    }

    public class JsonElection1_B
    {
        public string Typ { get; set; }
        public string WK { get; set; }
        public string District { get; set; }
        public string DistrictCode { get; set; }
        public int EligibleVoter { get; set; }
        public int VotesCast { get; set; }
        public int Valid { get; set; }
        public int Invalid { get; set; }
        public List<JsonElection1_Result> Result { get; set; }
    }

}
