using System;
using System.Collections.Generic;
using System.Timers;
using System.Windows;
using Microsoft.Win32;
using PluginInterface;

namespace PluginElectionDataConverter
{
    /// <summary>
    /// Interaction logic for .xaml
    /// </summary>
    public partial class PluginElectionDataConverter : PluginBase
    {
        private IConverter _converter;
        // AutoReset is off: the next run is scheduled after the previous one finished, so runs never overlap
        private readonly Timer _conTimer = new Timer(5000) { AutoReset = false };
        private volatile bool _autoConvert;

        private delegate void NoParamDelegate();

        public PluginElectionDataConverter()
        {
            _pluginName = "DATACONVERTER";
            _description = "Election Data Converter";
            InitializeComponent();
            _conTimer.Elapsed += _conTimer_Elapsed;
        }

        public override string GetPluginInfo()
        {
            return "\n" + PluginName + ": " + Description + "\nSETDATA: CONVERT\n";
        }

        public override void Close()
        {
            _autoConvert = false;
            _conTimer.Stop();
            _conTimer.Dispose();
            base.Close();
        }

        public override void SetData(string data)
        {
            string[] d = data.Split(new[] { "|" }, StringSplitOptions.RemoveEmptyEntries);
            LogMessageInfo("Get External Command: "+ data);
            if (d.Length < 3)
            {
                LogMessageWarn("Invalid command: " + data);
                return;
            }
            if (d[2] == "CONVERT")
            {

                if (Dispatcher.CheckAccess())
                {
                    Convert();
                }
                else
                {
                    Dispatcher.Invoke(new NoParamDelegate(Convert));
                }
                
            }
        }

        public override void SetSettings(List<string> setting)
        {
            base.SetSettings(setting);
        }

        private void Convert()
        {
            _converter = GetConverter();
            try
            {
                if (_converter != null && _converter.Convert() > 0)
                {
                    LogMessageInfo("Converted");
                    Send2Display("UPDATE");
                }
            }
            catch (Exception exception)
            {
                LogMessageError(exception.Message);
            }
        }


        private void _conTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            try
            {
                IConverter converter = _converter;
                if (converter != null && converter.Convert() > 0)
                {
                    LogMessageInfo("Converted");
                    Send2Display("UPDATE");
                }
            }
            catch (Exception exception)
            {
                LogMessageError(exception.Message);
            }
            finally
            {
                if (_autoConvert)
                    _conTimer.Start();
            }
        }

        private void Btn_open_input_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog { Title = "Select Input File" };
            if (ofd.ShowDialog().GetValueOrDefault())
            {
                tb_file_input.Text = ofd.FileName;
            }
        }


        private void Btn_open_bmi_output_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog
            {
                Title = "Export B txt File",
                AddExtension = true,
                DefaultExt = ".txt"
            };
            if (sfd.ShowDialog().GetValueOrDefault())
            {
                tb_file_bmi_output.Text = sfd.FileName;
            }
        }

        private void Btn_convert_bmi_Click(object sender, RoutedEventArgs e)
        {
            _converter = GetConverter();
            try
            {
                if (_converter != null && _converter.Convert() > 0)
                {
                    LogMessageInfo("Converted");
                    Send2Display("UPDATE");
                }
            }
            catch (Exception exception)
            {
                LogMessageError(exception.Message);
            }
            
        }

        public void LogError(string msg)
        {
            LogMessageError(msg);
        }

        public void LogWarn(string msg)
        {
            LogMessageWarn(msg);
        }

        private void Cb_autoconvert_Click(object sender, RoutedEventArgs e)
        {
            if (cb_autoconvert.IsChecked == true)
            {
                _converter = GetConverter();
                if (_converter == null)
                {
                    cb_autoconvert.IsChecked = false;
                    return;
                }
                SetGuiState(false);
                _autoConvert = true;
                _conTimer.Start();
            }
            else
            {
                _autoConvert = false;
                _conTimer.Stop();
                SetGuiState(true);
            }
        }

        void SetGuiState(bool isenable)
        {
            tb_file_bmi_output.IsEnabled = isenable;
            tb_file_input.IsEnabled = isenable;
            cb_convert_setting.IsEnabled = isenable;
            btn_open_input.IsEnabled = isenable;
            btn_open_bmi_output.IsEnabled = isenable;
            btn_convert_bmi.IsEnabled = isenable;
        }

        public void Send2Display(string data)
        {
            OnInterDataTrigger("ELECTIONDISPLAY", data);
        }

        IConverter GetConverter()
        {
            switch (cb_convert_setting.SelectedIndex)
            {
                case 0:
                    return new ConverterElection2(tb_file_input.Text, tb_file_bmi_output.Text, this,
                        cb_output_len.SelectedIndex);
                case 1:
                    return new ConverterElection1(tb_file_input.Text, tb_file_bmi_output.Text, this,
                        cb_output_len.SelectedIndex);
            }

            LogMessageError("No converter selected");
            return null;
        }
    }
}
