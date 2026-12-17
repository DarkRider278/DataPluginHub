using System;
using System.Collections.Generic;
using System.IO;

namespace PluginElectionDataConverter
{
    internal abstract class ConverterBase : IConverter
    {
        protected readonly string _filein;
        protected readonly string _fileout;
        protected readonly int _outputlen;
        protected readonly List<GKZData> _gkzs = new List<GKZData>();
        protected readonly PluginElectionDataConverter _master;

        protected ConverterBase(string filein, string fileout, PluginElectionDataConverter master, int outputlen)
        {
            _master = master;
            _filein = filein;
            _fileout = fileout;
            _outputlen = outputlen;
        }

        protected abstract List<string> PartieSort { get; }

        // Fills _gkzs from the input file. Returns > 0 on success, otherwise the result of Convert().
        protected abstract int Parse();

        public int Convert()
        {
            try
            {
                _gkzs.Clear();
                if (!File.Exists(_filein))
                {
                    _master.LogError("File Missing");
                    return 0;
                }

                int result = Parse();
                if (result <= 0)
                    return result;

                List<string> o = new List<string>();
                if (_outputlen == 0)
                    o.Add("C4xDATE5xGKZ7xWB7xABG7xUNG7xGUL20x7PARTIE");
                else
                    o.Add("5xGKZ6xDATE7xNULL7xWB14xNULL7xABG7xUNG7xGUL12x7PARTIE");
                foreach (GKZData d in _gkzs)
                {
                    o.Add(d.GetLine(_outputlen));
                }
                File.WriteAllLines(_fileout, o);
            }
            catch (Exception e)
            {
                _master.LogError(e.Message);
                _master.LogError(e.StackTrace);
                return -1;
            }

            try
            {
                foreach (GKZData d in _gkzs)
                {
                    _master.Send2Display(d.GetDisplay(PartieSort));
                }
            }
            catch (Exception e)
            {
                _master.LogError(e.Message);
                _master.LogError(e.StackTrace);
                return -2;
            }
            return 1;
        }

        protected int GetGKZData(string id, string description)
        {
            for (int i = 0; i < _gkzs.Count; i++)
            {
                if (_gkzs[i].Gid == id)
                    return i;
            }
            _gkzs.Add(new GKZData(id, description));
            return _gkzs.Count - 1;
        }

        protected int GetPartieIndex(string partie)
        {
            return PartieSort.IndexOf(partie);
        }
    }
}
