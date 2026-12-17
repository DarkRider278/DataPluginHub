using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using BaseCommunication.Serial;
using NetMQ;
using NetMQ.Sockets;
using Newtonsoft.Json;
using PluginInterface;
using VIZCommunicator;

namespace PluginBlueRobinReciever
{
    /// <summary>
    /// Interaktionslogik für UserControl1.xaml
    /// </summary>
    public partial class BlueRobinReciever : PluginBase
    {
        private SerialChannel _channel;
        private volatile bool _running;
        private volatile bool _runningExt;
        private Thread _serialThread;
        private Thread _extThread;

        private VizSharedMemoryCommands _viz;
        private VizSharedMemoryCommands _viz2;

        private const int MAXHB = 16;
        private HbChannel[] _hbChannels;

        private DispatcherTimer _guiTimer;

        private SubscriberSocket _subscriber;


        public BlueRobinReciever()
        {
            _pluginName = "BLUEROBINREC";
            _description = "Blue Robin Reciever";
            InitializeComponent();
            _channel=new SerialChannel();
            _channel.BaudRate = 115200;
            _channel.DataBits = 8;
            _channel.StopBits = StopBits.One;
            _channel.Parity = Parity.None;
            _hbChannels=new HbChannel[MAXHB];
            for (int i = 0; i < MAXHB; i++)
            {
                _hbChannels[i]=new HbChannel();
            }

            _guiTimer = new DispatcherTimer();
            _guiTimer.Interval = new TimeSpan(0, 0, 0, 0, 200);
            _guiTimer.Tick += _guiTimer_Tick; ;
            _guiTimer.Start();

            _viz=new VizSharedMemoryCommands();
            _viz.RemoteMachine = "127.0.0.1";
            _viz.RemotePort = 60001;

            _viz2 = new VizSharedMemoryCommands();
            _viz2.RemoteMachine = "127.0.0.1";
            _viz2.RemotePort = 60001;
        }

        private void _guiTimer_Tick(object sender, EventArgs e)
        {
            string s1="NODATA", s2="NODATA", s3 = "NODATA", s4 = "NODATA", s5 = "NODATA", s6 = "NODATA";
            for (int i = 0; i < MAXHB; i++)
            {
                if (_hbChannels[i].ID.ToString() == tb_sensor_1.Text)
                {
                    s1=_hbChannels[i].HeartBeat.ToString();
                    lbl_sensor_1.Content = s1;
                    _viz.SetSmSystem(tb_viz_1.Text, s1);
                    _viz2.SetSmSystem(tb_viz_1.Text, s1);
                }
                if (_hbChannels[i].ID.ToString() == tb_sensor_2.Text)
                {
                    s2 = _hbChannels[i].HeartBeat.ToString();
                    lbl_sensor_2.Content = s2;
                    _viz.SetSmSystem(tb_viz_2.Text, s2);
                    _viz2.SetSmSystem(tb_viz_2.Text, s2);
                }
                if (_hbChannels[i].ID.ToString() == tb_sensor_3.Text)
                {
                    s3 = _hbChannels[i].HeartBeat.ToString();
                    lbl_sensor_3.Content = s3;
                    _viz.SetSmSystem(tb_viz_3.Text, s3);
                    _viz2.SetSmSystem(tb_viz_3.Text, s3);
                }
                if (_hbChannels[i].ID.ToString() == tb_sensor_4.Text)
                {
                    s4 = _hbChannels[i].HeartBeat.ToString();
                    lbl_sensor_4.Content = s4;
                    _viz.SetSmSystem(tb_viz_4.Text, s4);
                    _viz2.SetSmSystem(tb_viz_4.Text, s4);
                }
                if (_hbChannels[i].ID.ToString() == tb_sensor_5.Text)
                {
                    s5 = _hbChannels[i].HeartBeat.ToString();
                    lbl_sensor_5.Content = s5;
                    _viz.SetSmSystem(tb_viz_5.Text, s5);
                    _viz2.SetSmSystem(tb_viz_5.Text, s5);
                }
                if (_hbChannels[i].ID.ToString() == tb_sensor_6.Text)
                {
                    s6 = _hbChannels[i].HeartBeat.ToString();
                    lbl_sensor_6.Content = s6;
                    _viz.SetSmSystem(tb_viz_6.Text, s6);
                    _viz2.SetSmSystem(tb_viz_6.Text, s6);
                }
            }

            if (ActiveSubscriber)
            {
                
                string data = string.Format("INFO|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}", _channel.IsActive(), _viz.Active,_viz2.Active, s1, s2,s3,s4,s5,s6);
                OnDataTrigger(data);
            }
        }

