using System.Runtime.InteropServices;

namespace BtKeyboardIndicator.Ui;

// \\.\DISPLAYn の番号は起動順や接続順で入れ替わるため、モニター自体に紐づくIDを取得する。
internal static class MonitorIdProvider
{
    private const int StateActive = 0x1;
    // DeviceIDを、型番とポート位置を含む安定したインターフェース名にする。
    private const int GetDeviceInterfaceName = 0x1;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int Cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? device, uint index, ref DisplayDevice displayDevice, uint flags);

    // 取得できない環境でも選択機能自体は壊さないよう、失敗時は null を返してデバイス名に任せる。
    public static string? Get(string adapterName)
    {
        try
        {
            for (uint i = 0; ; i++)
            {
                var monitor = new DisplayDevice { Cb = Marshal.SizeOf<DisplayDevice>() };
                if (!EnumDisplayDevices(adapterName, i, ref monitor, GetDeviceInterfaceName)) return null;
                if ((monitor.StateFlags & StateActive) != 0 && !string.IsNullOrEmpty(monitor.DeviceID))
                    return monitor.DeviceID;
            }
        }
        catch (Exception)
        {
            return null;
        }
    }
}
