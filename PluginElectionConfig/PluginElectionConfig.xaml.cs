using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using PluginInterface;
using HelpUtility;

namespace PluginElectionConfig
{
    /// <summary>
    /// Interaction logic for .xaml
    /// </summary>
    public partial class PluginElectionConfig : PluginBase
    {
        private List<Candidate> _candidates = new List<Candidate>();
        private Candidate _currentcan = null;

        private string[] _sepnl = new[] { "\n", "\r" };
        private string[] _sepcomma = new[] { "," };
        public PluginElectionConfig()
        {
            _pluginName = "ELECTIONCONFIG";
            _description = "Election Config";
            InitializeComponent();
        }

        private void Btn_file_load_custom_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.InitialDirectory = tb_path.Text;
            if (ofd.ShowDialog() == true)
            {
                tb_file.Text = ofd.FileName;
                LoadData(ofd.FileName);
            }
        }

        private void Btn_file_load_default_Click(object sender, RoutedEventArgs e)
        {
            tb_file.Text = Path.Combine(tb_path.Text, "basicSettingsInclColortable.xml");
            LoadData(Path.Combine(tb_path.Text, "basicSettingsInclColortable.xml"));
        }

        private void Btn_file_save_Click(object sender, RoutedEventArgs e)
        {
            if (tb_file.Text == "")
                return;
            SaveData(tb_file.Text);
        }

