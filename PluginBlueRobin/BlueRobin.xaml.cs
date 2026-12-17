using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using NetMQ;
using NetMQ.Sockets;
using Newtonsoft.Json;
using PluginInterface;
using PluInBlueRobin;

namespace PluginBlueRobin
{
    /// <summary>
    /// Interaktionslogik für UserControl1.xaml
    /// </summary>
    public partial class BlueRobin : PluginBase
    {

        private PublisherSocket _publisherSocket;
        private Thread _thread;
        private const string _hrTopic = "sensor/heartrate";

        private volatile bool _running;
        // true once the native library was touched; only then cleanup calls it
        private bool _nativeUsed;

        public BlueRobin()
        {
            _pluginName = "BLUEROBIN";
            _description = "BlueRobin Heartbeat Reciever";
            InitializeComponent();
        }

        public override void Close()
        {
            if (Dispatcher.CheckAccess())
                Disconnect();
            else
                Dispatcher.Invoke(Disconnect);
        }

        private void Disconnect()
        {
            _running = false;
            Thread t = _thread;
            if (t != null && t != Thread.CurrentThread)
                t.Join(2000);
            _thread = null;

            PublisherSocket socket = _publisherSocket;
            _publisherSocket = null;
            if (socket != null)
            {
                try
                {
                    socket.Dispose();
                }
                catch (Exception ex)
                {
                    LogMessageWarn("Error closing socket: " + ex.Message);
                }
            }
            btn_connect.Content = "Connect";
        }

        // Runs on the receiver thread (or after it was stopped), never concurrently with native calls
        private void NativeCleanup()
        {
            if (!_nativeUsed)
                return;
            _nativeUsed = false;
            try
            {
                if (BlueRobinApi.rtxDevice_IsOpen())
                {
                    LogMessageInfo("Closing device");
                    BlueRobinApi.rtxDevice_Close();
                }
                if (BlueRobinApi.rtxDll_IsInitialized())
                {
                    LogMessageInfo("Deinitializing");
                    BlueRobinApi.rtxDll_DeInitialize();
                }
            }
            catch (Exception ex)
            {
                LogMessageError("Error on native cleanup: " + ex.Message);
            }
        }

        private static void Publish(PublisherSocket socket, string trackerId, byte heartRate, byte strength, byte seq)
        {
            var msg = new HeartRateMessage
            {
                TrackerId = trackerId,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                HeartRate = heartRate,
                SignalStrenght = strength,
                Sequence = seq,
            };
            socket.SendMoreFrame(_hrTopic).SendFrame(JsonConvert.SerializeObject(msg));
        }

