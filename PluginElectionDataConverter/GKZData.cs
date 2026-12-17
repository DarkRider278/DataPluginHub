using System;
using System.Collections.Generic;

namespace PluginElectionDataConverter
{
    class GKZData
    {
        private string _gid;
        private string _description;
        private int _eligiblevoters;
        private int _submitted;
        private int _valid;
        private int _invalid;
        private List<int> _parties;
        private bool _isspregel;
        public GKZData(string gid, string description, int anzahlparteien = 12)
        {
            _gid = gid;
            _eligiblevoters = 0;
            _submitted = 0;
            _invalid = 0;
            _valid = 0;
            _description = description;
            _parties = new List<int>();
            for (int i = 0; i < anzahlparteien; i++)
                _parties.Add(0);

        }

        public void ClearData()
        {
            _eligiblevoters = 0;
            _submitted = 0;
            _invalid = 0;
            _valid = 0;
            for (int i = 0; i < _parties.Count; i++)
                _parties[i] = 0;
        }

        public string Gid
        {
            get { return _gid; }
        }

        public int Eligiblevoters
        {
            get { return _eligiblevoters; }
        }

        public int Submitted
        {
            get { return _submitted; }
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
        }

        public void AddWb(string value)
        {
            _eligiblevoters += ParseOrZero(value);
        }
        public void AddWb(int value)
        {
            _eligiblevoters += value;
        }
        public void AddAbg(string value)
        {
            _submitted += ParseOrZero(value);
        }
        public void AddAbg(int value)
        {
            _submitted += value;
        }
        public void AddInvalid(string value)
        {
            _invalid += ParseOrZero(value);
        }
        public void AddInvalid(int value)
        {
            _invalid += value;
        }

        public void AddValid(string value)
        {
            _valid += ParseOrZero(value);
        }
        public void AddValid(int value)
        {
            _valid += value;
        }
        public void AddParties(int pos, string value)
        {
            if (pos >= 0 && pos < _parties.Count)
                _parties[pos] += ParseOrZero(value);
        }

        // Empty or invalid values count as 0 (data may not be available yet)
        private static int ParseOrZero(string value)
        {
            int n;
            return Int32.TryParse(value, out n) ? n : 0;
        }

        public void AddParties(int pos, int value)
        {
            _parties[pos] += value;
        }

        public int GetParties(int pos)
        {
            return _parties[pos];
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
                s = string.Format("C{5:00}{6:00}{0}{1:0000000}{2:0000000}{3:0000000}{4:0000000}", tgkz, _eligiblevoters, _submitted, _invalid,
                    _valid, DateTime.Now.Year.ToString().Remove(0,2), DateTime.Now.Month);
            }
            else
            {
                s = string.Format("{0}{5:0000}{6:00}0000000{1:0000000}00000000000000{2:0000000}{3:0000000}{4:0000000}", tgkz, _eligiblevoters, _submitted, _invalid,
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
            string s = string.Format("{0};{5};{1};{2};{3};{4}", tgkz, _eligiblevoters, _submitted, _invalid, _valid, _description);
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
    }
}