        private void Btn_file_save_as_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.FileName = tb_file.Text;
            if (sfd.ShowDialog() == true)
            {
                SaveData(sfd.FileName);
                tb_file.Text = sfd.FileName;
            }
        }

        private void Btn_file_save_default_Click(object sender, RoutedEventArgs e)
        {
            SaveData(Path.Combine(tb_path.Text, "basicSettingsInclColortable.xml"));
            tb_file.Text = Path.Combine(tb_path.Text, "basicSettingsInclColortable.xml");
        }


        void LoadData(string file)
        {
            try
            {
                _candidates.Clear();
                string data = File.ReadAllText(file);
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

                tmp = StringHelper.GetSubString(data, "<rankingLocalGlobal>", "</rankingLocalGlobal>");
                tmp = StringHelper.GetSubString(tmp, "<id=set>", "</");
                cb_global_sort.Text = tmp;

                tmp = StringHelper.GetSubString(data, "<specificOrder>", "</specificOrder>");
                tmp = StringHelper.GetSubString(tmp, "<id=set>", "</");
                cb_sort_define.Text = tmp;

                tmp = StringHelper.GetSubString(data, "<election>", "</election>");
                tb_elect_typ.Text = tmp;

                tmp = StringHelper.GetSubString(data, "<tickerlevel>", "</tickerlevel>");
                cb_ticker_level.Text = tmp;

                tmp = StringHelper.GetSubString(data, "<roundingNorm>", "</roundingNorm>");
                cb_rounding.Text = tmp;

                tmp = StringHelper.GetSubString(data, "<roundingAlt>", "</roundingAlt>");
                tb_round_index.Text = tmp;

                tmp = StringHelper.GetSubString(data, "<ranking>", "</ranking>");
                lines = tmp.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries);

                lb_sort_general.Items.Clear();
                SortedDictionary<int, string> ranking = new SortedDictionary<int, string>();
                foreach (string line in lines)
                {
                    id = StringHelper.GetSubString(line, "=", ">");
                    value = StringHelper.GetSubString(line, ">", "</");
                    if (int.TryParse(id, out int index))
                        ranking[index] = value;
                    else if (id != "")
                        LogMessageWarn("Read Reihung: invalid id " + id);
                }
                foreach (string v in ranking.Values)
                    lb_sort_general.Items.Add(v);

                tmp = StringHelper.GetSubString(data, "<hiRanking>", "</hiRanking>");
                tmp = StringHelper.GetSubString(tmp, "<id=set>", "</");
                lines = tmp.Split(_sepcomma, StringSplitOptions.RemoveEmptyEntries);
                lb_sort_hinner.Items.Clear();
                foreach (string line in lines)
                {
                    lb_sort_hinner.Items.Add(line);
                }

                tmp = StringHelper.GetSubString(data, "<haRanking>", "</haRanking>");
                tmp = StringHelper.GetSubString(tmp, "<id=set>", "</");
                lines = tmp.Split(_sepcomma, StringSplitOptions.RemoveEmptyEntries);
                lb_sort_hajek.Items.Clear();
                foreach (string line in lines)
                {
                    lb_sort_hajek.Items.Add(line);
                }

                LoadBmi(StringHelper.GetSubString(data, "<bIndex>", "</bIndex>"), "bi");
                LoadBmi(StringHelper.GetSubString(data, "<bIndexComp>", "</bIndexComp>"), "bic");

                string tmp2 = StringHelper.GetSubString(data, "<hiDefaultText>", "</hiDefaultText>");
                tmp = StringHelper.GetSubString(tmp2, "<id=left1>", "</");
                tb_hinner_text_l1.Text = tmp;
                tmp = StringHelper.GetSubString(tmp2, "<id=left2>", "</");
                tb_hinner_text_l2.Text = tmp;
                tmp = StringHelper.GetSubString(tmp2, "<id=right1>", "</");
                tb_hinner_text_r1.Text = tmp;
                tmp = StringHelper.GetSubString(tmp2, "<id=right2>", "</");
                tb_hinner_text_r2.Text = tmp;

                UpdateCanList();
            }
            catch (Exception e)
            {
                LogMessageError(e.Message,e);
                //MessageBox.Show(e.Message + "\n" + e.StackTrace);
            }
        }

        void SaveData(string file)
        {
            try
            {
                StringBuilder sb = new StringBuilder();

                sb.AppendLine("<rankingLocalGlobal>");
                sb.AppendLine("\t<id=set>" + cb_global_sort.Text + "</id>");
                sb.AppendLine("</rankingLocalGlobal>");
                sb.AppendLine();

                sb.AppendLine("<hiRanking>");
                sb.AppendLine("\t<id=set>" + GetLbSort(lb_sort_hinner) + "</id>");
                sb.AppendLine("</hiRanking>");
                sb.AppendLine();

                sb.AppendLine("<haRanking>");
                sb.AppendLine("\t<id=set>" + GetLbSort(lb_sort_hajek) + "</id>");
                sb.AppendLine("</haRanking>");
                sb.AppendLine();

                sb.AppendLine("<specificOrder>");
                sb.AppendLine("\t<id=set>" + cb_sort_define.Text + "</id>");
                sb.AppendLine("</specificOrder>");
                sb.AppendLine();

                sb.AppendLine("<hiDefaultText>");
                sb.AppendLine("\t<id=left1>" + tb_hinner_text_l1.Text + "</id>");
                sb.AppendLine("\t<id=left2>" + tb_hinner_text_l2.Text + "</id>");
                sb.AppendLine("\t<id=right1>" + tb_hinner_text_r1.Text + "</id>");
                sb.AppendLine("\t<id=right2>" + tb_hinner_text_r2.Text + "</id>");
                sb.AppendLine("</hiDefaultText>");
                sb.AppendLine();

                sb.AppendLine("<ranking>");
                for (int i = 0; i < lb_sort_general.Items.Count; i++)
                {
                    sb.AppendLine(string.Format("\t<id={0}>{1}</id>", i + 1, lb_sort_general.Items[i]));
                }
                sb.AppendLine("</ranking>");
                sb.AppendLine();

                sb.AppendLine("<forname>");
                foreach (Candidate candidate in _candidates)
                {
                    sb.AppendLine(string.Format("\t<id={0}>{1}</id>", candidate.ID, candidate.Forname));
                }
                sb.AppendLine("</forname>");
                sb.AppendLine();
                sb.AppendLine("<name>");
                foreach (Candidate candidate in _candidates)
                {
                    sb.AppendLine(string.Format("\t<id={0}>{1}</id>", candidate.ID, candidate.Name));
                }
                sb.AppendLine("</name>");
                sb.AppendLine();
                sb.AppendLine("<photoUUID>");
                foreach (Candidate candidate in _candidates)
                {
                    sb.AppendLine(string.Format("\t<id={0}>{1}</id>", candidate.ID, candidate.Logo));
                }
                sb.AppendLine("</photoUUID>");
                sb.AppendLine();
                sb.AppendLine("<candInclBgUUID>");
                foreach (Candidate candidate in _candidates)
                {
                    sb.AppendLine(string.Format("\t<id={0}>{1}</id>", candidate.ID, candidate.Photo));
                }
                sb.AppendLine("</candInclBgUUID>");
                sb.AppendLine();
                sb.AppendLine("<colortableRGB>");
                foreach (Candidate candidate in _candidates)
                {
                    sb.AppendLine(string.Format("\t<id={0}>{1},{2},{3}</id>", candidate.ID, candidate.Color1.R, candidate.Color1.G, candidate.Color1.B));
                }
                sb.AppendLine("</colortableRGB>");
                sb.AppendLine();
                sb.AppendLine("<colortable2RGB>");
                foreach (Candidate candidate in _candidates)
                {
                    sb.AppendLine(string.Format("\t<id={0}>{1},{2},{3}</id>", candidate.ID, candidate.Color2.R, candidate.Color2.G, candidate.Color2.B));
                }
                sb.AppendLine("</colortable2RGB>");
                sb.AppendLine();

                sb.AppendLine("<colortableFRGB>");
                foreach (Candidate candidate in _candidates)
                {
                    sb.AppendLine(string.Format("\t<id={0}>{1},{2},{3}</id>", candidate.ID, candidate.Color3.R, candidate.Color3.G, candidate.Color3.B));
                }
                sb.AppendLine("</colortableFRGB>");
                sb.AppendLine();
                sb.AppendLine("<bIndex>");
                string bmi;
                foreach (Candidate candidate in _candidates)
                {
                    bmi = candidate.GetBmi();
                    if (bmi != "")
                        sb.AppendLine(bmi);
                }
                sb.AppendLine("</bIndex>");
                sb.AppendLine();
                sb.AppendLine("<bIndexComp>");
                foreach (Candidate candidate in _candidates)
                {
                    bmi = candidate.GetBmiVgl();
                    if (bmi != "")
                        sb.AppendLine(bmi);
                }
                sb.AppendLine("</bIndexComp>");
                sb.AppendLine();

                sb.AppendLine("<election>" + tb_elect_typ.Text + "</election>");
                sb.AppendLine();
                sb.AppendLine("<tickerlevel>" + cb_ticker_level.Text + "</tickerlevel>");
                sb.AppendLine();
                sb.AppendLine("<roundingNorm>" + cb_rounding.Text + "</roundingNorm>");
                sb.AppendLine();
                sb.AppendLine("<roundingAlt>" + tb_round_index.Text + "</roundingAlt>");


                File.WriteAllText(file, sb.ToString());

            }
            catch (Exception e)
            {
                LogMessageError(e.Message,e);
                //MessageBox.Show(e.Message + "\n" + e.StackTrace);
            }
        }

        private void LoadBmi(string section, string typ)
        {
            foreach (string s in StringHelper.GetSubStrings(section, "<id", "</id>"))
            {
                string id = StringHelper.GetSubString(s, "=", ">");
                foreach (string line in s.Split(_sepnl, StringSplitOptions.RemoveEmptyEntries))
                {
                    string gk = StringHelper.GetSubString(line, "gkzid=", ">");
                    if (gk == "")
                        continue;
                    if (!int.TryParse(gk, out int index) || index < 0 || index >= Candidate.BmiCount)
                    {
                        LogMessageWarn("Read BMI: invalid gkzid " + gk);
                        continue;
                    }
                    AddEntry(id, StringHelper.GetSubString(line, ">", "</"), typ, index);
                }
            }
        }

        private static bool TryParseColor(string value, string[] sep, out Color color)
        {
            color = Colors.Black;
            string[] co = value.Split(sep, StringSplitOptions.RemoveEmptyEntries);
            if (co.Length < 3 || !byte.TryParse(co[0], out byte r) || !byte.TryParse(co[1], out byte g) || !byte.TryParse(co[2], out byte b))
                return false;
            color = Color.FromRgb(r, g, b);
            return true;
        }

        void AddEntry(string id, string value, string typ, int index = 0)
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
                    if (TryParseColor(value, _sepcomma, out Color col))
                        c.Color1 = col;
                    else
                        LogMessageWarn("Invalid color for " + id + ": " + value);
                    break;
                case "color2":
                    if (TryParseColor(value, _sepcomma, out col))
                        c.Color2 = col;
                    else
                        LogMessageWarn("Invalid color for " + id + ": " + value);
                    break;
                case "color3":
                    if (TryParseColor(value, _sepcomma, out col))
                        c.Color3 = col;
                    else
                        LogMessageWarn("Invalid color for " + id + ": " + value);
                    break;

                case "bi":
                    c.Bmi[index] = value;
                    break;
                case "bic":
                    c.BmiVgl[index] = value;
                    break;
            }
        }

        public string GetLbSort(ListBox lb)
        {
            string[] arr = new string[lb.Items.Count];
            for (int i = 0; i < lb.Items.Count; i++)
            {
                arr[i] = lb.Items[i].ToString();
            }
            return string.Join(",", arr);
        }

        void UpdateCanList()
        {
            lb_can.Items.Clear();
            lb_preset.Items.Clear();
            lb_bmi.Items.Clear();
            foreach (Candidate candidate in _candidates)
            {
                lb_can.Items.Add(candidate.ID);
                lb_preset.Items.Add(candidate.ID);
                lb_bmi.Items.Add(candidate.ID);
            }
        }

        private void Bt_can_add_Click(object sender, RoutedEventArgs e)
        {
            Candidate c = new Candidate("NEW");
            _candidates.Add(c);
            UpdateCanList();
        }

        private void Btn_can_del_Click(object sender, RoutedEventArgs e)
        {
            if (_currentcan == null)
                return;
            _candidates.Remove(_currentcan);
            _currentcan = null;
            UpdateCanList();
        }

        private void Btn_can_update_Click(object sender, RoutedEventArgs e)
        {
            if (_currentcan == null)
                return;
            string newId = tb_id.Text.Trim();
            if (newId == "")
            {
                MessageBox.Show("ID must not be empty");
                return;
            }
            if (_candidates.Exists(c => c != _currentcan && c.ID == newId))
            {
                MessageBox.Show("ID already exists: " + newId);
                return;
            }
            _currentcan.ID = newId;
            _currentcan.Name = tb_name.Text;
            _currentcan.Forname = tb_forname.Text;
            _currentcan.Logo = tb_img_1.Text;
            _currentcan.Photo = tb_img_2.Text;
            _currentcan.Color1 = cp_color_1.SelectedColor ?? _currentcan.Color1;
            _currentcan.Color2 = cp_color_2.SelectedColor ?? _currentcan.Color2;
            _currentcan.Color3 = cp_color_3.SelectedColor ?? _currentcan.Color3;
            UpdateCanList();
        }

        private void Lb_can_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int i = lb_can.SelectedIndex;
            if (i < 0 || i >= _candidates.Count)
                return;
            _currentcan = _candidates[i];
            tb_id.Text = _currentcan.ID;
            tb_name.Text = _currentcan.Name;
            tb_forname.Text = _currentcan.Forname;
            tb_img_1.Text = _currentcan.Logo;
            tb_img_2.Text = _currentcan.Photo;
            cp_color_1.SelectedColor = _currentcan.Color1;
            cp_color_2.SelectedColor = _currentcan.Color2;
            cp_color_3.SelectedColor = _currentcan.Color3;
        }

        private void Btn_add_general_Click(object sender, RoutedEventArgs e)
        {
            int i = lb_preset.SelectedIndex;
            if (i < 0)
                return;
            string s = lb_preset.Items[i].ToString();
            lb_sort_general.Items.Add(s);
        }

        private void Btn_del_general_Click(object sender, RoutedEventArgs e)
        {
            int i = lb_sort_general.SelectedIndex;
            if (i < 0)
                return;
            lb_sort_general.Items.RemoveAt(i);
        }

        private void Btn_add_hinner_Click(object sender, RoutedEventArgs e)
        {
            int i = lb_preset.SelectedIndex;
            if (i < 0)
                return;
            string s = lb_preset.Items[i].ToString();
            lb_sort_hinner.Items.Add(s);
        }

        private void Btn_del_hinner_Click(object sender, RoutedEventArgs e)
        {
            int i = lb_sort_hinner.SelectedIndex;
            if (i < 0)
                return;
            lb_sort_hinner.Items.RemoveAt(i);
        }

        private void Btn_add_hajek_Click(object sender, RoutedEventArgs e)
        {
            int i = lb_preset.SelectedIndex;
            if (i < 0)
                return;
            string s = lb_preset.Items[i].ToString();
            lb_sort_hajek.Items.Add(s);
        }

        private void Btn_del_hajek_Click(object sender, RoutedEventArgs e)
        {
            int i = lb_sort_hajek.SelectedIndex;
            if (i < 0)
                return;
            lb_sort_hajek.Items.RemoveAt(i);
        }

        private TextBox[] GkzBoxes()
        {
            return new[] { tb_gkz_0, tb_gkz_1, tb_gkz_2, tb_gkz_3, tb_gkz_4, tb_gkz_5, tb_gkz_6, tb_gkz_7, tb_gkz_8, tb_gkz_9 };
        }

        private TextBox[] GkzVglBoxes()
        {
            return new[] { tb_gkz_vgl_0, tb_gkz_vgl_1, tb_gkz_vgl_2, tb_gkz_vgl_3, tb_gkz_vgl_4, tb_gkz_vgl_5, tb_gkz_vgl_6, tb_gkz_vgl_7, tb_gkz_vgl_8, tb_gkz_vgl_9 };
        }

        private void Lb_bmi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int i = lb_bmi.SelectedIndex;
            if (i < 0 || i >= _candidates.Count)
                return;
            _currentcan = _candidates[i];
            TextBox[] gkz = GkzBoxes();
            TextBox[] vgl = GkzVglBoxes();
            for (int n = 0; n < Candidate.BmiCount; n++)
            {
                gkz[n].Text = _currentcan.Bmi[n];
                vgl[n].Text = _currentcan.BmiVgl[n];
            }
        }

        private void Btn_update_bmi_Click(object sender, RoutedEventArgs e)
        {
            if (_currentcan == null)
                return;
            TextBox[] gkz = GkzBoxes();
            TextBox[] vgl = GkzVglBoxes();
            for (int n = 0; n < Candidate.BmiCount; n++)
            {
                _currentcan.Bmi[n] = gkz[n].Text;
                _currentcan.BmiVgl[n] = vgl[n].Text;
            }
        }
    }

    public class Candidate
    {
        public const int BmiCount = 10;

        private static readonly Color DefaultColor3 = Color.FromRgb(235, 235, 235);

        public Candidate(string id)
        {
            ID = id;
        }

        public string ID { get; set; }
        public string Name { get; set; }
        public string Forname { get; set; }
        public string Logo { get; set; }
        public string Photo { get; set; }
        public Color Color1 { get; set; } = Colors.Black;
        public Color Color2 { get; set; } = Colors.White;
        public Color Color3 { get; set; } = DefaultColor3;
        public string[] Bmi { get; } = new string[BmiCount];
        public string[] BmiVgl { get; } = new string[BmiCount];

        public string GetBmi()
        {
            return BuildBmi(Bmi);
        }

        public string GetBmiVgl()
        {
            return BuildBmi(BmiVgl);
        }

        // Empty string if all values are empty (nothing to write)
        private string BuildBmi(string[] values)
        {
            if (values.All(string.IsNullOrEmpty))
                return "";
            StringBuilder sb = new StringBuilder();
            sb.Append("\t<id=" + ID + ">");
            for (int i = 0; i < values.Length; i++)
                sb.Append("\n\t\t<gkzid=" + i + ">" + values[i] + "</gkzid>");
            sb.Append("\n\t</id>");
            return sb.ToString();
        }
    }
}
