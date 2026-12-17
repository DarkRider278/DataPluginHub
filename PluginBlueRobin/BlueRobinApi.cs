using System;
using System.Runtime.InteropServices;

namespace PluInBlueRobin
{
    public enum DeviceType : ushort
    {
        CS5 = 0x0000,      // BM-CS5
        CS5M = 0x0001,      // BM-CS5M
        MM5 = 0x0002,      // BM-MM5
        USBD1 = 0x0003,      // BM-USBD1
        SW1 = 0x0004,      // BM-SW1
        SPW1 = 0x0005,      // BM-SPW1
        MM6 = 0x0006,      // BM-MM6
        USBRTX3 = 0x0007,      // BM-USBRTX3
        USBD4 = 0x0008,      // BM-USBD4
        USBRTX4 = 0x0009,      // BM-USBRTX4
        USBRX2 = 0x0300,      // BM-USBRX2
        UNKOWN = 0xFFFF,
    }

    /// <summary>
    /// Channel information for host application passed by rtxRX_GetData().
    /// </summary>
    public enum ChType : byte
    {
        Data = 0, // Data packet received
        StandBy = 1, // Standby info received
        DataLost = 2, // Data packet lost
        TxLost = 3, // Transmitter lost, channel switched off
        TxSearch = 4, // Transmitter lost, new search started
        SearchStopped = 5, // Search for transmitter not successful, channel switched off
        StandBySent = 6, // Transmitter successfully set to standby mode
    }

    [Flags]
    public enum StateRx : ushort
    {
        NoData = 0,
        Data = 1,
        Message = 2,
        Download = 4
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RtxUsbDeviceInfo
    {
        public ushort DeviceType;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string PortName;     // Port name.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string PhysName;     // Physical name.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string DevDescr;     // Friendly name.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string enumName;     // Enumerator name.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string LocationName; // USB Bus Location Identifier
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string SerialNumber; // Serial Number
        public ushort Vid;               // Vendor ID.
        public ushort Pid;               // Product ID
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RtxDeviceInfo
    {
        public byte MaxChannels;   // Number of available channels in RX mode
        public byte Profile;       // Profile in TX mode
        public ulong ID;            // ID in TX mode
        public byte Descriptor;    // Descriptor in TX mode
        public ulong SerialNumber;  // Device serial number
        public ushort SwRev;         // Device software revision
        public ushort HwRev;         // Device hardware revision
    }

    /// <summary>
    /// Channel preset information to be passed in an array in rtxConfig_RxMode()
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RtxPresetChannelProfile
    {
        /// <summary>
        /// Number of channels to be preset with same profile.
        /// </summary>
        public byte Channels;

        /// <summary>
        /// Profile to be preset.
        /// </summary>
        public byte Profile;
    }

    public static class BlueRobinConstants
    {
        /// <summary>
        /// Maximum number of message data bytes.
        /// </summary>
        public const byte MaxMessageDataBytes = 48;
    }

    public class BlueRobinApi
    {

        const string Library = "rtxBlueRobin32.dll";

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern ushort rtxDll_GetVersion();

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxDll_Initialize();

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxDll_DeInitialize();

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxDll_IsInitialized();

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxInterface_ScanForDevices(DeviceType deviceType, out int noOfDevices);

        /// <summary>
        /// Returns device info for last scanned devices `rtxInterface_ScanForDevices`!
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxInterface_GetInfo(byte deviceIndex, out RtxUsbDeviceInfo deviceInfo);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxDevice_Open(string portName);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxDevice_Close();

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxDevice_IsOpen();

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxDevice_InitHardware(out byte machChannels);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxDevice_GetInfo(out RtxDeviceInfo machChannels);

        /// <summary>
        /// Configure BlueRobin RX mode operation.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxConfig_RxMode(byte maxChannels, ref RtxPresetChannelProfile profileList, byte noOfProfiles);

        /// <summary>
        /// Set timeout when trying to find a transmitter in RX mode. 0 = infinity.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxConfig_SearchTimeout(byte timeout);

        /// <summary>
        /// Set limit for consecutive lost data packets in RX mode.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxConfig_LinkFailureLimit(byte limit);

        /// <summary>
        /// Set ID of transmitter to be received on RX channel.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxRX_ChannelSetID(byte channel, ulong id);

        /// <summary>
        /// Start search or pairing for transmitter on RX channel.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxRX_ChannelStart(byte channel);

        /// <summary>
        /// Get ID of RX channel.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxRX_ChannelGetID(byte channel, out ulong id);

        /// <summary>
        /// Get new data received on any RX channel.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxRX_GetData(out byte channel, out ChType type, out byte signalStrength, out byte sequenceCounter, byte[] data);

        /// <summary>
        /// Update internal buffers and return RX mode state.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool rtxRX_GetState(out StateRx state);
    }
}