        public override void SetSettings(List<string> setting)
        {
            base.SetSettings(setting);
            foreach (string s in setting)
            {
                string[] s2 = s.Split(new [] {"=="},StringSplitOptions.None);
                if (s2.Length < 2)
                    continue;
                switch (s2[0])
                {
                    case "choosereciever":
                        if (Boolean.TryParse(s2[1].Trim(), out bool local))
                        {
                            if (local)
                            {
                                rb_local.IsChecked = true;
                                Rb_local_Click(null, null);
                            }
                            else
                            {
                                rb_external.IsChecked = true;
                                Rb_external_Click(null, null);
                            }
                        }

                        break;
                }
            }
        }

        public override void Close()
        {
            _guiTimer.Stop();
            if (Dispatcher.CheckAccess())
                StopAll();
            else
                Dispatcher.Invoke(StopAll);
        }

        private void StopAll()
        {
            StopSerial();
            StopExternal();
            if (_viz.Active)
                _viz.Active = false;
            if (_viz2.Active)
                _viz2.Active = false;
        }

        private void StopSerial()
        {
            _running = false;
            JoinThread(ref _serialThread);
            try
            {
                if (_channel.IsActive())
                    _channel.Disconnect();
            }
            catch (Exception ex)
            {
                LogMessageWarn("Error on disconnect: " + ex.Message);
            }
            btn_connect.Content = "Connect";
        }

        private void StopExternal()
        {
            _runningExt = false;
            JoinThread(ref _extThread);
            SubscriberSocket sub = _subscriber;
            _subscriber = null;
            if (sub != null)
            {
                try
                {
                    sub.Dispose();
                }
                catch (Exception ex)
                {
                    LogMessageWarn("Error closing socket: " + ex.Message);
                }
            }
            btn_connect_external.Content = "Connect";
        }

        private static void JoinThread(ref Thread t)
        {
            Thread th = t;
            t = null;
            if (th != null && th != Thread.CurrentThread)
                th.Join(2000);
        }

        private void ReportError(string msg)
        {
            LogMessageError(msg);
            Dispatcher.BeginInvoke(new Action(() => lbl_msg.Content = msg));
        }

        // Sends a command and reads the fixed-length answer; false if the device did not answer
        private bool Transact(byte[] send, int answerLen)
        {
            byte[] answer = new byte[32];
            _channel.ClearReceiveBuffer();
            _channel.Send(send);
            for (int i = 0; i < answerLen; i++)
            {
                if (!_channel.ReadByte(ref answer[i]))
                    return false;
            }
            return true;
        }

        private bool InitDevice()
        {
            _channel.Flush();
            return Transact(new byte[] { 0xD3, 0x01, 0x00, 0xD2 }, 5)
                && Transact(new byte[] { 0xD3, 0x0B, 0x01, 0x00, 0xD9 }, 4)
                && Transact(new byte[] { 0xD3, 0x0A, 0x01, 0x0A, 0xD2 }, 4)
                && Transact(new byte[] { 0xD3, 0x04, 0x00, 0xD7 }, 17)
                && Transact(new byte[] { 0xD3, 0x02, 0x03, 0x28, 0x28, 0x21, 0xF3 }, 4)
                && Transact(new byte[] { 0xD3, 0x19, 0x01, 0xFF, 0x34 }, 4);
        }

        private void Btn_connect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_serialThread != null || _channel.IsActive())
                {
                    StopSerial();
                    return;
                }

                _channel.Port = tb_comport.Text;
                _channel.Connect();
                if (!_channel.IsActive())
                {
                    lbl_msg.Content = "Not Connected";
                    return;
                }