        private void Reciever(PublisherSocket socket, bool testmode)
        {
            try
            {
                if (testmode)
                {
                    LogMessageInfo("Starting Demo Mode");
                    byte c = 1;
                    while (_running)
                    {
                        c++;
                        LogMessageDebug("Sending 10131 + 10695", true);
                        Publish(socket, "10131", c, 4, 1);
                        Publish(socket, "10695", c, 4, 1);
                        Thread.Sleep(100);
                    }
                    return;
                }

                _nativeUsed = true;
                var version = BlueRobinApi.rtxDll_GetVersion();
                LogMessageInfo($"version: {version}");

                if (BlueRobinApi.rtxDll_Initialize() == false)
                {
                    LogMessageError("Cannot initialize dll");
                    return;
                }

                var deviceTypes = new List<DeviceType>
                    {
                        DeviceType.USBRTX4,
                        DeviceType.USBRTX3,
                        DeviceType.USBD1,
                        DeviceType.USBD4,
                        DeviceType.USBRX2,

                    };

                foreach (var deviceType in deviceTypes)
                {
                    var deviceName = Enum.GetName(typeof(DeviceType), deviceType);
                    BlueRobinApi.rtxInterface_ScanForDevices(deviceType, out var r);

                    LogMessageDebug(string.Format("{0}: {1}", deviceName, r));

                    if (r > 0)
                    {
                        break;
                    }
                }

                

                if (BlueRobinApi.rtxInterface_GetInfo(0, out var usbDeviceInfo) == false)
                {
                    LogMessageError("Cannot get interface info");
                    return;
                }

                LogMessageDebug($"DeviceType: {usbDeviceInfo.DeviceType.ToString() ?? "-"}");

                if (BlueRobinApi.rtxDevice_Open(usbDeviceInfo.PortName) == false)
                {
                    LogMessageError("Cannot open device");
                    return;
                }

                if (BlueRobinApi.rtxDevice_InitHardware(out var maxChannels) == false)
                {
                    LogMessageError("Cannot init device hardware");
                    return;
                }

                if (BlueRobinApi.rtxDevice_GetInfo(out var deviceInfo) == false)
                {
                    LogMessageError("Cannot get device info");
                    return;
                }

                LogMessageInfo($"MachChannels: {deviceInfo.MaxChannels}");
                LogMessageInfo($"Profile: {deviceInfo.Profile}");
                LogMessageInfo($"ID: {deviceInfo.ID}");
                LogMessageInfo($"Descriptor: {deviceInfo.Descriptor}");
                LogMessageInfo($"SerialNumber: {deviceInfo.SerialNumber}");
                LogMessageInfo($"SwRev: {deviceInfo.SwRev}");
                LogMessageInfo($"HwRev: {deviceInfo.HwRev}");

                var profile = new RtxPresetChannelProfile { Channels = maxChannels, Profile = 33 };
                if (BlueRobinApi.rtxConfig_RxMode(maxChannels, ref profile, 1) == false)
                {
                    LogMessageError("Cannot configure RxMode");
                    return;
                }

                if (BlueRobinApi.rtxConfig_SearchTimeout(0) == false)
                {
                    LogMessageError("Cannot configure search timeout");
                    return;
                }

                if (BlueRobinApi.rtxConfig_LinkFailureLimit(4) == false)
                {
                    LogMessageError("Cannot configure link failure limit");
                    return;
                }

                for (byte i = 0; i < maxChannels; i++)
                {
                    LogMessageInfo($"Initializing channel: {i}");

                    if (BlueRobinApi.rtxRX_ChannelSetID(i, 0) == false)
                    {
                        LogMessageError("Cannot set channel id");
                    }
                    if (BlueRobinApi.rtxRX_ChannelStart(i) == false)
                    {
                        LogMessageError("Cannot start channel");
                    }
                }

                LogMessageInfo("Wating for ids...");
                Thread.Sleep(250);
                for (byte i = 0; i < maxChannels; i++)
                {
                    if (BlueRobinApi.rtxRX_ChannelGetID(i, out var id))
                    {
                        LogMessageDebug($"Channel: {i}, ID: {id}");
                    }
                    else
                    {
                        LogMessageDebug($"Channel: {i}, ID: -");
                    }
                }

                while (_running)
                {
                    if (BlueRobinApi.rtxRX_GetState(out var state) && state != StateRx.NoData)
                    {
                        LogMessageDebug($"State: {state}");
                        if ((state & StateRx.Data) == StateRx.Data)
                        {
                            var data = new byte[BlueRobinConstants.MaxMessageDataBytes];
                            if (BlueRobinApi.rtxRX_GetData(out var channel, out var type, out var strength, out var seq, data))
                            {
                                LogMessageDebug($"Data - channel: {channel}, type: {type}, strength: {strength}, seq: {seq}",true);
                                if (type == ChType.Data)
                                {
                                    if (BlueRobinApi.rtxRX_ChannelGetID(channel, out var trackerId) == false)
                                    {
                                        LogMessageWarn(string.Format("Cannot get id for channel: {0}", channel));
                                    }
                                    else
                                    {
                                        var heartRate = data[4];
                                        LogMessageDebug(string.Format("TrackerId: {0}, HeartRate: {1}", trackerId, heartRate), true);
                                        Publish(socket, trackerId.ToString(), heartRate, strength, seq);
                                    }
                                }
                            }
                            else
                            {
                                LogMessageDebug("Cannot read data");
                            }
                        }
                    }
                    Thread.Sleep(100);
                }
            }
            catch (Exception e)
            {
                LogMessageError(string.Format("EXC Reciever: {0}", e.Message));
            }
            finally
            {
                NativeCleanup();
                if (_running)
                {
                    // ended by itself (error): reset the UI state
                    _running = false;
                    Dispatcher.BeginInvoke(new Action(Disconnect));
                }
            }
        }

        private void Btn_connect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_publisherSocket != null)
                {
                    Disconnect();
                    return;
                }

                PublisherSocket socket = new PublisherSocket(tb_adress.Text);
                _publisherSocket = socket;
                bool testmode = cb_testmode.IsChecked == true;
                _running = true;
                _thread = new Thread(() => Reciever(socket, testmode));
                _thread.IsBackground = true;
                _thread.Start();
                btn_connect.Content = "Disconnect";
            }
            catch (Exception ex)
            {
                LogMessageError("EXC Connect: " + ex.Message);
                Disconnect();
            }
        }
    }
}