                _running = true;
                _serialThread = new Thread(Reciever);
                _serialThread.IsBackground = true;
                _serialThread.Start();
                btn_connect.Content = "Disconnect";
            }
            catch (Exception exception)
            {
                LogMessageError(string.Format("EXC Connect Reciever: {0}", exception.Message));
                lbl_msg.Content = "Connect failed: " + exception.Message;
            }
        }

        private void Reciever()
        {
            byte[] revdata = new byte[32];
            byte[] sendch = new byte[] { 0xD3, 0x18, 0x01, 0x00,0xCA };
            int datalen = 0;
            int len=0;
            int channel=-1;
            int askch = -1;
            byte data=0;
            try
            {
                if (!InitDevice())
                {
                    ReportError("Reciever did not answer on init");
                    return;
                }

                while (_running)
                {
                    if (datalen > 31)
                    {
                        //reset
                        datalen = 0;
                    }

                    if (!_channel.ReadByte(ref data))
                        continue;
                    if (data == 0xD3 && datalen > 0 && revdata[0] != 0xD3)
                    {
                        //reset
                        datalen = 0;
                    }

                    revdata[datalen] = data;
                    datalen++;

                    if (datalen >= 4 && revdata[0] == 0xD3)
                    {
                        len = revdata[2];
                        if (datalen == (len + 4))
                        {
                            if (IsValid(datalen, revdata))
                            {
                                if (revdata[1] == 0x43 && revdata[2] == 0x03)
                                {
                                    //ID verloren
                                    channel = revdata[3];
                                    if (revdata[4] == 0X02 && channel >= 0 && channel < MAXHB)
                                    {
                                        _hbChannels[channel].ID = -1;
                                    }
                                }

                                if (revdata[1] == 0x18 && revdata[2] == 0x03)
                                {
                                    //neuer Sensor
                                    channel = askch;
                                    if (channel >= 0 && channel < MAXHB)
                                    {
                                        _hbChannels[channel].ID = (revdata[4] << 8) + revdata[5];
                                    }

                                    askch = -1;
                                }

                                if (revdata[1] == 0x41 && revdata[2] == 0x08)
                                {
                                    //daten
                                    channel = revdata[3];
                                    if (channel >= 0 && channel < MAXHB)
                                    {
                                        if (_hbChannels[channel].ID == -1)
                                        {
                                            //neue ID holen
                                            sendch[3] = (byte) channel;
                                            sendch[4] = GetCS(sendch);
                                            askch = channel;
                                            _channel.Send(sendch);
                                        }

                                        _hbChannels[channel].HeartBeat = revdata[9];
                                    }
                                }

                                datalen = 0;

                            }
                            else
                            {
                                //CS falsch
                                datalen = 0;
                            }
                        }
                        else if (datalen > (len + 4))
                        {
                            //reset
                            datalen = 0;
                        }
                        LogMessageDebug(String.Format("REC Data:{0}", BitConverter.ToString(revdata, 0, Math.Min(datalen, revdata.Length))),true);
                    }
                }
            }
            catch (Exception e)
            {
                if (_running)
                    ReportError(string.Format("EXC Reciever: {0}", e.Message));
            }
        }

        private bool IsValid(int len, byte[] data)
        {
            int c = 0;
            for (int i = 0; i < len ; i++)
            {
                c = c ^ data[i];
            }

            return c == 0;
        }

        private byte GetCS(byte[] data)
        {
            byte c = 0;
            for (int i = 0; i < 4; i++)
            {
                c = (byte) (c ^ data[i]);
            }

            return c;
        }

        private void Btn_connect_viz_Click(object sender, RoutedEventArgs e)
        {
            ToggleViz(_viz, tb_viz_ip, tb_viz_port, btn_connect_viz, "Viz");
        }

        private void Btn_connect_viz_2_Click(object sender, RoutedEventArgs e)
        {
            ToggleViz(_viz2, tb_viz_ip_2, tb_viz_port_2, btn_connect_viz_2, "Viz 2");
        }

        private void ToggleViz(VizSharedMemoryCommands viz, System.Windows.Controls.TextBox ip, System.Windows.Controls.TextBox port, System.Windows.Controls.Button button, string name)
        {
            try
            {
                if (viz.Active)
                {
                    viz.Active = false;
                    button.Content = name + " Connect";
                    return;
                }

                if (!int.TryParse(port.Text.Trim(), out int p))
                {
                    lbl_msg.Content = name + ": invalid port";
                    return;
                }
                viz.RemoteMachine = ip.Text;
                viz.RemotePort = p;
                viz.Active = true;
                if (!viz.Active)
                {
                    lbl_msg.Content = name + " unable to connect";
                    return;
                }
                button.Content = name + " Disconnect";
            }
            catch (Exception ex)
            {
                LogMessageError(string.Format("EXC {0} connect: {1}", name, ex.Message));
                lbl_msg.Content = name + " connect failed: " + ex.Message;
            }
        }

        private void Rb_local_Click(object sender, RoutedEventArgs e)
        {
            if (rb_local.IsChecked == true)
            {
                tb_comport.IsEnabled = true;
                btn_connect.IsEnabled = true;
                tb_external.IsEnabled = false;
                btn_connect_external.IsEnabled = false;
            }
        }

        private void Rb_external_Click(object sender, RoutedEventArgs e)
        {
            if (rb_external.IsChecked == true)
            {
                tb_comport.IsEnabled = false;
                btn_connect.IsEnabled = false;
                tb_external.IsEnabled = true;
                btn_connect_external.IsEnabled = true;
            }
        }

        private void Btn_connect_external_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_subscriber != null)
                {
                    StopExternal();
                    return;
                }

                SubscriberSocket sub = new SubscriberSocket(tb_external.Text);
                sub.SubscribeToAnyTopic();
                _subscriber = sub;

                _runningExt = true;
                _extThread = new Thread(() => RecieverExt(sub));
                _extThread.IsBackground = true;
                _extThread.Start();
                btn_connect_external.Content = "Disconnect";
            }
            catch (Exception ex)
            {
                LogMessageError("EXC Connect external: " + ex.Message);
                lbl_msg.Content = "Connect failed: " + ex.Message;
                StopExternal();
            }
        }

        private void RecieverExt(SubscriberSocket sub)
        {
            try
            {
                while (_runningExt)
                {
                    if (!sub.TryReceiveFrameString(TimeSpan.FromMilliseconds(500), out string f))
                        continue;
                    if (f == "sensor/heartrate")
                        continue;
                    try
                    {
                        HeartRateMessage c = JsonConvert.DeserializeObject<HeartRateMessage>(f);
                        if (c == null || !int.TryParse(c.TrackerId, out int trackerId))
                        {
                            LogMessageWarn("Invalid heartrate message: " + f);
                            continue;
                        }

                        int idx = -1;
                        for (int i = 0; i < MAXHB; i++)
                        {
                            if (_hbChannels[i].ID == trackerId)
                            {
                                idx = i;
                                break;
                            }
                        }

                        if (idx < 0)
                        {
                            for (int i = 0; i < MAXHB; i++)
                            {
                                if (_hbChannels[i].ID == -1)
                                {
                                    _hbChannels[i].ID = trackerId;
                                    idx = i;
                                    break;
                                }
                            }
                        }

                        if (idx >= 0)
                            _hbChannels[idx].HeartBeat = c.HeartRate;
                        else
                            LogMessageWarn("No free channel for tracker " + trackerId);
                        LogMessageDebug(String.Format("REC Data:{0} - {1}", c.TrackerId, c.HeartRate), true);
                    }
                    catch (JsonException ex)
                    {
                        LogMessageWarn("Invalid heartrate message: " + ex.Message);
                    }
                }
            }
            catch (Exception e)
            {
                if (_runningExt)
                    ReportError(string.Format("EXC Reciever: {0}", e.Message));
            }
        }
    }

    public class HbChannel
    {
        private int _id=-1;
        private int _heartBeat=0;

        public int ID
        {
            get { return _id; }
            set { _id = value; }
        }

        public int HeartBeat
        {
            get { return _heartBeat; }
            set { _heartBeat = value; }
        }
    }

    public class HeartRateMessage
    {
        public string TrackerId { get; set; }
        public long Timestamp { get; set; }
        public byte HeartRate { get; set; }
        public byte SignalStrenght { get; set; }
        public byte Sequence { get; set; }

    }

}
